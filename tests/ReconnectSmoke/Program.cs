using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading.Channels;
using QQBot;
using QQBot.Net;
using QQBot.Net.Rest;
using QQBot.Net.WebSockets;
using QQBot.WebSocket;
using Headers = System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.IEnumerable<string>>>;

// Exercise the public client with offline REST and WebSocket transports only.
var gateway = new FakeGateway();
ControlledMessageQueue? messageQueue = null;
var client = new QQBotSocketClient(new QQBotSocketConfig
{
    GatewayHost = "wss://example.invalid/", RestClientProvider = _ => gateway,
    WebSocketProvider = () => gateway, ConnectionTimeout = 5000,
    MessageQueueProvider = handler => messageQueue = new ControlledMessageQueue(handler)
});
var session = Guid.NewGuid();
var user = new { id = 42, username = "test" };
var ready = new { op = 0, t = "READY", s = 1, d = new { session_id = session, version = 1, user, shard = new[] { 0, 1 } } };
int readyCount = 0;
client.Ready += () => { readyCount++; return Task.CompletedTask; };
client.Log += log => { Console.WriteLine(log); return Task.CompletedTask; };
await client.LoginAsync(123, TokenType.AppSecret, new string('x', 32));
await client.StartAsync();
await gateway.Expect(2);
await gateway.Receive(ready);
await gateway.Receive(new { op = 0, t = "FAIL_ONCE_TEST", s = 2, d = new { } });
await gateway.Receive(new { op = 0, t = "FAIL_ONCE_TEST", s = 2, d = new { } });
await gateway.Receive(new { op = 7 });
var replayedDispatch = await gateway.Expect(6);
if (replayedDispatch.GetProperty("seq").GetInt32() != 2)
    throw new Exception("A replayed dispatch did not complete its original sequence receipt");
await gateway.Receive(new { op = 0, t = "RESUMED", s = 3, d = "" });
await gateway.Receive(new { op = 0, t = "FAIL_ONCE_TEST", s = 2, d = new { } });
// Simulate an idle connection reaching the refresh window without any REST requests.
const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
var api = typeof(QQBotSocketClient).GetProperty("ApiClient", instance)!.GetValue(client)!;
api.GetType().BaseType!.GetProperty("AccessTokenExpiresAt", instance)!
    .SetValue(api, DateTimeOffset.UtcNow.AddSeconds(10));
await gateway.Receive(new { op = 0, t = "DELAYED_TEST", s = 4, d = new { } });
await gateway.Receive(new { op = 7, s = 0 });
var resume = await gateway.Expect(6);
if (gateway.Issued != 2) throw new Exception("Did not refresh a nearly expired token before Resume");
if (resume.GetProperty("session_id").GetGuid() != session || resume.GetProperty("seq").GetInt32() != 3)
    throw new Exception("Resume skipped a dispatch that had not finished processing");
await messageQueue!.ProcessNextAsync();
await gateway.Receive(new { op = 0, t = "RESUMED", s = 5, d = "" });
if (readyCount != 1) throw new Exception("Resume incorrectly raised Ready");
await gateway.Receive(new { op = 7 });
var second = await gateway.Expect(6);
if (second.GetProperty("seq").GetInt32() != 5) throw new Exception("Stale processed dispatch sequence");
await gateway.Receive(new { op = 0, t = "RESUMED", s = 6, d = "" });
await gateway.Receive(new { op = 9, d = true });
var resumableInvalidSession = await gateway.Expect(6);
if (resumableInvalidSession.GetProperty("session_id").GetGuid() != session
    || resumableInvalidSession.GetProperty("seq").GetInt32() != 6)
    throw new Exception("Invalid Session with d=true did not preserve the resumable session");
