// tests for tool calling in the ai client: the tools it sends and the tool call it reads (owner: shankar)
// written before the code for card 529, so they fail first (red) and pass after (green)
// they use a fake http handler and never call the real api
using System.Net;
using System.Text.Json;
using CinemaBooking.Agent;
using CinemaBooking.Models;
using CinemaBooking.Tests.Fakes;

namespace CinemaBooking.Tests;

[TestClass]
public class AiClientToolTests
{
    private const string ENDPOINT = "https://example.com/fake-ai-endpoint";
    private const string MODEL = "FAKE-MODEL-NAME";
    private const string KEY = "test-secret-123";
    private const string BAD_JSON_MESSAGE = "the AI sent an answer we could not read";

    private const string GOOD_JSON = """{"choices":[{"message":{"role":"assistant","content":"Dune is on at 18:00"}}]}""";

    // a reply where the model asks for search_films, ARGS_HERE is the arguments text (a json text inside the json)
    private const string CALL_TEMPLATE = """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[{"id":"call_1","type":"function","function":{"name":"search_films","arguments":"ARGS_HERE"}}]}}]}""";

    private const string TITLE_ARGS = """{\"title\":\"Jaws\"}""";
    private const string NUMBER_ARGS = """{\"film_id\":3}""";

    private const string TEXT_AND_CALL = """{"choices":[{"message":{"role":"assistant","content":"let me check","tool_calls":[{"id":"call_2","type":"function","function":{"name":"list_showings","arguments":"{}"}}]}}]}""";
    private const string NO_NAME_CALL = """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[{"id":"call_3","type":"function","function":{"arguments":"{}"}}]}}]}""";

    private static AiClient MakeClient(FakeHttpHandler handler)
    {
        return new AiClient(ENDPOINT, MODEL, KEY, handler);
    }

    private static AgentMessage[] OneMessage()
    {
        return new AgentMessage[] { new AgentMessage("user", "what is on tonight?") };
    }

    private static ArmInfo[] TwoArms()
    {
        return new ArmInfo[]
        {
            new ArmInfo("search_films", "find films by title or genre", new string[] { "title", "genre" }),
            new ArmInfo("list_showings", "list the showings of a film", new string[] { "film_id" })
        };
    }

    private static FakeHttpHandler CallHandler(string arguments_text)
    {
        return new FakeHttpHandler(HttpStatusCode.OK, CALL_TEMPLATE.Replace("ARGS_HERE", arguments_text));
    }

