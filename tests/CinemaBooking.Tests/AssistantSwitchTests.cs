// the admin's switch for the chat assistant (card 510) (owner: divyesh)
using CinemaBooking.Agent;
using CinemaBooking.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class AssistantSwitchTests
    {
        [TestMethod]
        public void NewSwitch_IsOn()
        {
            Assert.IsTrue(new AssistantSwitch().IsOn);
        }

        [TestMethod]
        public void Set_Admin_TurnsItOffAndOnAgain()
        {
            AssistantSwitch assistant = new AssistantSwitch();

            Assert.IsTrue(assistant.Set(Role.Admin, false, out string error_message));
            Assert.AreEqual("", error_message);
            Assert.IsFalse(assistant.IsOn);

            Assert.IsTrue(assistant.Set(Role.Admin, true, out _));
            Assert.IsTrue(assistant.IsOn);
        }

        [TestMethod]
        [DataRow(Role.Guest)]
        [DataRow(Role.Customer)]
        [DataRow(Role.Staff)]
        public void Set_NotAnAdmin_IsRefusedAndNothingChanges(Role role)
        {
            AssistantSwitch assistant = new AssistantSwitch();

            Assert.IsFalse(assistant.Set(role, false, out string error_message));
            Assert.AreEqual("only an admin can turn the assistant on or off", error_message);
            Assert.IsTrue(assistant.IsOn);
        }

        [TestMethod]
        public void HasKey_OnlyARealKeyCounts()
        {
            Assert.IsFalse(AssistantSwitch.HasKey(null));
            Assert.IsFalse(AssistantSwitch.HasKey("   "));
            Assert.IsFalse(AssistantSwitch.HasKey("FAKE-API-KEY-REPLACE-ME"));
            Assert.IsTrue(AssistantSwitch.HasKey("gsk_test_123"));
        }
    }
}
