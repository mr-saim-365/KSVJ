using System;
using System.Collections.Generic;
using System.Data;

// Members List Detail -> "Backup (all data)". The page calls this class, the class calls the stored procedure:
//   sp_Member_Backup   members + wives + children + education + professional + living history + documents + donation history (8 result sets)
// The workbook is written by clsExcelExport.BuildWorkbook / StreamWorkbook.
public class clsMemberBackup : cls_Database
{
    public string CompanyId { get; set; }
    public string Status { get; set; }            // "" all, "0" active, "1" inactive
    public string DughterOfJamat { get; set; }    // "" all, 0 Member, 1 DOJ, 2 Overseas

    private static readonly string[] SheetNames = { "Members", "Wives", "Children", "Education", "Professional", "Living History", "Documents", "Donation History" };

    // one entry per sheet (an empty table keeps its sheet so the structure is always the same)
    public bool Load(out List<KeyValuePair<string, DataTable>> sheets)
    {
        sheets = new List<KeyValuePair<string, DataTable>>();

        try
        {
            var ds = new DataSet();

            if (!GetDataSet(ref ds, "exec sp_Member_Backup"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@Status=" + modGeneral.gFixQuotes(Status ?? "")
                + ",@DughterOfJamat=" + modGeneral.gFixQuotes(DughterOfJamat ?? "")) || ds.Tables.Count < SheetNames.Length)
            {
                if (string.IsNullOrEmpty(ErrMessage))
                    ErrMessage = "The backup procedure is not installed (SQL/member_backup.sql).";
                return false;
            }

            for (int i = 0; i < SheetNames.Length; i++)
                sheets.Add(new KeyValuePair<string, DataTable>(SheetNames[i], ds.Tables[i]));

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    // A photo as a small square JPEG (about 100 x 100 pixels, centre crop) for the Excel file; null when there is no such file.
    // picPath is the value stored in PicPath ("Documents/MemberImages/1/1_7.jpeg" = under Admin, or "~/Admin/..."). Only files inside the website are read.
    public static byte[] Thumb(string picPath)
    {
        try
        {
            string url = modGeneral.ResolveAdminPicPath(picPath);

            if (string.IsNullOrEmpty(url))
                return null;

            var server = System.Web.HttpContext.Current.Server;
            string root = System.IO.Path.GetFullPath(server.MapPath("~/")).TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
            string full = System.IO.Path.GetFullPath(server.MapPath(url));

            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(full))
                return null;

            using (var src = System.Drawing.Image.FromFile(full))
            using (var bmp = new System.Drawing.Bitmap(100, 100))
            {
                int side = Math.Min(src.Width, src.Height);
                var from = new System.Drawing.Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);

                using (var g = System.Drawing.Graphics.FromImage(bmp))
                {
                    g.Clear(System.Drawing.Color.White);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(src, new System.Drawing.Rectangle(0, 0, 100, 100), from, System.Drawing.GraphicsUnit.Pixel);
                }

                using (var ms = new System.IO.MemoryStream())
                {
                    var codec = System.Linq.Enumerable.First(System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
                    var ep = new System.Drawing.Imaging.EncoderParameters(1);
                    ep.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 80L);
                    bmp.Save(ms, codec, ep);
                    return ms.ToArray();
                }
            }
        }
        catch
        {
            return null;
        }
    }
}