    [TestMethod]
    public async Task AskAsync_WithArms_SendsAToolForEveryArm()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);

        await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        using (JsonDocument document = JsonDocument.Parse(handler.LastBody))
        {
            Assert.IsTrue(document.RootElement.TryGetProperty("tools", out JsonElement tools), "the body has no tools");
            Assert.AreEqual(2, tools.GetArrayLength());

            JsonElement first = tools[0];
            Assert.AreEqual("function", first.GetProperty("type").GetString());

            JsonElement function = first.GetProperty("function");
            Assert.AreEqual("search_films", function.GetProperty("name").GetString());
            Assert.AreEqual("find films by title or genre", function.GetProperty("description").GetString());

            JsonElement properties = function.GetProperty("parameters").GetProperty("properties");
            Assert.AreEqual("string", properties.GetProperty("title").GetProperty("type").GetString());
            Assert.AreEqual("string", properties.GetProperty("genre").GetProperty("type").GetString());
        }
    }

    [TestMethod]
    public async Task AskAsync_WithArms_LetsTheModelChooseTheTool()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);

        await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        using (JsonDocument document = JsonDocument.Parse(handler.LastBody))
        {
            Assert.IsTrue(document.RootElement.TryGetProperty("tool_choice", out JsonElement choice), "the body has no tool_choice");
            Assert.AreEqual("auto", choice.GetString());
        }
    }

    // an empty tools list is refused by the api, so with no arms the field is left out
    [TestMethod]
    public async Task AskAsync_NoArms_SendsNoToolsAtAll()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);

        await MakeClient(handler).AskAsync(OneMessage(), new ArmInfo[0], CancellationToken.None);

        using (JsonDocument document = JsonDocument.Parse(handler.LastBody))
        {
            Assert.IsFalse(document.RootElement.TryGetProperty("tools", out JsonElement _));
            Assert.IsFalse(document.RootElement.TryGetProperty("tool_choice", out JsonElement _));
        }
    }

    [TestMethod]
    public async Task AskAsync_ToolCallReply_ReturnsAnArmCall()
    {
        FakeHttpHandler handler = CallHandler(TITLE_ARGS);

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        Assert.IsTrue(reply.IsOk);
        Assert.IsTrue(reply.IsArmCall);
        Assert.AreEqual("search_films", reply.ArmName);
        Assert.AreEqual("call_1", reply.ArmCallId);
        Assert.AreEqual(1, reply.ArmInputs.Length);
        Assert.AreEqual("title", reply.ArmInputs[0].Name);
        Assert.AreEqual("Jaws", reply.ArmInputs[0].Value);
    }

    // Tools does the TryParse, so a number is handed over as its text
    [TestMethod]
    public async Task AskAsync_ToolCallWithANumber_ReadsItAsText()
    {
        FakeHttpHandler handler = CallHandler(NUMBER_ARGS);

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        Assert.IsTrue(reply.IsArmCall);
        Assert.AreEqual(1, reply.ArmInputs.Length);
        Assert.AreEqual("film_id", reply.ArmInputs[0].Name);
        Assert.AreEqual("3", reply.ArmInputs[0].Value);
    }

    // unreadable arguments give a call with no inputs, so Tools answers "bad input" and the AI can try again
    [TestMethod]
    public async Task AskAsync_ToolCallWithUnreadableArguments_HasNoInputs()
    {
        string[] unreadable = new string[] { "not json", "", "[1,2]" };

        for (int index = 0; index < unreadable.Length; index++)
        {
            FakeHttpHandler handler = CallHandler(unreadable[index]);

            AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

            Assert.IsTrue(reply.IsArmCall, unreadable[index]);
            Assert.AreEqual(0, reply.ArmInputs.Length, unreadable[index]);
        }
    }

    [TestMethod]
    public async Task AskAsync_ToolCallWithoutAName_IsAnUnreadableAnswer()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, NO_NAME_CALL);

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        Assert.IsFalse(reply.IsOk);
        Assert.AreEqual(BAD_JSON_MESSAGE, reply.ErrorMessage);
    }

    [TestMethod]
    public async Task AskAsync_TextAndToolCall_TheToolCallWins()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, TEXT_AND_CALL);

        AiReply reply = await MakeClient(handler).AskAsync(OneMessage(), TwoArms(), CancellationToken.None);

        Assert.IsTrue(reply.IsArmCall);
        Assert.AreEqual("list_showings", reply.ArmName);
        Assert.AreEqual("call_2", reply.ArmCallId);
    }

    [TestMethod]
    public async Task AskAsync_ToolCallAndItsResult_AreSentWithTheSameCallId()
    {
        FakeHttpHandler handler = new FakeHttpHandler(HttpStatusCode.OK, GOOD_JSON);
        AgentMessage[] chat = new AgentMessage[]
        {
            new AgentMessage("user", "find Jaws"),
            new AgentMessage("assistant", "", "call_1", "search_films", "{\"title\":\"Jaws\"}"),
            new AgentMessage("tool", "3 | Jaws | Thriller", "call_1")
        };

        await MakeClient(handler).AskAsync(chat, TwoArms(), CancellationToken.None);

        using (JsonDocument document = JsonDocument.Parse(handler.LastBody))
        {
            JsonElement messages = document.RootElement.GetProperty("messages");
            Assert.AreEqual(3, messages.GetArrayLength());

            JsonElement call = messages[1].GetProperty("tool_calls")[0];
            Assert.AreEqual("call_1", call.GetProperty("id").GetString());
            Assert.AreEqual("function", call.GetProperty("type").GetString());
            Assert.AreEqual("search_films", call.GetProperty("function").GetProperty("name").GetString());
            Assert.AreEqual("{\"title\":\"Jaws\"}", call.GetProperty("function").GetProperty("arguments").GetString());

            Assert.AreEqual("tool", messages[2].GetProperty("role").GetString());
            Assert.AreEqual("call_1", messages[2].GetProperty("tool_call_id").GetString());
            Assert.AreEqual("3 | Jaws | Thriller", messages[2].GetProperty("content").GetString());
        }
    }

    [TestMethod]
    public void ArmCall_KeepsTheCallId()
    {
        AiReply reply = AiReply.ArmCall("search_films", new AgentInput[0], "call_9");

        Assert.AreEqual("call_9", reply.ArmCallId);
    }

    [TestMethod]
    public void ArmCall_WithoutAnId_HasAnEmptyId()
    {
        AiReply reply = AiReply.ArmCall("search_films", new AgentInput[0]);

        Assert.AreEqual("", reply.ArmCallId);
    }
}

