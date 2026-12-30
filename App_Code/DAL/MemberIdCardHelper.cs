using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using SelectPdf;

// Member ID card (CR80, 85.6 x 54 mm): front + back as one HTML block.
// The same markup is shown on the page, printed, and converted to PDF.
// Images are embedded (base64) so the PDF needs no file / URL access.
public class MemberIdCardData
{
    public string MemberId, MembershipNo, Name, FatherName, Cnic, Cell, Emergency, BloodGroup, Since, Cast;
    public string PhotoUri, LogoUri, QrUri;
}

public static class MemberIdCardHelper
{
    public static MemberIdCardData Load(HttpServerUtility server, string memberId, string companyId, out string error)
    {
        error = null;

        var m = new clsmembers { MemberID = memberId, CompanyID = companyId };

        if (!m.LoadMemberMst() || string.IsNullOrWhiteSpace(m.MemberName))
        {
            error = string.IsNullOrEmpty(m.ErrMessage) ? "Member not found." : m.ErrMessage;
            return null;
        }

        string since = "";
        DateTime dt;
        if (!string.IsNullOrWhiteSpace(m.MemberShipDt) &&
            DateTime.TryParse(m.MemberShipDt, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
        {
            since = dt.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        }

        string photoPath = string.IsNullOrWhiteSpace(m.PicPath)
            ? "~/Images/avatar.jpg"
            : modGeneral.ResolveAdminPicPath(m.PicPath);

        string photo = ToDataUri(server, photoPath) ?? ToDataUri(server, "~/Images/avatar.jpg");

        return new MemberIdCardData
        {
            MemberId = memberId,
            MembershipNo = m.MemberShipNo,
            Name = m.MemberName,
            FatherName = m.MemberFatherName,
            Cnic = m.CNICNo,
            Cell = m.CellNo,
            Emergency = m.LoadEmergencyContact(),
            BloodGroup = MemberPdfHelper.ResolveBloodGroup(m.BloodGroupID),
            Since = since,
            Cast = MemberPdfHelper.ResolveFamilyName(m.FamilyID, companyId),
            PhotoUri = photo,
            LogoUri = ToDataUri(server, "~/Images/Jamaat-Logo.jpeg"),
            QrUri = string.IsNullOrWhiteSpace(m.CNICNo)
                ? null
                : QRCodeGenerator.GetQRUri(QRHelper.MemberContentUrl(m.CNICNo), pixelSize: 8, quietZone: 1)
        };
    }

    private static string ToDataUri(HttpServerUtility server, string virtualPath)
    {
        try
        {
            string physical = server.MapPath(virtualPath);

            if (!File.Exists(physical))
                return null;

            string ext = Path.GetExtension(physical).ToLowerInvariant();
            string mime =
                ext == ".png" ? "image/png" :
                ext == ".gif" ? "image/gif" :
                ext == ".webp" ? "image/webp" : "image/jpeg";

            return "data:" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(physical));
        }
        catch
        {
            return null;
        }
    }

    private static string E(string s)
    {
        return HttpUtility.HtmlEncode(s ?? "");
    }

    private static string Row(string label, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            value = "-";

        return "<div class=\"idc-row\"><span>" + label + "</span><b>" + E(value) + "</b></div>";
    }

    // Front + back cards
    public static string CardsHtml(MemberIdCardData d)
    {
        var sb = new StringBuilder();

        sb.Append("<div class=\"idc-sheet\">");

        // ---------------- FRONT ----------------
        sb.Append("<div class=\"idc-card\">");
        sb.Append("<div class=\"idc-head\">");
        if (d.LogoUri != null)
            sb.Append("<img class=\"idc-logo\" src=\"").Append(d.LogoUri).Append("\" alt=\"\" />");
        sb.Append("<div class=\"idc-org\"><div class=\"idc-org-name\">Kathiawar Sunni Vohra Jamat (KSVJ)</div></div>");
        sb.Append("<span class=\"idc-pill\">MEMBER</span>");
        sb.Append("</div>");

        sb.Append("<div class=\"idc-body\">");
        sb.Append("<img class=\"idc-photo\" src=\"").Append(d.PhotoUri).Append("\" alt=\"\" />");
        sb.Append("<div class=\"idc-info\">");
        sb.Append("<div class=\"idc-name\">").Append(E(d.Name)).Append("</div>");
        sb.Append(Row("S/D/W of", d.FatherName));
        sb.Append(Row("Cast", d.Cast));
        sb.Append(Row("CNIC", d.Cnic));
        sb.Append(Row("Cell", d.Cell));
        sb.Append(Row("Emergency", d.Emergency));
        sb.Append(Row("Blood Grp", d.BloodGroup));
        sb.Append(Row("Member Since", d.Since));
        sb.Append("</div></div>");

        sb.Append("<div class=\"idc-foot\">");
        sb.Append("<div class=\"idc-no\"><small>MEMBERSHIP NO</small>").Append(E(d.MembershipNo)).Append("</div>");
        if (d.QrUri != null)
            sb.Append("<img class=\"idc-qr\" src=\"").Append(d.QrUri).Append("\" alt=\"\" />");
        sb.Append("</div>");
        sb.Append("</div>");

        // ---------------- BACK ----------------
        sb.Append("<div class=\"idc-card\">");
        sb.Append("<div class=\"idc-head idc-head-back\">KSVJ &mdash; <span class=\"idc-ur\">ہدایات</span> / Instructions</div>");
        sb.Append("<div class=\"idc-back-body\">");
        sb.Append("<p><b>Note :-</b> This card is the property of Kathiawar Sunni Vohra Jamat. ");
        sb.Append("It is for member identification only, is not transferable and cannot be used for any other purpose. ");
        sb.Append("If found, please return it to the Jamat office.</p>");
        sb.Append("<p class=\"idc-ur idc-ur-note\"><b>نوٹ :-</b> یہ کارڈ کاٹھیاواڑ سُنّی وہرہ جماعت کی ملکیت ہے۔ ");
        sb.Append("یہ صرف رکن کی شناخت کے لئے ہے، کسی دوسرے کو منتقل نہیں ہوسکتا اور کسی دوسرے مقصد کے لیے ہرگز کارآمد نہیں۔ ");
        sb.Append("گمشدہ کارڈ ملنے کی صورت میں براہ کرم جماعت کے دفتر پلاٹ نمبر ۵۵۳، بلاک سی، حاجی سلیمان حاجی عمر اسٹریٹ، آدم جی نگر، کے۔ سی۔ ایچ۔ ایس، کراچی میں جمع کروائیں۔</p>");
        sb.Append("<div class=\"idc-addr\"><small>Office Address:</small>")
          .Append("553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350</div>");
        // Signature lines switched off for now (may be used later):
        // sb.Append("<div class=\"idc-sign\"><div><i></i>Member Signature</div><div><i></i>Authorized Signature</div></div>");
        sb.Append("<div class=\"idc-contact\"><span>Office:</span> 021-34931434</div>");
        sb.Append("</div>");
        sb.Append("</div>");

        sb.Append("</div>");

        return sb.ToString();
    }

    public static string Css()
    {
        return @"
.idc-sheet{display:flex;align-items:flex-start;flex-wrap:wrap}
.idc-sheet .idc-card{margin:0 8mm 4mm 0}
.idc-card{width:85.6mm;height:54mm;box-sizing:border-box;border:.3mm solid #0d1f3c;border-radius:3mm;overflow:hidden;background:#fff;
color:#0d1f3c;position:relative;display:flex;flex-direction:column;
  -webkit-print-color-adjust:exact;print-color-adjust:exact}
.idc-head{height:10mm;flex:0 0 10mm;background:#0d1f3c;color:#fff;display:flex;align-items:center;gap:5px;padding:0 3mm;
  -webkit-print-color-adjust:exact;print-color-adjust:exact}
.idc-logo{margin-right:2.2mm;flex:0 0 7.5mm;width:7.5mm;height:7.5mm;border-radius:50%;border:.3mm solid #c9a84c;object-fit:cover;background:#fff}
.idc-org{flex:1;line-height:1.1}
.idc-org-name{font-size:7.2pt;font-weight:800;letter-spacing:.15mm;white-space:nowrap}
.idc-pill{background:#c9a84c;color:#0d1f3c;font-size:5.4pt;font-weight:800;padding:.7mm 2.2mm;border-radius:3mm;letter-spacing:.3mm}
.idc-body{flex:1;display:flex;align-items:center;padding:0 3mm;min-height:0}
.idc-photo{width:19mm;height:24mm;object-fit:cover;border-radius:1.5mm;border:.4mm solid #c9a84c;flex:0 0 19mm;margin-right:3mm}
.idc-info{flex:1;min-width:0}
.idc-name{font-size:9.5pt;font-weight:800;line-height:1.12;margin-bottom:.8mm;overflow:hidden;max-height:8.4mm;color:#0d1f3c}
.idc-row{display:flex;font-size:6.1pt;line-height:1.3;border-bottom:.15mm dotted #d5dce5}
.idc-row span{flex:0 0 16.5mm;font-weight:700;color:#52667d}
.idc-row b{font-weight:700;overflow:hidden;white-space:nowrap;text-overflow:ellipsis;color:#0d1f3c}
.idc-foot{flex:0 0 13mm;height:13mm;background:#eef1f5;display:flex;align-items:center;justify-content:space-between;padding:0 3mm;
  -webkit-print-color-adjust:exact;print-color-adjust:exact}
.idc-no{font-family:'Courier New',monospace;font-size:11pt;font-weight:800;letter-spacing:.25mm}
.idc-no small{display:block;font-family:'Inter',Arial,sans-serif;font-size:4.6pt;font-weight:700;color:#52667d;letter-spacing:.3mm}
.idc-qr{width:12mm;height:12mm;background:#fff}
.idc-head-back{justify-content:center;font-size:8pt;font-weight:700}
.idc-ur{font-family:'Noto Nastaliq Urdu','Jameel Noori Nastaleeq','Tahoma','Segoe UI',Arial,sans-serif;margin-bottom:5px!important}
.idc-back-body{flex:1;padding:2mm 3.2mm 0;display:flex;flex-direction:column;min-height:0}
.idc-back-body p{margin:0 0 .8mm;font-size:6.0pt;line-height:1.35}
.idc-addr{font-size:6.5pt;line-height:1.25;text-align:center;font-weight:700;margin:auto 1mm 0;padding-top:1mm;border-top:.2mm solid #c9d2dc;color:#0d1f3c}
.idc-addr small{display:inline;font-size:6pt;font-weight:700;color:#52667d;letter-spacing:0.5px;margin-right:1mm}
.idc-ur-note{direction:rtl;text-align:right;font-size:6.6pt!important;line-height:1.75!important}
.idc-sign{display:flex;justify-content:space-between;margin-top:auto;padding-bottom:1mm}
.idc-sign div{flex:1;text-align:center;font-size:5pt;font-weight:700;margin:0 3mm}
.idc-sign i{display:block;border-top:.25mm solid #0d1f3c;margin-bottom:.6mm}
.idc-contact{text-align:center;font-size:6.5pt;font-weight:700;color:#0d1f3c;margin:1mm 0 auto;letter-spacing:0.5px}
.idc-contact span{font-size:6pt;font-weight:700;color:#52667d;letter-spacing:0.5px;margin-right:1mm}
";
    }

    // Complete HTML document (for the PDF)
    public static string FullHtml(MemberIdCardData d)
    {
        return "<!DOCTYPE html><html><head><meta charset=\"utf-8\" />" +
               "<link href=\"https://fonts.googleapis.com/css2?family=Inter:wght@400;600;700;800&family=Noto+Nastaliq+Urdu&display=swap\" rel=\"stylesheet\" />" +
               "<style>body{margin:0;padding:0;background:#fff}" + Css() + "</style></head><body>" +
               CardsHtml(d) + "</body></html>";
    }

    // A4 portrait PDF: front and back at real size (side by side), ready to print in colour and laminate
    public static byte[] Pdf(MemberIdCardData d)
    {
        var converter = new HtmlToPdf();

        converter.Options.PdfPageSize = PdfPageSize.A4;
        converter.Options.PdfPageOrientation = PdfPageOrientation.Portrait;
        converter.Options.MarginTop = 28;
        converter.Options.MarginLeft = 28;
        converter.Options.MarginRight = 28;
        converter.Options.MarginBottom = 28;

        // Keep real size: render the page at the printable width, do not shrink to fit
        converter.Options.WebPageWidth = 720;
        converter.Options.AutoFitWidth = HtmlToPdfPageFitMode.NoAdjustment;

        PdfDocument doc = converter.ConvertHtmlString(FullHtml(d));

        try
        {
            return doc.Save();
        }
        finally
        {
            doc.Close();
        }
    }
}
