// automated ui tests for the sign in, sign up and find booking forms, card 491 (owner: irwin)
// each test makes the real form with the fakes, types in its boxes, clicks its button with PerformClick
// and reads the message the form shows. no package is used, only MSTest and Windows Forms from .NET.
// windows forms controls must be made on an STA thread, so every test here is [STATestMethod]:
// MSTest then runs that test on its own STA thread. the pseudocode is in docs/design/ui-tests.md
using System.Windows.Forms;
using CinemaBooking.Data;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Tests.Fakes;
using CinemaBooking.UI;

namespace CinemaBooking.Tests;

[TestClass]
[DoNotParallelize]
public class UiFormTests
{
    private const string NAME = "Ann Lee";
    private const string EMAIL = "ann@example.com";
    private const string PHONE = "07123456789";
    private const string PASSWORD = "Secret123";
    private const string WRONG_PASSWORD = "Wrong999";
    private const string WRONG_LOGIN_MESSAGE = "email or password is wrong";
    private const string EMAIL_USED_MESSAGE = "this email is already used";
    private const string REFERENCE = "CB-TEST-0001";
    private const string GUEST_EMAIL = "kevin@example.com";
    private const string EMPTY_REFERENCE_MESSAGE = "booking reference cannot be empty";
    private const int WAIT_SECONDS = 5;

    private FakeDatabase _database = new FakeDatabase();
    private FakeUserRepository _users = new FakeUserRepository();
    private AuthService _auth_service = null!;

    [TestInitialize]
    public void SetUp()
    {
        _database = new FakeDatabase();
        _users = new FakeUserRepository();
        _auth_service = new AuthService(_users, new MemberService(_database));
    }

    // ---------- helpers ----------

    // every text box inside the control, in the order the form added them.
    // the forms put each box inside a rounded frame, so the search also looks inside every child
    private static TextBox[] FindTextBoxes(Control control)
    {
        List<TextBox> found = new List<TextBox>();
        AddTextBoxes(control, found);
        return found.ToArray();
    }

    private static void AddTextBoxes(Control control, List<TextBox> found)
    {
        foreach (Control child in control.Controls)
        {
            if (child is TextBox box)
            {
                found.Add(box);
            }

            AddTextBoxes(child, found);
        }
    }

    // the button that shows this text, the test fails if the form has none
    private static Button FindButton(Control control, string text)
    {
        Button? button = FindButtonOrNull(control, text);
        Assert.IsNotNull(button, "no button with the text " + text);
        return button;
    }

    private static Button? FindButtonOrNull(Control control, string text)
    {
        foreach (Control child in control.Controls)
        {
            if (child is Button button && button.Text == text)
            {
                return button;
            }

            Button? inner = FindButtonOrNull(child, text);
            if (inner != null)
            {
                return inner;
            }
        }

        return null;
    }

    // the text of every label in the form, one per line, so a test can check which message is shown
    private static string AllLabelText(Control control)
    {
        string all_text = "";

        foreach (Control child in control.Controls)
        {
            if (child is Label label)
            {
                all_text += label.Text + "\n";
            }

            all_text += AllLabelText(child);
        }

        return all_text;
    }

    // the forms run the login, the sign up and the search on a background thread, and the answer comes back
    // as a message to the form's thread. so the test lets Windows Forms handle its waiting messages until the form is done
    private static void WaitUntil(Func<bool> is_done)
    {
        DateTime give_up_time = DateTime.Now.AddSeconds(WAIT_SECONDS);

        while (!is_done() && DateTime.Now < give_up_time)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }

