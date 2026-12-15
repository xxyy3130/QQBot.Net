using System.Buffers.Binary;
using System.Drawing;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using QQBot;
using QQBot.Net;
using QQBot.Net.Rest;
using QQBot.Rest;

TestImageFileInfo();
TestMarkdownImageSize();

var transport = new FakeRestClient();
using QQBotRestClient client = new(new QQBotRestConfig
{
    RestClientProvider = _ => transport,
    DefaultRetryMode = RetryMode.AlwaysFail
});
await client.LoginAsync(123, TokenType.AppSecret, "test-secret", validateToken: false);

IGroupChannel channel = DispatchProxy.Create<IGroupChannel, GroupChannelProxy>();
((GroupChannelProxy)(object)channel).GroupId = Guid.NewGuid();

MediaUploadDescriptor descriptor = new(AttachmentType.Image, "smoke.png", 3, "md5", "sha1", "md5-prefix");
MediaUploadPart[] parts =
[
    new(0, 1, new Uri("https://upload.example/0")),
    new(1, 1, new Uri("https://upload.example/1")),
    new(2, 1, new Uri("https://upload.example/2"))
];
RestMediaUploadSession session = new(channel, client, descriptor, "upload-id", 1, parts,
    new MediaUploadConfiguration(2, TimeSpan.FromSeconds(10), TimeSpan.Zero));

try
{
    await session.CompleteAsync();
    throw new Exception("An upload with unconfirmed parts was completed.");
}
catch (InvalidOperationException)
{
}

await Task.WhenAll(
    session.ConfirmPartAsync(new MediaUploadPartCompletion(0, 1, "part-0")),
    session.ConfirmPartAsync(new MediaUploadPartCompletion(0, 1, "part-0")),
    session.ConfirmPartAsync(new MediaUploadPartCompletion(0, 1, "part-0")),
    session.ConfirmPartAsync(new MediaUploadPartCompletion(1, 1, "part-1")));
if (transport.MaximumConcurrentConfirmations < 2)
    throw new Exception("Different part confirmations were serialized.");
if (transport.ConfirmationCount != 2)
    throw new Exception("Concurrent confirmations for the same part were not coalesced.");

int callsBeforeDuplicate = transport.ConfirmationCount;
await Task.WhenAll(
    session.ConfirmPartAsync(new MediaUploadPartCompletion(0, 1, "part-0")),
    session.ConfirmPartAsync(new MediaUploadPartCompletion(0, 1, "part-0")));
if (transport.ConfirmationCount != callsBeforeDuplicate)
    throw new Exception("A confirmed part was sent to the server more than once.");

transport.FailNextConfirmationForPart(2);
try
{
    await session.ConfirmPartAsync(new MediaUploadPartCompletion(2, 1, "part-2"));
    throw new Exception("The simulated confirmation failure was not observed.");
}
catch (HttpException)
{
}

await session.ConfirmPartAsync(new MediaUploadPartCompletion(2, 1, "part-2"));
MediaUploadResult result = await session.CompleteAsync();
if (result.Attachment.GroupMediaFileInfo?.FileInfo != "file-info")
    throw new Exception("Upload completion did not return the expected group attachment.");

Console.WriteLine("Concurrent confirmations, duplicate suppression, retry after failure, and completion passed.");

static void TestImageFileInfo()
{
    (byte[] Image, string ContentType, string Extension, int Width, int Height)[] cases =
    [
        (CreatePng(640, 480), "image/png", ".png", 640, 480),
        (CreateJpeg(1280, 720), "image/jpeg", ".jpg", 1280, 720),
        (CreateGif(320, 240), "image/gif", ".gif", 320, 240),
        (CreateWebpExtended(800, 600), "image/webp", ".webp", 800, 600),
        (CreateWebpLossless(320, 240), "image/webp", ".webp", 320, 240),
        (CreateWebpLossy(640, 480), "image/webp", ".webp", 640, 480)
    ];

    foreach ((byte[] image, string contentType, string extension, int width, int height) in cases)
    {
        ImageFileInfo info = ImageFileInfo.Parse(image);
        if (info.ContentType != contentType || info.Width != width || info.Height != height)
            throw new Exception($"Unexpected image metadata: {info}.");

        string normalized = info.NormalizeFileName("showcard.png");
        if (normalized != $"showcard{extension}")
            throw new Exception($"Expected showcard{extension}, got {normalized}.");
    }

    try
    {
        ImageFileInfo.Parse(new byte[] { 1, 2, 3, 4 });
        throw new Exception("Unsupported image data was accepted.");
    }
    catch (InvalidDataException)
    {
    }
}

