// sends the chat to the ai web api with httpclient and reads the reply (owner: shankar)
using System;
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
        private const string PLACEHOLDER_KEY = "FAKE-API-KEY-REPLACE-ME";

        private const string NO_KEY_MESSAGE = "the AI assistant is off: no API key in appsettings.json";
        private const string NO_ENDPOINT_MESSAGE = "the AI assistant is off: no valid Endpoint in appsettings.json";
        private const string BUSY_MESSAGE = "the AI is busy, please wait a minute and try again";
        private const string TIMEOUT_MESSAGE = "the AI did not answer within 20 seconds, please try again";
        private const string NO_NETWORK_MESSAGE = "the AI could not be reached, check the internet connection";
        private const string BAD_JSON_MESSAGE = "the AI sent an answer we could not read";
        private const string STOPPED_MESSAGE = "the request was stopped";

        private readonly HttpClient _http_client;
        private readonly string _endpoint;
        private readonly string _model_name;
        private readonly string _api_key;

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

            int status_number;
            string body;

            try
            {
                HttpRequestMessage request = BuildRequest(messages);
                HttpResponseMessage response = await _http_client.SendAsync(request, cancel_token);
                status_number = (int)response.StatusCode;
                body = await response.Content.ReadAsStringAsync(cancel_token);
            }
            catch (OperationCanceledException)
            {
                if (cancel_token.IsCancellationRequested)
                {
                    return AiReply.Fail(STOPPED_MESSAGE);
                }

                return AiReply.Fail(TIMEOUT_MESSAGE);
            }
            catch (HttpRequestException)
            {
                return AiReply.Fail(NO_NETWORK_MESSAGE);
            }

            if (status_number == TOO_MANY_REQUESTS)
            {
                return AiReply.Fail(BUSY_MESSAGE);
            }

            if (status_number < 200 || status_number > 299)
            {
                return AiReply.Fail("the AI service returned an error (status " + status_number + ")");
            }

            return ReadReplyText(body);
        }

        // builds the post request: the chat as json in the body, the key in the header
        private HttpRequestMessage BuildRequest(AgentMessage[] messages)
        {
            JsonArray message_array = new JsonArray();

            for (int index = 0; index < messages.Length; index++)
            {
                JsonObject one_message = new JsonObject();
                one_message["role"] = messages[index].Role;
                one_message["content"] = messages[index].Text;
                message_array.Add(one_message);
            }

            JsonObject request_body = new JsonObject();
            request_body["model"] = _model_name;
            request_body["messages"] = message_array;

            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _api_key);
            request.Content = new StringContent(request_body.ToJsonString(), Encoding.UTF8, "application/json");
            return request;
        }

        // pulls choices[0].message.content out of the reply, or says the answer could not be read
        private static AiReply ReadReplyText(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return AiReply.Fail(BAD_JSON_MESSAGE);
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
                return AiReply.Fail(BAD_JSON_MESSAGE);
            }
        }

        // walks choices -> first choice -> message -> content, checking each step
        private static AiReply FindContent(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("choices", out JsonElement choices)
                || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() == 0)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE);
            }

            JsonElement first_choice = choices[0];

            if (first_choice.ValueKind != JsonValueKind.Object
                || !first_choice.TryGetProperty("message", out JsonElement message)
                || message.ValueKind != JsonValueKind.Object
                || !message.TryGetProperty("content", out JsonElement content)
                || content.ValueKind != JsonValueKind.String)
            {
                return AiReply.Fail(BAD_JSON_MESSAGE);
            }

            string? text = content.GetString();

            if (string.IsNullOrWhiteSpace(text))
            {
                return AiReply.Fail(BAD_JSON_MESSAGE);
            }

            return AiReply.Ok(text);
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
