// sends the chat to the ai web api with httpclient and reads the reply (owner: shankar)
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using CinemaBooking.Models;

namespace CinemaBooking.Agent
{
    public class AiClient : IAiClient
    {
        private const int CALL_TIMEOUT_SECONDS = 20;
        private const int TOO_MANY_REQUESTS = 429;
        private const int UNAUTHORIZED = 401;
        private const int MAX_RETRY_WAIT_SECONDS = 10;
        private const string PLACEHOLDER_KEY = "FAKE-API-KEY-REPLACE-ME";

        private const string NO_KEY_MESSAGE = "the AI assistant is off: no API key in appsettings.json";
        private const string NO_ENDPOINT_MESSAGE = "the AI assistant is off: no valid Endpoint in appsettings.json";
        private const string BUSY_MESSAGE = "the AI is busy, please wait a minute and try again";
        private const string TIMEOUT_MESSAGE = "the AI did not answer within 20 seconds, please try again";
        private const string NO_NETWORK_MESSAGE = "the AI could not be reached, check the internet connection";
        private const string BAD_JSON_MESSAGE = "the AI sent an answer we could not read";
        private const string STOPPED_MESSAGE = "the request was stopped";
        private const string ALREADY_WORKING_MESSAGE = "the AI is already working on a request, please wait";
        private const string KEY_REFUSED_MESSAGE = "the AI key was refused";
        private const string FUNCTION_TYPE = "function";
        private const string OBJECT_TYPE = "object";
        private const string STRING_TYPE = "string";

        // set as the detail of an empty or unreadable answer, so the loop knows one more try may work (card 522)
        public const string UNREADABLE_DETAIL = "the answer was empty or could not be read";

        // the gpt-oss models think before every answer, low effort keeps each step quick (card 522)
        private const string THINKING_MODEL_START = "openai/gpt-oss";
        private const string LOW_EFFORT = "low";
        private const string ARRAY_TYPE = "array";
        private const string SEAT_CODES_INPUT = "seat_codes";
        private const string TOOL_CHOICE_AUTO = "auto";

        private readonly HttpClient _http_client;
        private readonly string _endpoint;
        private readonly string _model_name;
        private readonly string _api_key;

        // one call at a time: a second call is refused at once and never waits in a queue (card 468)
        private readonly SemaphoreSlim _one_call_at_a_time = new SemaphoreSlim(1, 1);

        public AiClient(string endpoint, string model_name, string api_key, HttpMessageHandler handler)
        {
            _http_client = new HttpClient(handler);
            _http_client.Timeout = TimeSpan.FromSeconds(CALL_TIMEOUT_SECONDS);
            _endpoint = endpoint;
            _model_name = model_name;
            _api_key = api_key;
        }

        public async Task<AiReply> AskAsync(AgentMessage[] messages, ArmInfo[] arms, CancellationToken cancel_token)
        {
            if (!HasRealKey())
            {
                return AiReply.Fail(NO_KEY_MESSAGE);
            }

            if (!HasValidEndpoint())
            {
                return AiReply.Fail(NO_ENDPOINT_MESSAGE);
            }

            if (cancel_token.IsCancellationRequested)
            {
                return AiReply.Fail(STOPPED_MESSAGE);
            }

            // waiting zero milliseconds means: take the place now or say no
            if (!await _one_call_at_a_time.WaitAsync(0))
            {
                return AiReply.Fail(ALREADY_WORKING_MESSAGE, AiFailureKind.Busy);
            }

            try
            {
                return await SendWithOneRetry(messages, arms, cancel_token);
            }
            finally
            {
                _one_call_at_a_time.Release();
            }
        }

        // sends the call, and on a first 429 with a usable Retry-After waits that long and tries once more
        private async Task<AiReply> SendWithOneRetry(AgentMessage[] messages, ArmInfo[] arms, CancellationToken cancel_token)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int status_number;
                string body;
                TimeSpan? retry_after;

                try
                {
                    HttpRequestMessage request = BuildRequest(messages, arms);
                    HttpResponseMessage response = await _http_client.SendAsync(request, cancel_token);
                    status_number = (int)response.StatusCode;
                    retry_after = response.Headers.RetryAfter?.Delta;
                    body = await response.Content.ReadAsStringAsync(cancel_token);
                }
                catch (OperationCanceledException)
                {
                    if (cancel_token.IsCancellationRequested)
                    {
                        return AiReply.Fail(STOPPED_MESSAGE);
                    }

                    return AiReply.Fail(TIMEOUT_MESSAGE, AiFailureKind.Timeout);
                }
                catch (HttpRequestException)
                {
                    return AiReply.Fail(NO_NETWORK_MESSAGE);
                }

                if (status_number == TOO_MANY_REQUESTS)
                {
                    if (attempt == 0 && CanWaitForRetry(retry_after))
                    {
                        try
                        {
                            await Task.Delay(retry_after!.Value, cancel_token);
                        }
                        catch (OperationCanceledException)
                        {
                            return AiReply.Fail(STOPPED_MESSAGE);
                        }

                        continue;
                    }

                    return AiReply.Fail(BUSY_MESSAGE, AiFailureKind.Busy);
                }

