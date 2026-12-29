// =================================================================
//  input-formatters.js - shared input formatting/validation helpers.
//  Include once per page via <script src="~/js/input-formatters.js">,
//  then just add the same onkeypress/onkeyup attributes to any
//  textbox that needs them - no per-page function definitions needed.
// =================================================================

// Fires BEFORE the character is inserted into the field, so a blocked
// key is never displayed at all - no flash, no vanish. Modern browsers
// don't fire keypress for control keys (Backspace, Delete, arrows,
// Tab) anyway, so those still work untouched.
function OnlyDigits(e) {
    var charCode = e.which || e.keyCode;
    var isDigit = charCode >= 48 && charCode <= 57;
    return isDigit;
}

// Strips everything except digits, then re-inserts dashes at the
// fixed positions for a Pakistani CNIC: XXXXX-XXXXXXX-X (13 digits).
// Still needed on keyup (alongside OnlyDigits) to insert/remove the
// dashes themselves as the digit count crosses each boundary, and to
// clean up anything pasted in via the mouse (which onkeypress can't
// intercept, since no individual keys are pressed during a paste).
function FormatCNIC(input) {
    var digits = input.value.replace(/\D/g, '').substring(0, 13);
    var formatted = digits;

    if (digits.length > 5 && digits.length <= 12) {
        formatted = digits.substring(0, 5) + '-' + digits.substring(5);
    } else if (digits.length > 12) {
        formatted = digits.substring(0, 5) + '-' + digits.substring(5, 12) + '-' + digits.substring(12);
    }

    input.value = formatted;
}

// Same idea for a Pakistani mobile number: XXXX-XXXXXXX (11 digits).
function FormatCellNo(input) {
    var digits = input.value.replace(/\D/g, '').substring(0, 11);
    var formatted = digits;

    if (digits.length > 4) {
        formatted = digits.substring(0, 4) + '-' + digits.substring(4);
    }

    input.value = formatted;
}
