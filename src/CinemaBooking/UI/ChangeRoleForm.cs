// the part of the settings page where an admin changes the role of another account (card 506, owner: divyesh)
// it only reads the two boxes and shows messages: the boxes are checked by ChangeRoleInput, the words come from
// ChangeRoleText and StaffAccountText, and the role is changed by AuthService.ChangeRole, which checks everything again
using System;
using System.Drawing;
using System.Windows.Forms;
using CinemaBooking.Models;
using CinemaBooking.Services;

namespace CinemaBooking.UI
{
    public class ChangeRoleForm : UserControl
    {
        private readonly AuthService _auth_service;

        // who is changing the role, AuthService checks again that this user is really an admin
        private readonly Role _acting_role;
        private readonly string _acting_email;

        // called with the success text, the main window shows it as a message at the top
        private readonly Action<string> _show_good_message;

        private readonly TextBox txtEmail = new TextBox();
        private readonly ComboBox cmbRole = new ComboBox();

        // one red message under each box, in the order of ChangeRoleInput.BOX_EMAIL and BOX_ROLE
        private readonly Label[] _box_messages = new Label[ChangeRoleInput.BOX_COUNT];

        // a message about the whole part, like "there is no account with this email"
        private readonly Label lblMessage = new Label();

        private readonly Button btnChange = FormParts.MakeButton("Change role", UiTheme.ACCENT_RED);

        // true while the role is being changed on a background thread, a second click is ignored
        private bool _is_busy;

        public ChangeRoleForm(AuthService auth_service, Role acting_role, string acting_email, Action<string> show_good_message)
        {
            _auth_service = auth_service;
            _acting_role = acting_role;
            _acting_email = acting_email;
            _show_good_message = show_good_message;

            BuildPage();
        }

        private void BuildPage()
        {
            BackColor = UiTheme.PANEL;
            ForeColor = UiTheme.TEXT;
            Font = UiTheme.BODY_FONT;
            AutoScroll = false;

            FormParts.AddHeading(this, "Change a role", "Move an account between staff and admin.");

            _box_messages[ChangeRoleInput.BOX_EMAIL] = FormParts.AddRow(this, "Email of the account", txtEmail, ChangeRoleInput.BOX_EMAIL, "person@example.com");

            cmbRole.Items.AddRange(StaffAccountText.RoleOptions());
            cmbRole.SelectedIndex = 0;
            _box_messages[ChangeRoleInput.BOX_ROLE] = FormParts.AddListRow(this, "New role", cmbRole, ChangeRoleInput.BOX_ROLE);

            // pressing Enter in the email box is the same as clicking the button
            txtEmail.KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ClickChange();
                }
            };

            int buttons_top = FormParts.TopUnderRows(ChangeRoleInput.BOX_COUNT);

            FormParts.PlaceWide(btnChange, buttons_top);
            btnChange.Click += (sender, e) => ClickChange();
            Controls.Add(btnChange);

            lblMessage.ForeColor = UiTheme.ACCENT_RED;
            lblMessage.Font = UiTheme.SMALL_FONT;
            lblMessage.TextAlign = ContentAlignment.MiddleCenter;
            lblMessage.SetBounds(FormParts.PAGE_PADDING, buttons_top + FormParts.BUTTON_HEIGHT + 6, FormParts.FORM_WIDTH, 34);
            Controls.Add(lblMessage);
        }

        // the boxes are checked first, then AuthService changes the role
        private async void ClickChange()
        {
            if (_is_busy)
            {
                return;
            }

            lblMessage.Text = "";

            Role? chosen_role = StaffAccountText.ParseRole(cmbRole.Text);
            string[] box_errors = ChangeRoleInput.CheckBoxes(txtEmail.Text, chosen_role);

            if (FormParts.ShowBoxMessages(_box_messages, box_errors))
            {
                return;
            }

            ChangeRoleInput? input;
            string error_message;

            if (!ChangeRoleInput.TryCreate(txtEmail.Text, chosen_role, out input, out error_message))
            {
                lblMessage.Text = error_message;
                return;
            }

            // the database call runs on a background thread so the window does not freeze
            string email = input!.Email;
            Role new_role = input.NewRole;

            SetBusy(true);
            CallResult<(bool Ok, string Error)> result = await BackgroundCall.RunAsync(() =>
            {
                string change_error;
                bool ok = _auth_service.ChangeRole(_acting_role, _acting_email, email, new_role, out change_error);
                return (ok, change_error);
            });
            SetBusy(false);

            if (!result.IsOk)
            {
                lblMessage.Text = result.ErrorText;
                return;
            }

            if (!result.Value.Ok)
            {
                lblMessage.Text = result.Value.Error;
                return;
            }

            ClearBoxes();
            _show_good_message(ChangeRoleText.SuccessMessage(email, new_role));
        }

        // after a role is changed the part is ready for the next one, the role goes back to Staff
        private void ClearBoxes()
        {
            txtEmail.Text = "";
            cmbRole.SelectedIndex = 0;
            lblMessage.Text = "";

            for (int box_index = 0; box_index < _box_messages.Length; box_index++)
            {
                _box_messages[box_index].Text = "";
            }
        }

        // while the call runs the button says "Changing..." and cannot be clicked again
        private void SetBusy(bool is_busy)
        {
            _is_busy = is_busy;
            btnChange.Enabled = !is_busy;
            btnChange.Text = is_busy ? "Changing..." : "Change role";
        }
    }
}