static void TestMarkdownImageSize()
{
    IQQBotClient client = DispatchProxy.Create<IQQBotClient, TestQQBotClientProxy>();
    DateTimeOffset now = DateTimeOffset.UtcNow;
    ImageAsset asset = new(client, "image-id", new Uri("qqbot-media://image/v1/image-id"),
        "showcard.png", new Uri("https://example.test/preview"), TimeSpan.FromDays(90),
        now, now.AddDays(90), areTimestampsEstimated: true, size: new Size(640, 480));
    if (asset.Width != 640 || asset.Height != 480 || asset.Size != new Size(640, 480))
        throw new Exception("ImageAsset did not retain the detected dimensions.");

    MarkdownText automatic = new MarkdownTextBuilder().AppendImage(asset, "历史名片").Build();
    if (automatic.Text != "![历史名片 #640px #480px](qqbot-media://image/v1/image-id)")
        throw new Exception($"Unexpected automatic image markup: {automatic.Text}");
    if (automatic.ImageAssets.Count != 1)
        throw new Exception("The builder did not retain the referenced image asset.");

    MarkdownText explicitSize = new MarkdownTextBuilder()
        .AppendImage(asset, "当前名片", new Size(320, 240))
        .Build();
    if (explicitSize.Text != "![当前名片 #320px #240px](qqbot-media://image/v1/image-id)")
        throw new Exception($"Explicit image size was not used: {explicitSize.Text}");

    Console.WriteLine("Image format detection, filename normalization, and Markdown image sizing passed.");
}

static byte[] CreatePng(int width, int height)
{
    byte[] image = new byte[24];
    new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }.CopyTo(image, 0);
    "IHDR"u8.CopyTo(image.AsSpan(12));
    BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(16), (uint)width);
    BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(20), (uint)height);
    return image;
}

static byte[] CreateJpeg(int width, int height)
{
    byte[] image = new byte[21];
    image[0] = 0xff;
    image[1] = 0xd8;
    image[2] = 0xff;
    image[3] = 0xc0;
    image[4] = 0;
    image[5] = 17;
    image[6] = 8;
    BinaryPrimitives.WriteUInt16BigEndian(image.AsSpan(7), (ushort)height);
    BinaryPrimitives.WriteUInt16BigEndian(image.AsSpan(9), (ushort)width);
    return image;
}

static byte[] CreateGif(int width, int height)
{
    byte[] image = new byte[10];
    "GIF89a"u8.CopyTo(image);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(6), (ushort)width);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(8), (ushort)height);
    return image;
}

static byte[] CreateWebpExtended(int width, int height)
{
    byte[] image = new byte[30];
    "RIFF"u8.CopyTo(image);
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(4), (uint)(image.Length - 8));
    "WEBP"u8.CopyTo(image.AsSpan(8));
    "VP8X"u8.CopyTo(image.AsSpan(12));
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(16), 10);
    WriteUInt24LittleEndian(image.AsSpan(24), (uint)(width - 1));
    WriteUInt24LittleEndian(image.AsSpan(27), (uint)(height - 1));
    return image;
}

static byte[] CreateWebpLossless(int width, int height)
{
    byte[] image = new byte[26];
    "RIFF"u8.CopyTo(image);
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(4), (uint)(image.Length - 8));
    "WEBP"u8.CopyTo(image.AsSpan(8));
    "VP8L"u8.CopyTo(image.AsSpan(12));
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(16), 5);
    image[20] = 0x2f;
    image[21] = (byte)(width - 1);
    image[22] = (byte)(((width - 1) >> 8) | (((height - 1) & 0x03) << 6));
    image[23] = (byte)((height - 1) >> 2);
    image[24] = (byte)((height - 1) >> 10);
    return image;
}