await gateway.Receive(new { op = 0, t = "RESUMED", s = 7, d = "" });
await gateway.Receive(new { op = 9, d = false });
await gateway.Expect(2);
await gateway.Receive(ready);
foreach (var code in new[] { 4004, 4006, 4007, 4900, 4913 })
{
    int issued = gateway.Issued;
    await gateway.Receive(new { op = 7 });
    await gateway.Expect(6);
    await gateway.Receive(new { op = 0, t = "RESUMED", s = 2, d = "" });
    await Task.Delay(TimeSpan.FromSeconds(5));
    DateTimeOffset stableDisconnectAt = DateTimeOffset.UtcNow;
    await gateway.Close(code, wrap: code == 4004);
    await gateway.Expect(2);
    TimeSpan stableRetryDelay = DateTimeOffset.UtcNow - stableDisconnectAt;
    if (stableRetryDelay < TimeSpan.FromMilliseconds(750) || stableRetryDelay > TimeSpan.FromSeconds(3))
        throw new Exception($"Stable connection did not reset retry delay: {stableRetryDelay}");
    if (code == 4004 && issued == gateway.Issued) throw new Exception("Rejected token was reused");
    await gateway.Receive(ready);
}
if (readyCount != 7) throw new Exception("Incorrect number of fresh sessions");
await gateway.Receive(new { op = 7 });
var expiredSessionResume = await gateway.Expect(6);
if (expiredSessionResume.GetProperty("session_id").GetGuid() != session)
    throw new Exception("Close code 4009 test did not start from a resumable session");
await gateway.Receive(new { op = 0, t = "RESUMED", s = 2, d = "" });
await Task.Delay(TimeSpan.FromSeconds(5));
await gateway.Close(4009);
await gateway.Expect(2);
await gateway.Receive(ready);
await client.StopAsync();
await VerifyNonRetryableCloseCodesAsync();
await VerifyInitialAttemptAndRetryDelayAsync();
Console.WriteLine("Gateway reconnect scenarios passed");

static async Task VerifyInitialAttemptAndRetryDelayAsync()
{
    var gateway = new FakeGateway(connectFailuresRemaining: 2);
    var client = new QQBotSocketClient(new QQBotSocketConfig
    {
        GatewayHost = "wss://example.invalid/", RestClientProvider = _ => gateway,
        WebSocketProvider = () => gateway, ConnectionTimeout = 5000
    });
    var ready = new
    {
        op = 0, t = "READY", s = 1,
        d = new
        {
            session_id = Guid.NewGuid(), version = 1,
            user = new { id = 42, username = "test" }, shard = new[] { 0, 1 }
        }
    };

    await client.LoginAsync(123, TokenType.AppSecret, new string('x', 32));
    DateTimeOffset start = DateTimeOffset.UtcNow;
    await client.StartAsync();
    await WaitForConnectCountAsync(gateway, 1);
    TimeSpan initialAttempt = DateTimeOffset.UtcNow - start;
    if (initialAttempt > TimeSpan.FromMilliseconds(800))
        throw new Exception("The initial connection attempt was unnecessarily delayed");

    DateTimeOffset firstFailure = DateTimeOffset.UtcNow;
    await WaitForConnectCountAsync(gateway, 2);
    TimeSpan retryDelay = DateTimeOffset.UtcNow - firstFailure;
    if (retryDelay < TimeSpan.FromMilliseconds(750) || retryDelay > TimeSpan.FromSeconds(6))
        throw new Exception($"Unexpected delay before retry after first failure: {retryDelay}");

    DateTimeOffset secondFailure = DateTimeOffset.UtcNow;
    await WaitForConnectCountAsync(gateway, 3);
    TimeSpan secondRetryDelay = DateTimeOffset.UtcNow - secondFailure;
    if (secondRetryDelay < TimeSpan.FromMilliseconds(1500)
        || secondRetryDelay > TimeSpan.FromSeconds(6))
        throw new Exception($"Retry delay did not increase after consecutive failures: {secondRetryDelay}");

    await gateway.Expect(2);
    await gateway.Receive(ready);

    DateTimeOffset disconnectedAt = DateTimeOffset.UtcNow;
    await gateway.Close(1006);
    await WaitForConnectCountAsync(gateway, 4);
    TimeSpan establishedRetryDelay = DateTimeOffset.UtcNow - disconnectedAt;
    if (establishedRetryDelay < TimeSpan.FromMilliseconds(750)
        || establishedRetryDelay > TimeSpan.FromSeconds(6))
        throw new Exception($"Unexpected delay after an established connection closed: {establishedRetryDelay}");

    await gateway.Expect(6);
    await gateway.Receive(new { op = 0, t = "RESUMED", s = 2, d = "" });

    DateTimeOffset secondDisconnectAt = DateTimeOffset.UtcNow;
    await gateway.Close(1006);
    await WaitForConnectCountAsync(gateway, 5);
    TimeSpan secondEstablishedRetryDelay = DateTimeOffset.UtcNow - secondDisconnectAt;
    if (secondEstablishedRetryDelay < establishedRetryDelay + TimeSpan.FromSeconds(2)
        || secondEstablishedRetryDelay > TimeSpan.FromSeconds(12))
        throw new Exception(
            $"Retry delay did not increase after a short-lived resumed connection: {secondEstablishedRetryDelay}");

    await gateway.Expect(6);
    await gateway.Receive(new { op = 0, t = "RESUMED", s = 3, d = "" });
    await client.StopAsync();
}

