// KSVJ only: connects the portable clsWhatsApp (clsWhatsApp.cs) to the KSVJ WhatsApp history table.
// Do NOT copy this file to other applications: copy clsWhatsApp.cs alone (it works without a logger).
// The static constructor runs the first time clsWhatsApp is used, so no start-up code is needed.
public static partial class clsWhatsApp
{
    static clsWhatsApp()
    {
        Logger = clsWhatsAppHistory.Add;
    }
}
