// one message in the AI agent memory: who said it and what was said (owner: kushal)
namespace CinemaBooking.Models
{
    public class AgentMessage
    {
        public string Role { get; }
        public string Text { get; }

        // only for the messages about a tool call, set by the agent loop (card 529, shankar):
        // the id the AI gave the call, the arm name and its inputs as a json text
        public string ToolCallId { get; }
        public string ToolName { get; }
        public string ToolArguments { get; }

        public AgentMessage(string role, string text, string tool_call_id = "", string tool_name = "", string tool_arguments = "")
        {
            Role = role;
            Text = text;
            ToolCallId = tool_call_id;
            ToolName = tool_name;
            ToolArguments = tool_arguments;
        }
    }
}