static async Task WaitForConnectCountAsync(FakeGateway gateway, int expected)
{
    DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(10);
    while (gateway.ConnectCount < expected && DateTimeOffset.UtcNow < deadline)
        await Task.Delay(10);
    if (gateway.ConnectCount < expected)
        throw new TimeoutException($"Expected {expected} connection attempts, got {gateway.ConnectCount}");
}

static async Task VerifyNonRetryableCloseCodesAsync()
{
    var gateway = new FakeGateway();
    var client = new QQBotSocketClient(new QQBotSocketConfig
    {
        GatewayHost = "wss://example.invalid/", RestClientProvider = _ => gateway,
        WebSocketProvider = () => gateway, ConnectionTimeout = 5000
    });
    var user = new { id = 42, username = "test" };
    var ready = new
    {
        op = 0, t = "READY", s = 1,
        d = new { session_id = Guid.NewGuid(), version = 1, user, shard = new[] { 0, 1 } }
    };
    await client.LoginAsync(123, TokenType.AppSecret, new string('x', 32));
    foreach (var code in new[] { 4001, 4002, 4010, 4011, 4012, 4013, 4014, 4914, 4915 })
    {
        int connectsBeforeStart = gateway.ConnectCount;
        await client.StartAsync();
        await gateway.Expect(2);
        await gateway.Receive(ready);
        int connectsAfterStart = gateway.ConnectCount;
        if (connectsAfterStart != connectsBeforeStart + 1)
            throw new Exception($"Expected one connection attempt before testing close code {code}");

        await gateway.Close(code);
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (client.ConnectionState != ConnectionState.Disconnected && DateTimeOffset.UtcNow < deadline)
            await Task.Delay(10);
        await Task.Delay(200);
        if (gateway.ConnectCount != connectsAfterStart)
            throw new Exception($"Close code {code} incorrectly triggered an automatic reconnect");
    }

    await client.StopAsync();
}

sealed class FakeGateway : IWebSocketClient, IRestClient
{
    private readonly Channel<JsonElement> _frames = Channel.CreateUnbounded<JsonElement>();
    private int _connectFailuresRemaining;
    private int _issued;
    private int _connectCount;

    public FakeGateway(int connectFailuresRemaining = 0) =>
        _connectFailuresRemaining = connectFailuresRemaining;

