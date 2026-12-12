// the starter questions and quick replies of the chat panel (card 522) (owner: divyesh)
using CinemaBooking.Agent;
using CinemaBooking.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class ChatStartersTests
    {
        private static readonly string[] PAGES = { "films", "film", "seats", "details", "ticket", "bookings", "account", "" };

        [TestMethod]
        public void For_EveryPageAndRole_GivesThreeStarters()
        {
            foreach (Role role in new[] { Role.Guest, Role.Customer, Role.Staff, Role.Admin })
            {
                foreach (string page in PAGES)
                {
                    Assert.AreEqual(3, ChatStarters.For(page, role).Length, page + " for " + role);
                }
            }
        }

        [TestMethod]
        public void For_FilmPage_AsksAboutSeatsForThatFilm()
        {
            CollectionAssert.Contains(ChatStarters.For("film", Role.Guest), "Best seats for 2 tonight?");
        }

        [TestMethod]
        public void For_MyBookingsAsMember_AsksWhatTheyBooked()
        {
            CollectionAssert.Contains(ChatStarters.For("bookings", Role.Customer), "What did I book?");
        }

        [TestMethod]
        public void For_Admin_GetsTheBrief()
        {
            CollectionAssert.Contains(ChatStarters.For("films", Role.Admin), "What does today look like?");
        }

        [TestMethod]
        public void For_GuestAndMember_NeverSeeStaffOrAdminStarters()
        {
            string[] admin_only = ChatStarters.For("", Role.Admin);
            string[] staff_only = ChatStarters.For("", Role.Staff);
            foreach (Role role in new[] { Role.Guest, Role.Customer })
            {
                foreach (string page in PAGES)
                {
                    foreach (string starter in ChatStarters.For(page, role))
                    {
                        Assert.IsFalse(starter == "What does today look like?" || starter == "Which showings are quiet this week?",
                            role + " on " + page + " got an admin starter");
                        Assert.IsFalse(starter == "Find booking CB-", role + " on " + page + " got a staff starter");
                    }
                }
            }
            Assert.AreEqual(3, admin_only.Length);
            Assert.AreEqual(3, staff_only.Length);
        }

        [TestMethod]
        public void For_Guest_NeverAsksMemberOnlyQuestions()
        {
            foreach (string page in PAGES)
            {
                CollectionAssert.DoesNotContain(ChatStarters.For(page, Role.Guest), "How far am I from the next tier?");
                CollectionAssert.DoesNotContain(ChatStarters.For(page, Role.Guest), "What did I book?");
            }
        }

        [TestMethod]
        public void RepliesAfter_AProposal_OffersOtherSeatsOrAnotherTime()
        {
            BookingProposal proposal = new BookingProposal(10, "Harbour Lights", DateTime.Today.AddHours(20), new[] { "C5", "C6" }, 400m, 0m, 40, 0);
            string[] replies = ChatStarters.RepliesAfter(new AgentResult("proposal", proposal), Role.Customer);

            CollectionAssert.AreEqual(new[] { ChatStarters.OTHER_SEATS, ChatStarters.ANOTHER_TIME }, replies);
        }

        [TestMethod]
        public void RepliesAfter_NoSeatsTogether_OffersAnotherShowing()
        {
            string[] replies = ChatStarters.RepliesAfter(new AgentResult("no seats together", null), Role.Guest);

            CollectionAssert.Contains(replies, ChatStarters.ANOTHER_SHOWING);
        }

        [TestMethod]
        public void RepliesAfter_APlainAnswer_GivesTwoOrThreeButtons()
        {
            foreach (Role role in new[] { Role.Guest, Role.Customer, Role.Staff, Role.Admin })
            {
                int count = ChatStarters.RepliesAfter(new AgentResult("Harbour Lights is on at 20:00", null), role).Length;
                Assert.IsTrue(count >= 2 && count <= 3, role + " got " + count);
            }
        }
    }
}
