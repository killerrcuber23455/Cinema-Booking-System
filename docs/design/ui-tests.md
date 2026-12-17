# Pseudocode: automated UI tests (card 491)

Owner: Irwin. Week 7 (testing), extension. Card 491.

These tests open a real form in the test, type in its boxes, click its button with PerformClick and read the message the form shows. Moreover, they use the fakes (FakeDatabase and FakeUserRepository), so no SQL Server is needed. No package is added, only MSTest and Windows Forms from .NET.

The controls in the forms are private, so the test does not reach into them. Instead, it looks through the form's Controls, the same way Windows Forms keeps them: the boxes in the order they were added, the button by its text, and the messages by reading every label. Hence the program code does not change.

## Pseudocode

```text
RUN_FORM_TEST(make_form, fill_boxes, button_text, is_done)
    // Windows Forms needs an STA thread, [STATestMethod] gives the test one
    form = make_form()                         // with the fakes inside
    boxes = ALL TEXT BOXES IN form, IN ORDER
    fill_boxes(boxes)
    button = THE BUTTON IN form WHOSE TEXT IS button_text
    button.PerformClick()
    WAIT_UNTIL(is_done)
    RETURN EVERY LABEL TEXT IN form, JOINED
END

WAIT_UNTIL(is_done)
    // the forms do the login, the sign up and the search on a background thread,
    // and the answer comes back as a message to the form's thread, so the test must let those messages run
    give_up_time = NOW + 5 SECONDS
    WHILE NOT is_done() AND NOW < give_up_time
        LET WINDOWS FORMS HANDLE THE WAITING MESSAGES   // Application.DoEvents
        WAIT 10 MS
    END WHILE
END

ALL TEXT BOXES IN control
    FOR EACH child IN control.Controls, IN ORDER
        IF child IS A TEXT BOX
            ADD child
        END IF
        ADD ALL TEXT BOXES IN child            // the boxes sit inside a rounded frame
    END FOR
END
```

## The nine tests

For each form there is one test with valid input, one with empty boxes and one with wrong input:

| Form | Valid | Empty | Wrong |
|---|---|---|---|
| LoginForm | right email and password, the form says who signed in | both boxes empty, a message under each box | wrong password, "email or password is wrong" |
| SignUpForm | all five boxes right, the form says the account was made | all boxes empty, a message under the name box | an email that is already used, "this email is already used" |
| FindBookingForm | right reference and email, the booking is shown | both boxes empty, "booking reference cannot be empty" | right reference and wrong email, "No booking found" |

## Complexity

Finding the boxes and the button looks at every control once, so it is O(c) for c controls, and a form has fewer than 30. Waiting is at most 5 seconds, but with the fakes the answer comes back in a few milliseconds.