        // a form that never finishes fails here, so a timeout is not mixed up with a wrong message
        if (!is_done())
        {
            Assert.Fail("the form did not finish in " + WAIT_SECONDS + " seconds");
        }
    }

    // clicks the button the way a user would, then waits until the form has finished:
    // every form turns its button off while it works and on again when the answer is shown
    private static void ClickAndWait(Button button)
    {
        button.PerformClick();
        WaitUntil(() => button.Enabled);
    }

    // a customer account with a member, saved with a real salted hash like the program does
    private void AddCustomer(string email)
    {
        Member member = new Member(0, NAME, email, PHONE, Tier.Standard, 0, 0, DateTime.Now);
        int member_id = _database.SaveMember(member);
        string salt = PasswordHasher.GenerateSalt();
        _users.SaveUser(email, PasswordHasher.HashPassword(PASSWORD, salt), salt, Role.Customer, member_id);
    }

    // the find booking page gets small functions, like the main window gives it, here over the fake database
    private FindBookingForm MakeFindBookingForm()
    {
        return new FindBookingForm(
            (reference, email) =>
            {
                Booking? found = BookingLookup.Find(_database, reference, email, out string find_error);
                return (found, find_error);
            },
            (reference, email) => (false, "cancel is not used in these tests"),
            showing_id => "Showing " + showing_id,
            message => { });
    }

    private void SaveGuestBooking()
    {
        Booking booking = new Booking(0, REFERENCE, 1, null, "Kevin", GUEST_EMAIL, "5712 3456",
            new string[] { "C5" }, 250m, 0, 0, BookingStatus.Confirmed, new DateTime(2026, 11, 20, 10, 0, 0));
        _database.SaveBooking(booking);
    }

    // ---------- LoginForm ----------

    // UI-01: the right email and password sign the customer in
    [STATestMethod]
    public void LoginForm_RightEmailAndPassword_SignsIn()
    {
        AddCustomer(EMAIL);
        string signed_in_email = "";
        Role signed_in_role = Role.Guest;
        using LoginForm form = new LoginForm(_auth_service,
            (role, member, email) => { signed_in_role = role; signed_in_email = email; }, () => { }, () => { });
        TextBox[] boxes = FindTextBoxes(form);
        boxes[LoginInput.BOX_EMAIL].Text = EMAIL;
        boxes[LoginInput.BOX_PASSWORD].Text = PASSWORD;

        ClickAndWait(FindButton(form, "Sign in"));

        Assert.AreEqual(EMAIL, signed_in_email);
        Assert.AreEqual(Role.Customer, signed_in_role);
    }

    // UI-02: empty boxes show a message under each box and nobody signs in
    [STATestMethod]
    public void LoginForm_EmptyBoxes_ShowsAMessageUnderEachBox()
    {
        string signed_in_email = "";
        using LoginForm form = new LoginForm(_auth_service,
            (role, member, email) => signed_in_email = email, () => { }, () => { });

        ClickAndWait(FindButton(form, "Sign in"));

        // the words come from LoginInput, so this checks the form shows them; LoginInputTests checks the words themselves
        string shown = AllLabelText(form);
        string[] expected = LoginInput.CheckBoxes("", "");
        StringAssert.Contains(shown, expected[LoginInput.BOX_EMAIL]);
        StringAssert.Contains(shown, expected[LoginInput.BOX_PASSWORD]);
        Assert.AreEqual("", signed_in_email);
    }

    // UI-03: a wrong password shows the login message, clears the password box and nobody signs in
    [STATestMethod]
    public void LoginForm_WrongPassword_ShowsTheWrongLoginMessage()
    {
        AddCustomer(EMAIL);
        string signed_in_email = "";
        using LoginForm form = new LoginForm(_auth_service,
            (role, member, email) => signed_in_email = email, () => { }, () => { });
        TextBox[] boxes = FindTextBoxes(form);
        boxes[LoginInput.BOX_EMAIL].Text = EMAIL;
        boxes[LoginInput.BOX_PASSWORD].Text = WRONG_PASSWORD;

        ClickAndWait(FindButton(form, "Sign in"));

        StringAssert.Contains(AllLabelText(form), WRONG_LOGIN_MESSAGE);
        Assert.AreEqual("", boxes[LoginInput.BOX_PASSWORD].Text);
        Assert.AreEqual("", signed_in_email);
    }

    // ---------- SignUpForm ----------

    // UI-04: all five boxes right make the account
    [STATestMethod]
    public void SignUpForm_AllBoxesRight_MakesTheAccount()
    {
        string created_email = "";
        using SignUpForm form = new SignUpForm(_auth_service, email => created_email = email, () => { });
        TextBox[] boxes = FindTextBoxes(form);
        boxes[SignUpInput.BOX_NAME].Text = NAME;
        boxes[SignUpInput.BOX_EMAIL].Text = EMAIL;
        boxes[SignUpInput.BOX_PHONE].Text = PHONE;
        boxes[SignUpInput.BOX_PASSWORD].Text = PASSWORD;
        boxes[SignUpInput.BOX_CONFIRM_PASSWORD].Text = PASSWORD;

        ClickAndWait(FindButton(form, "Create account"));

        Assert.AreEqual(EMAIL, created_email);
        Assert.IsNotNull(_users.FindByEmail(EMAIL));
    }

    // UI-05: empty boxes show the rule messages and no account is made
    [STATestMethod]
    public void SignUpForm_EmptyBoxes_ShowsTheRuleMessages()
    {
        string created_email = "";
        using SignUpForm form = new SignUpForm(_auth_service, email => created_email = email, () => { });

        ClickAndWait(FindButton(form, "Create account"));

        // the words come from SignUpInput, so this checks the form shows them; SignUpInputTests checks the words themselves
        string shown = AllLabelText(form);
        string[] expected = SignUpInput.CheckBoxes("", "", "", "", "");
        StringAssert.Contains(shown, expected[SignUpInput.BOX_NAME]);
        StringAssert.Contains(shown, expected[SignUpInput.BOX_EMAIL]);
        StringAssert.Contains(shown, expected[SignUpInput.BOX_PHONE]);
        StringAssert.Contains(shown, expected[SignUpInput.BOX_PASSWORD]);
        Assert.AreEqual("", created_email);
    }

    // UI-06: an email that already has an account is refused
    [STATestMethod]
    public void SignUpForm_EmailAlreadyUsed_ShowsTheEmailUsedMessage()
    {
        _users.SaveUser(EMAIL, "hash", "salt", Role.Admin, null);
        string created_email = "";
        using SignUpForm form = new SignUpForm(_auth_service, email => created_email = email, () => { });
        TextBox[] boxes = FindTextBoxes(form);
        boxes[SignUpInput.BOX_NAME].Text = NAME;
        boxes[SignUpInput.BOX_EMAIL].Text = EMAIL;
        boxes[SignUpInput.BOX_PHONE].Text = PHONE;
        boxes[SignUpInput.BOX_PASSWORD].Text = PASSWORD;
        boxes[SignUpInput.BOX_CONFIRM_PASSWORD].Text = PASSWORD;

        ClickAndWait(FindButton(form, "Create account"));

        StringAssert.Contains(AllLabelText(form), EMAIL_USED_MESSAGE);
        Assert.AreEqual("", created_email);
    }

    // ---------- FindBookingForm ----------

    // UI-07: the right reference and email show the booking
    [STATestMethod]
    public void FindBookingForm_RightReferenceAndEmail_ShowsTheBooking()
    {
        SaveGuestBooking();
        using FindBookingForm form = MakeFindBookingForm();
        TextBox[] boxes = FindTextBoxes(form);
        boxes[0].Text = REFERENCE;
        boxes[1].Text = GUEST_EMAIL;

        ClickAndWait(FindButton(form, "Find booking"));

        string shown = AllLabelText(form);
        StringAssert.Contains(shown, "Reference: " + REFERENCE);
        StringAssert.Contains(shown, "Status: Confirmed");
    }

    // UI-08: empty boxes show the empty reference message
    [STATestMethod]
    public void FindBookingForm_EmptyBoxes_ShowsTheEmptyReferenceMessage()
    {
        SaveGuestBooking();
        using FindBookingForm form = MakeFindBookingForm();

        ClickAndWait(FindButton(form, "Find booking"));

        string shown = AllLabelText(form);
        StringAssert.Contains(shown, EMPTY_REFERENCE_MESSAGE);
        Assert.IsFalse(shown.Contains("Reference: "), "no booking should be shown");
    }

    // UI-09: the right reference with the wrong email finds nothing
    [STATestMethod]
    public void FindBookingForm_WrongEmail_ShowsNotFound()
    {
        SaveGuestBooking();
        using FindBookingForm form = MakeFindBookingForm();
        TextBox[] boxes = FindTextBoxes(form);
        boxes[0].Text = REFERENCE;
        boxes[1].Text = "someone@example.com";

        ClickAndWait(FindButton(form, "Find booking"));

        string shown = AllLabelText(form);
        StringAssert.Contains(shown, BookingLookup.NOT_FOUND_TEXT);
        Assert.IsFalse(shown.Contains("Reference: "), "no booking should be shown");
    }
}
