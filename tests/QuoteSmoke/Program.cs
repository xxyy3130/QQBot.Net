using System.Reflection;
using System.Text.Json;
using QQBot.WebSocket;

// Inject gateway events locally. No connection or bot credentials required.
var client = new QQBotSocketClient(new QQBotSocketConfig { MessageCacheSize = 2 });
var dispatch = typeof(QQBotSocketClient).GetMethod("HandleGatewayDispatchAsync",
    BindingFlags.NonPublic | BindingFlags.Instance)!;
SocketUserMessage? received = null;
client.MessageReceived += message =>
{
    received = message;
    return Task.CompletedTask;
};
const string group = "AABBCCDDAABBCCDDAABBCCDDAABBCCDD";
var image = new { content_type = "image/png", url = "https://example.org/a.png" };
var current = new { content_type = "image/jpeg", url = "https://example.org/b.jpg", filename = "b.jpg", size = 40 };

async Task<SocketUserMessage> Receive(string id, string text, int kind, string? target = null,
    object? elements = null, object? files = null, string room = group, string type = "GROUP_MESSAGE_CREATE",
    object? mentions = null)
{
    var ext = new List<string> { "msg_idx=" + id + "==" };
    if (target != null) ext.Add("ref_msg_idx=" + target + "==");
    var data = JsonSerializer.SerializeToElement(new
    {
        id, group_openid = room, author = new { id = "11223344112233441122334411223344" },
        timestamp = "2026-12-14T19:32:00+08:00", content = text, message_type = kind,
        message_scene = new { ext }, msg_elements = elements, attachments = files, mentions
    });
    received = null;
    await (Task)dispatch.Invoke(client, [1, type, null, data])!;
    return received ?? throw new Exception($"Missing MessageReceived for {id}");
}

var original = await Receive("original", "原文", 0, files: new[] { current });
if (original.HasQuote || original.QuotedAttachments.Count != 0 || original.ReplyReference?.MessageId != "original==")
    throw new Exception("Ordinary message reported a quote or lost its reply index");
var quote = await Receive("image", "布拉", 103, "other",
    new[] { new { msg_idx = "other==", content = "", attachments = new[] { image } } }, new[] { current });
if (!quote.HasQuote || quote.Content != "布拉" || quote.Attachments.Single().Url != current.url ||
    quote.QuotedAttachments.Single().Url != image.url || quote.QuotedMessageIndex != "other==" ||
    quote.ReplyReference?.MessageId != "image==") throw new Exception("Mixed up quoted and current messages");
var foreign = await Receive("foreign", "", 103, "original", room: "ABCDABCDABCDABCDABCDABCDABCDABCD");
if (!foreign.HasQuote || foreign.QuotedContent != null || foreign.QuotedAttachments.Count != 0)
    throw new Exception("Cross-group reference leak");
var cached = await Receive("cached", "", 103, "original");
if (cached.QuotedContent != "原文" || cached.QuotedAttachments.Single().Url != current.url)
    throw new Exception("Missing cached quote");
var evicted = await Receive("evicted", "", 103, "original");
if (evicted.QuotedContent != null || evicted.QuotedAttachments.Count != 0) throw new Exception("Cache limit ignored");
var text = await Receive("text", "新", 103, elements: new[] { new { content = "旧" } }, type: "GROUP_AT_MESSAGE_CREATE");
if (text.QuotedContent != "旧") throw new Exception("Missing text without reference index");
var history = await Receive("history", "", 102, elements: new[] { new { content = "聊天记录" } });
if (history.HasQuote) throw new Exception("Forwarded history misidentified as a quote");
const string memberOpenId = "DDAABBCCDDAABBCCDDAABBCCDDAABBCC";
var mentioned = await Receive("mentions", "天气", 0, mentions: new[]
{
    new
    {
        id = memberOpenId,
        username = "目标用户",
        bot = false,
        member_openid = memberOpenId,
        member_role = "member",
        member_nickname = "群昵称",
        is_you = false,
        scope = "single"
    }
});
var target = mentioned.Mentions.Single();
if (target.Id != memberOpenId || target.MemberOpenId != Guid.ParseExact(memberOpenId, "N") ||
    target.Username != "目标用户" || target.MemberNickname != "群昵称" ||
    target.IsBot != false || target.IsYou != false || target.Scope != "single")
    throw new Exception("Group message mentions were not mapped");
var noMentions = await Receive("no-mentions", "普通消息", 0);
if (noMentions.Mentions.Count != 0) throw new Exception("Missing mentions should produce an empty collection");
Console.WriteLine("9 gateway scenarios passed");