static byte[] CreateWebpLossy(int width, int height)
{
    byte[] image = new byte[30];
    "RIFF"u8.CopyTo(image);
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(4), (uint)(image.Length - 8));
    "WEBP"u8.CopyTo(image.AsSpan(8));
    "VP8 "u8.CopyTo(image.AsSpan(12));
    BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(16), 10);
    image[23] = 0x9d;
    image[24] = 0x01;
    image[25] = 0x2a;
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(26), (ushort)width);
    BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(28), (ushort)height);
    return image;
}

static void WriteUInt24LittleEndian(Span<byte> destination, uint value)
{
    destination[0] = (byte)value;
    destination[1] = (byte)(value >> 8);
    destination[2] = (byte)(value >> 16);
}

public class GroupChannelProxy : DispatchProxy
{
    public Guid GroupId { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod?.Name == "get_Id" && targetMethod.ReturnType == typeof(Guid))
            return GroupId;
        if (targetMethod?.Name == "get_Id" && targetMethod.ReturnType == typeof(string))
            return GroupId.ToString("N");
        throw new NotSupportedException(targetMethod?.Name);
    }
}

public class TestQQBotClientProxy : DispatchProxy
{
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        throw new NotSupportedException(targetMethod?.Name);
}

sealed class FakeRestClient : IRestClient
{
    private int _activeConfirmations;
    private int _maximumConcurrentConfirmations;
    private int _confirmationCount;
    private int _failNextPart = -1;

    public int MaximumConcurrentConfirmations => Volatile.Read(ref _maximumConcurrentConfirmations);
    public int ConfirmationCount => Volatile.Read(ref _confirmationCount);

    public void FailNextConfirmationForPart(int partIndex) => Interlocked.Exchange(ref _failNextPart, partIndex);
    public void SetHeader(string key, string? value) { }
    public void SetCancellationToken(CancellationToken cancellationToken) { }
    public void Dispose() { }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint, string json,
        CancellationToken cancellationToken, string? reason = null,
        IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null)
    {
        if (endpoint.EndsWith("getAppAccessToken", StringComparison.Ordinal))
            return Reply(HttpStatusCode.OK, """{"access_token":"offline-token","expires_in":7200}""");

        if (endpoint.Contains("upload_part_finish", StringComparison.Ordinal))
            return ConfirmPartAsync(json, cancellationToken);

        if (endpoint.EndsWith("/files", StringComparison.Ordinal))
            return Reply(HttpStatusCode.OK, """{"file_uuid":"file-id","file_info":"file-info","ttl":3600}""");

        throw new NotSupportedException(endpoint);
    }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null)
    {
        if (endpoint.EndsWith("users/@me", StringComparison.Ordinal))
            return Reply(HttpStatusCode.OK, """{"id":42,"username":"test"}""");
        throw new NotSupportedException(endpoint);
    }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint,
        IReadOnlyDictionary<string, object> multipartParams, CancellationToken cancellationToken,
        string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null) =>
        throw new NotSupportedException(endpoint);

    private async Task<RestResponse> ConfirmPartAsync(string json, CancellationToken cancellationToken)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        int partIndex = document.RootElement.GetProperty("part_index").GetInt32();
        Interlocked.Increment(ref _confirmationCount);
        int active = Interlocked.Increment(ref _activeConfirmations);
        UpdateMaximum(active);
        try
        {
            await Task.Delay(150, cancellationToken);
            if (Interlocked.CompareExchange(ref _failNextPart, -1, partIndex) == partIndex)
                return await Reply(HttpStatusCode.BadRequest, string.Empty);
            return await Reply(HttpStatusCode.OK, string.Empty);
        }
        finally
        {
            Interlocked.Decrement(ref _activeConfirmations);
        }
    }

    private void UpdateMaximum(int candidate)
    {
        int previous;
        while (candidate > (previous = Volatile.Read(ref _maximumConcurrentConfirmations))
               && Interlocked.CompareExchange(ref _maximumConcurrentConfirmations, candidate, previous) != previous)
        {
        }
    }

    private static Task<RestResponse> Reply(HttpStatusCode statusCode, string json)
    {
        MemoryStream stream = new(System.Text.Encoding.UTF8.GetBytes(json));
        ConstructorInfo constructor = typeof(RestResponse).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .Single();
        return Task.FromResult((RestResponse)constructor.Invoke([
            statusCode, new Dictionary<string, string?>(), stream, new MediaTypeHeaderValue("application/json")
        ]));
    }
}
