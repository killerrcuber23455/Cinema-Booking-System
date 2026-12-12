// the answer from the ai client: the reply text, or a plain error message (owner: shankar)
namespace CinemaBooking.Agent
{
    public class AiReply
    {
        public bool IsOk { get; }
        public string Text { get; }
        public string ErrorMessage { get; }

        // set only by ArmCall: the arm the ai wants to run and its inputs
        private bool _is_arm_call;
        private string _arm_name = "";
        private AgentInput[] _arm_inputs = new AgentInput[0];
        private string _arm_call_id = "";
        private AiFailureKind _kind = AiFailureKind.None;
        private string _detail = "";

        private AiReply(bool is_ok, string text, string error_message)
        {
            IsOk = is_ok;
            Text = text;
            ErrorMessage = error_message;
        }

        // good answer from the AI
        public static AiReply Ok(string text)
        {
            return new AiReply(true, text, "");
        }

        //something went wrong and message says what, the kind is Other
        public static AiReply Fail(string error_message)
        {
            return Fail(error_message, AiFailureKind.Other);
        }

        // the same, with the kind of failure so a screen can show the right short line (card 468)
        public static AiReply Fail(string error_message, AiFailureKind kind)
        {
            AiReply reply = new AiReply(false, "", error_message);
            reply._kind = kind;
            return reply;
        }

        // the same, with the reason the service gave, for the audit only and never shown on a screen (card 522)
        public static AiReply Fail(string error_message, AiFailureKind kind, string detail)
        {
            AiReply reply = Fail(error_message, kind);
            reply._detail = detail ?? "";
            return reply;
        }

        // the reason the service gave for a failed call, empty when it gave none (card 522)
        public string Detail
        {
            get { return _detail; }
        }

        // true when the ai asks us to run an arm instead of answering with text
        public bool IsArmCall
        {
            get { return _is_arm_call; }
        }

        public string ArmName
        {
            get { return _arm_name; }
        }

        public AgentInput[] ArmInputs
        {
            get { return _arm_inputs; }
        }

        // the id the AI gave the call, empty if it gave none (card 529)
        public string ArmCallId
        {
            get { return _arm_call_id; }
        }

        // why the call failed, so a screen can show the right short line without matching on text (card 468)
        public AiFailureKind Kind
        {
            get { return _kind; }
        }

        // the ai wants this arm run with these inputs
        public static AiReply ArmCall(string arm_name, AgentInput[] arm_inputs, string call_id = "")
        {
            AiReply reply = new AiReply(true, "", "");
            reply._is_arm_call = true;
            reply._arm_name = arm_name;
            reply._arm_inputs = arm_inputs;
            reply._arm_call_id = call_id;
            return reply;
        }
    }
}