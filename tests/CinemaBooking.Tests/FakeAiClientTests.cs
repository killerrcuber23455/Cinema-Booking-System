// checks that the fake ai client behaves, so the agent tests can trust it (owner: akilesh)
using System.Threading;
using System.Threading.Tasks;
using CinemaBooking.Agent;
using CinemaBooking.Models;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class FakeAiClientTests
    {
        [TestMethod]
        public async Task AskAsync_TwoReplies_GivenInOrder()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("first"), AiReply.Ok("second"));

            AiReply one = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);
            AiReply two = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);

            Assert.AreEqual("first", one.Text);
            Assert.AreEqual("second", two.Text);
        }

        [TestMethod]
        public async Task AskAsync_RepliesRunOut_LastOneRepeats()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("first"), AiReply.Ok("last"));

            await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);
            await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);
            AiReply third = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);

            Assert.AreEqual("last", third.Text);
        }

        [TestMethod]
        public async Task AskAsync_EachCall_IsCounted()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("hi"));

            await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);
            await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);
            await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);

            Assert.AreEqual(3, fake.CallCount);
        }

        [TestMethod]
        public async Task AskAsync_FailReply_IsGivenBack()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Fail("the AI is busy, please wait a minute and try again"));

            AiReply reply = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);

            Assert.IsFalse(reply.IsOk);
            Assert.AreEqual("the AI is busy, please wait a minute and try again", reply.ErrorMessage);
        }

        [TestMethod]
        public async Task AskAsync_NoScriptedReply_ReturnsAFailReply()
        {
            FakeAiClient fake = new FakeAiClient();

            AiReply reply = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  CancellationToken.None);

            Assert.IsFalse(reply.IsOk);
        }

        [TestMethod]
        public async Task AskAsync_AlreadyCancelled_ReturnsStoppedMessage()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("hi"));
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            AiReply reply = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  source.Token);

            Assert.IsFalse(reply.IsOk);
            Assert.AreEqual("the request was stopped", reply.ErrorMessage);
        }

        [TestMethod]
        public async Task AskAsync_CancelledWhileWaiting_ReturnsStoppedMessage()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("hi"));
            fake.DelayMilliseconds = 5000;
            CancellationTokenSource source = new CancellationTokenSource();
            source.CancelAfter(50);

            AiReply reply = await fake.AskAsync(new AgentMessage[0], new ArmInfo[0],  source.Token);

            Assert.IsFalse(reply.IsOk);
            Assert.AreEqual("the request was stopped", reply.ErrorMessage);
        }

        [TestMethod]
        public async Task AskAsync_LastMessages_AreTheOnesSent()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("hi"));
            AgentMessage[] sent = new AgentMessage[0];

            await fake.AskAsync(sent, new ArmInfo[0], CancellationToken.None);

            Assert.AreSame(sent, fake.LastMessages);
        }

        [TestMethod]
        public async Task AskAsync_RecordsTheArmList()
        {
            FakeAiClient fake = new FakeAiClient(AiReply.Ok("hi"));
            ArmInfo[] arms = { new ArmInfo("search_films", "finds films", new string[] { "title", "genre" }) };

            await fake.AskAsync(new AgentMessage[0], arms, CancellationToken.None);

            Assert.AreEqual(1, fake.LastArms.Length);
            Assert.AreEqual("search_films", fake.LastArms[0].Name);
        }
    }
}
