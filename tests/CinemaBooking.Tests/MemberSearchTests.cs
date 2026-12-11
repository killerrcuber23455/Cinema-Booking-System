// the list of members under the staff desk's find box (card 453) (owner: divyesh)
// MemberService decides who may search and which members match, the page only shows the list
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CinemaBooking.Tests
{
    [TestClass]
    public class MemberSearchTests
    {
        private MemberService _service = null!;

        [TestInitialize]
        public void SetUp()
        {
            FakeDatabase database = new FakeDatabase();
            DateTime joined = new DateTime(2026, 1, 10);
            database.SaveMember(new Member(0, "Salman Joomun", "salman@gmail.com", "57001111", Tier.Standard, 0, 0, joined));
            database.SaveMember(new Member(0, "Anya Ramdin", "anya@example.mu", "57002222", Tier.Silver, 640, 1200, joined));
            database.SaveMember(new Member(0, "Sally Ah-Kee", "sally@example.mu", "57003333", Tier.Gold, 900, 2400, joined));
            database.SaveMember(new Member(0, "Ravi Bholah", "ravi.salt@example.mu", "57004444", Tier.Standard, 80, 80, joined));
            _service = new MemberService(database);
        }

        [TestMethod]
        public void SearchMembers_Staff_FindsByPartOfTheNameInNameOrder()
        {
            string error_message;
            Member[] found = _service.SearchMembers(Role.Staff, "sal", 5, out error_message);

            Assert.AreEqual("", error_message);
            Assert.AreEqual(3, found.Length, "Salman, Sally and Ravi (ravi.salt) all hold sal");
            Assert.AreEqual("Ravi Bholah", found[0].Name);
            Assert.AreEqual("Sally Ah-Kee", found[1].Name);
            Assert.AreEqual("Salman Joomun", found[2].Name);
        }

        [TestMethod]
        public void SearchMembers_FindsByPartOfTheEmailIgnoringCapitals()
        {
            Member[] found = _service.SearchMembers(Role.Admin, "  EXAMPLE.MU ", 5, out _);

            Assert.AreEqual(3, found.Length);
        }

        [TestMethod]
        public void SearchMembers_KeepsAtMostTheNumberAsked()
        {
            Member[] found = _service.SearchMembers(Role.Staff, "a", 5, out _);
            Assert.AreEqual(0, found.Length, "one letter is too short to search");

            found = _service.SearchMembers(Role.Staff, "sa", 2, out _);
            Assert.AreEqual(2, found.Length);
        }

        [TestMethod]
        public void SearchMembers_TooShort_GivesNoneAndNoMessage()
        {
            string error_message;
            Member[] found = _service.SearchMembers(Role.Staff, " s ", 5, out error_message);

            Assert.AreEqual(0, found.Length);
            Assert.AreEqual("", error_message);
            Assert.AreEqual(2, MemberService.SEARCH_MIN_LETTERS);
        }

        [TestMethod]
        public void SearchMembers_Customer_IsRefused()
        {
            string error_message;
            Member[] found = _service.SearchMembers(Role.Customer, "salman", 5, out error_message);

            Assert.AreEqual(0, found.Length);
            Assert.AreEqual("Only staff or admin can view members", error_message);
        }
    }
}