                if (status_number == UNAUTHORIZED)
                {
                    // the hint is for the developer only, the text the screen shows has no file name, no key and no body
                    Debug.WriteLine("AI: the key was refused, check the API key in appsettings.json");
                    return AiReply.Fail(KEY_REFUSED_MESSAGE, AiFailureKind.KeyRefused);
                }

                if (status_number < 200 || status_number > 299)
                {
                    return AiReply.Fail("the AI service returned an error (status " + status_number + ")", AiFailureKind.Other, ReadErrorDetail(body));
                }

                return ReadReplyText(body);
            }

            return AiReply.Fail(BUSY_MESSAGE, AiFailureKind.Busy);
        }

        // a wait is only used when the server gave a number of seconds and it is not longer than 10,
        // so the 20 second call limit and the 60 second agent limit still hold
        private static bool CanWaitForRetry(TimeSpan? retry_after)
        {
            if (retry_after == null)
            {
                return false;
            }

            return retry_after.Value >= TimeSpan.Zero && retry_after.Value <= TimeSpan.FromSeconds(MAX_RETRY_WAIT_SECONDS);
        }

        // builds the post request: the chat (and the tools, if there are any) as json in the body, the key in the header
        private HttpRequestMessage BuildRequest(AgentMessage[] messages, ArmInfo[] arms)
        {
            JsonArray message_array = new JsonArray();

            for (int index = 0; index < messages.Length; index++)
            {
                message_array.Add(BuildMessage(messages[index]));
            }

            JsonObject request_body = new JsonObject();
            request_body["model"] = _model_name;
            request_body["messages"] = message_array;

            if (_model_name.StartsWith(THINKING_MODEL_START, StringComparison.OrdinalIgnoreCase))
            {
                request_body["reasoning_effort"] = LOW_EFFORT;
            }

            // an empty tools list is refused by the api, so with no arms both fields are left out
            if (arms.Length > 0)
            {
                request_body["tools"] = BuildTools(arms);
                request_body["tool_choice"] = TOOL_CHOICE_AUTO;
            }

            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _api_key);
            request.Content = new StringContent(request_body.ToJsonString(), Encoding.UTF8, "application/json");
            return request;
        }

        // one chat message as json: plain text, a tool call the ai asked for, or the result of that call
        private static JsonObject BuildMessage(AgentMessage message)
        {
            JsonObject one_message = new JsonObject();
            one_message["role"] = message.Role;

            if (message.ToolName != "")
            {
                JsonObject function = new JsonObject();
                function["name"] = message.ToolName;
                function["arguments"] = message.ToolArguments;

                JsonObject call = new JsonObject();
                call["id"] = message.ToolCallId;
                call["type"] = FUNCTION_TYPE;
                call["function"] = function;

                JsonArray calls = new JsonArray();
                calls.Add(call);

                one_message["content"] = null;
                one_message["tool_calls"] = calls;
                return one_message;
            }

            one_message["content"] = message.Text;

            if (message.ToolCallId != "")
            {
                one_message["tool_call_id"] = message.ToolCallId;
            }

            return one_message;
        }

        // the arm list as the api wants it: name, description and one text property for every input
        private static JsonArray BuildTools(ArmInfo[] arms)
        {
            JsonArray tools = new JsonArray();

            for (int arm_index = 0; arm_index < arms.Length; arm_index++)
            {
                JsonObject properties = new JsonObject();

                for (int input_index = 0; input_index < arms[arm_index].InputNames.Length; input_index++)
                {
                    string input_name = arms[arm_index].InputNames[input_index];
                    JsonObject property = new JsonObject();

                    // some models send a seat list as an array, so seat_codes takes text or a list of text (card 522)
                    if (input_name == SEAT_CODES_INPUT)
                    {
                        JsonObject item = new JsonObject();
                        item["type"] = STRING_TYPE;
                        property["type"] = new JsonArray(STRING_TYPE, ARRAY_TYPE);
                        property["items"] = item;
                    }
                    else
                    {
                        property["type"] = STRING_TYPE;
                    }
                    properties[input_name] = property;
                }

                JsonObject parameters = new JsonObject();
                parameters["type"] = OBJECT_TYPE;
                parameters["properties"] = properties;

                JsonObject function = new JsonObject();
                function["name"] = arms[arm_index].Name;
                function["description"] = arms[arm_index].Description;
                function["parameters"] = parameters;

                JsonObject tool = new JsonObject();
                tool["type"] = FUNCTION_TYPE;
                tool["function"] = function;
                tools.Add(tool);
            }

            return tools;
        }

        // the error.message of a refused call, cut short, so the audit says why, the key is never in it (card 522)
        private static string ReadErrorDetail(string body)
        {
            const int MAX_DETAIL_LETTERS = 200;
            if (string.IsNullOrWhiteSpace(body))
            {
                return "";
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(body))
                {
                    JsonElement root = document.RootElement;
                    if (root.ValueKind == JsonValueKind.Object
                        && root.TryGetProperty("error", out JsonElement error)
                        && error.ValueKind == JsonValueKind.Object)
                    {
                        string detail = ReadString(error, "message");
                        return detail.Length > MAX_DETAIL_LETTERS ? detail.Substring(0, MAX_DETAIL_LETTERS) : detail;
                    }
                }
            }
            catch (JsonException)
            {
                return "";
            }
            return "";
        }

        // pulls choices[0].message.content out of the reply, or says the answer could not be read
        private static AiReply ReadReplyText(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(body))
                {
                    return FindContent(document.RootElement);
                }
            }
            catch (JsonException)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }
        }

        // walks choices -> first choice -> message, then reads a tool call or the text content
        private static AiReply FindContent(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("choices", out JsonElement choices)
                || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() == 0)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            JsonElement first_choice = choices[0];

            if (first_choice.ValueKind != JsonValueKind.Object
                || !first_choice.TryGetProperty("message", out JsonElement message)
                || message.ValueKind != JsonValueKind.Object)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            // a tool call wins over text, and only the first call is used (card 529)
            if (message.TryGetProperty("tool_calls", out JsonElement tool_calls)
                && tool_calls.ValueKind == JsonValueKind.Array
                && tool_calls.GetArrayLength() > 0)
            {
                return ReadToolCall(tool_calls[0]);
            }

            if (!message.TryGetProperty("content", out JsonElement content)
                || content.ValueKind != JsonValueKind.String)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            string? text = content.GetString();

            if (string.IsNullOrWhiteSpace(text))
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            return AiReply.Ok(text);
        }

        // one tool call: its name is needed, the id and the arguments are read as well as they can be
        private static AiReply ReadToolCall(JsonElement call)
        {
            if (call.ValueKind != JsonValueKind.Object
                || !call.TryGetProperty("function", out JsonElement function)
                || function.ValueKind != JsonValueKind.Object)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            string arm_name = ReadString(function, "name");

            if (string.IsNullOrWhiteSpace(arm_name))
            {
                return AiReply.Fail(BAD_JSON_MESSAGE, AiFailureKind.Other, UNREADABLE_DETAIL);
            }

            string call_id = ReadString(call, "id");
            AgentInput[] arm_inputs = ReadArguments(ReadString(function, "arguments"));
            return AiReply.ArmCall(arm_name, arm_inputs, call_id);
        }

        // the text of a property, or an empty text when it is missing or not text
        private static string ReadString(JsonElement parent, string property_name)
        {
            if (parent.TryGetProperty(property_name, out JsonElement value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? "";
            }

            return "";
        }

        // the arguments arrive as a json text inside the json, unreadable ones give no inputs
        // so Tools answers "bad input" and the ai can try again
        private static AgentInput[] ReadArguments(string arguments_text)
        {
            if (string.IsNullOrWhiteSpace(arguments_text))
            {
                return new AgentInput[0];
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(arguments_text))
                {
                    JsonElement root = document.RootElement;

                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        return new AgentInput[0];
                    }

                    int count = 0;

                    foreach (JsonProperty property in root.EnumerateObject())
                    {
                        count++;
                    }

                    AgentInput[] inputs = new AgentInput[count];
                    int position = 0;

                    foreach (JsonProperty property in root.EnumerateObject())
                    {
                        inputs[position] = new AgentInput(property.Name, ValueAsText(property.Value));
                        position++;
                    }

                    return inputs;
                }
            }
            catch (JsonException)
            {
                return new AgentInput[0];
            }
        }

        // text stays text, a number or anything else is handed over as its own text, Tools does the TryParse
        private static string ValueAsText(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? "";
            }

            // a list of text becomes one comma text, the form the arms read (card 522)
            if (value.ValueKind == JsonValueKind.Array)
            {
                string joined = "";
                foreach (JsonElement item in value.EnumerateArray())
                {
                    string part = item.ValueKind == JsonValueKind.String ? item.GetString() ?? "" : item.GetRawText();
                    joined += (joined == "" ? "" : ",") + part;
                }
                return joined;
            }

            return value.GetRawText();
        }

        // true only when the key is filled in and is not the placeholder from the example file
        private bool HasRealKey()
        {
            if (string.IsNullOrWhiteSpace(_api_key))
            {
                return false;
            }

            return _api_key.Trim() != PLACEHOLDER_KEY;
        }


        // true only when the endpoint is a full http or https web address
        private bool HasValidEndpoint()
        {
            Uri? endpoint_uri;

            if (!Uri.TryCreate(_endpoint, UriKind.Absolute, out endpoint_uri))
            {
                return false;
            }

            return endpoint_uri.Scheme == Uri.UriSchemeHttps || endpoint_uri.Scheme == Uri.UriSchemeHttp;
        }
    }
}
