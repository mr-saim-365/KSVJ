// ════════════════════════════════════════════════════════════════
//  QRHelper.cs  —  App_Code/QRHelper.cs
//
//  C# conversion of QRHelper.vb. Centralised QR generation for all
//  modules. Calls QRCodeGenerator.GetQRUri (now ZXing-backed).
//      string uri = QRHelper.ForInvoice("INV-2025-00891", "ACME", "125000");
// ════════════════════════════════════════════════════════════════
using System.Web;

public static class QRHelper
{
    // PO-2025-00142|ACCOUNTS|date
    public static string ForPO(string poNumber, string dept, string poDate)
        => QRCodeGenerator.GetQRUri(poNumber + "|" + dept + "|" + poDate);

    // INV-2025-00891|CUSTOMER NAME|125000
    public static string ForInvoice(string invoiceNo, string customerName, string amount)
        => QRCodeGenerator.GetQRUri(invoiceNo + "|" + customerName + "|" + amount);

    // STRN|NTN|PERIOD|AMOUNT
    public static string ForGST(string strnNo, string ntnNo, string period, string taxAmount)
        => QRCodeGenerator.GetQRUri(strnNo + "|" + ntnNo + "|" + period + "|" + taxAmount);

    // DC-2025-00023|SUPPLIER|DATE
    public static string ForChallan(string challanNo, string supplierName, string challanDate)
        => QRCodeGenerator.GetQRUri(challanNo + "|" + supplierName + "|" + challanDate);

    // GRN|PO|DEPT
    public static string ForGRN(string grnNo, string poNumber, string dept)
        => QRCodeGenerator.GetQRUri(grnNo + "|" + poNumber + "|" + dept);

    // EMP-00123|AHMED ALI|ACCOUNTS
    public static string ForEmployee(string empCode, string empName, string deptName)
        => QRCodeGenerator.GetQRUri(empCode + "|" + empName + "|" + deptName);

    // Asset tag
    public static string ForAsset(string assetCode, string assetName, string location)
        => QRCodeGenerator.GetQRUri(assetCode + "|" + assetName + "|" + location);

    // URL (uppercased so QR uses the more compact alphanumeric mode)
    public static string ForURL(string url)
        => QRCodeGenerator.GetQRUri((url ?? "").ToUpper());

    // Generic / custom
    public static string Custom(string content, int pixelSize = 4)
        => QRCodeGenerator.GetQRUri(content, pixelSize: pixelSize);

    // MEMBER|MembershipNo|Name
    //public static string ForMember(string membershipNo, string memberName)
    //    => QRCodeGenerator.GetQRUri(membershipNo + "|" + memberName);

    // Member QR opens the PUBLIC login page: {QRBaseUrl}/Login?cnic=...
    // Set <add key="QRBaseUrl" value="https://ksvj.org" /> in Web.config.
    public static string MemberContentUrl(string cnic)
    {
        string baseUrl = System.Configuration.ConfigurationManager.AppSettings["QRBaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = "https://ksvj.org";

        return baseUrl.TrimEnd('/') + "/Login?cnic=" + HttpUtility.UrlEncode(cnic);
    }

    public static string ForMember(string cnic)
        => QRCodeGenerator.GetQRUri(MemberContentUrl(cnic));
}