    public int Issued => Volatile.Read(ref _issued);
    public int ConnectCount => Volatile.Read(ref _connectCount);
    public event Func<byte[], int, int, Task>? BinaryMessage { add { } remove { } }
    public event Func<string, Task>? TextMessage;
    public event Func<Exception, Task>? Closed;
    public Task Receive(object value) => TextMessage!(JsonSerializer.Serialize(value));
    public Task Close(int code, bool wrap = false) => Closed!(wrap
        ? new Exception("Wrapped websocket close", new WebSocketClosedException(code))
        : new WebSocketClosedException(code));
    public void SetHeader(string key, string? value) { }
    public void SetKeepAliveInterval(TimeSpan interval) { }
    public void SetCancellationToken(CancellationToken token) { }
    public void Dispose() { }
    public Task ConnectAsync(string host)
    {
        Interlocked.Increment(ref _connectCount);
        if (_connectFailuresRemaining > 0)
        {
            _connectFailuresRemaining--;
            throw new IOException("Simulated connection failure");
        }
        return Task.CompletedTask;
    }
    public Task DisconnectAsync(int closeCode) => Task.CompletedTask;
    public Task SendAsync(byte[] data, int index, int count, bool isText)
    {
        var frame = JsonSerializer.Deserialize<JsonElement>(data.AsSpan(index, count));
        if (frame.GetProperty("op").GetInt32() != 1) _frames.Writer.TryWrite(frame);
        return Task.CompletedTask;
    }
    public async Task<JsonElement> Expect(int expected)
    {
        var frame = await _frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        if (frame.GetProperty("op").GetInt32() != expected) throw new Exception($"Expected op {expected}");
        var body = frame.GetProperty("d");
        if (body.GetProperty("token").GetString() != $"QQBot offline-{Issued}")
            throw new Exception($"Op {expected} did not use the current access token");
        return body;
    }
    private static Task<RestResponse> Reply(object value)
    {
        var stream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(value));
        var ctor = typeof(RestResponse).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        return Task.FromResult((RestResponse)ctor.Invoke([HttpStatusCode.OK, new Dictionary<string, string?>(),
            stream, new MediaTypeHeaderValue("application/json")]));
    }
    public Task<RestResponse> SendAsync(HttpMethod method, string path, string json, CancellationToken ct,
        string? reason, Headers? headers) => path.EndsWith("getAppAccessToken")
        ? Reply(new { access_token = $"offline-{Interlocked.Increment(ref _issued)}", expires_in = 7200 })
        : SendAsync(method, path, ct, reason, headers);
    public Task<RestResponse> SendAsync(HttpMethod method, string path, CancellationToken ct, string? reason,
        Headers? headers) => path.Contains("guilds") ? Reply(Array.Empty<object>()) :
        path.EndsWith("users/@me") ? Reply(new { id = 42, username = "test" }) : throw new Exception(path);
    public Task<RestResponse> SendAsync(HttpMethod method, string path, IReadOnlyDictionary<string, object> args,
        CancellationToken ct, string? reason, Headers? headers) => throw new NotSupportedException();
}

sealed class ControlledMessageQueue(Func<int, string, object, Task> eventHandler)
    : QQBot.Net.Queue.BaseMessageQueue(eventHandler)
{
    private readonly Queue<(int Sequence, string Type, object Payload)> _pending = new();
    private bool _failedOnce;

    public override Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public override Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public override Task EnqueueAsync(int sequence, string type, object payload,
        CancellationToken cancellationToken = default)
    {
        if (type == "FAIL_ONCE_TEST" && !_failedOnce)
        {
            _failedOnce = true;
            throw new InvalidOperationException("Simulated one-time enqueue failure");
        }

        if (type == "DELAYED_TEST")
        {
            _pending.Enqueue((sequence, type, payload));
            return Task.CompletedTask;
        }
        return EventHandler(sequence, type, payload);
    }

    public Task ProcessNextAsync()
    {
        var pending = _pending.Dequeue();
        return EventHandler(pending.Sequence, pending.Type, pending.Payload);
    }
}
