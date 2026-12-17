// one named value the ai sends to an arm (owner: shankar)
namespace CinemaBooking.Agent
{
    public class AgentInput
    {
        public string Name {  get; }
        public string Value { get; }

        public AgentInput(string name, string value)
        {
            Name = name;
            Value = value;
        }
    }
}
