// ════════════════════════════════════════════════════════════════
//  BarcodeGenerator.cs  —  App_Code/BarcodeGenerator.cs
//
//  Was: hand-rolled Code128-B renderer (System.Drawing).
//  Now: backed by ZXing.Net (already referenced), keeping the SAME
//       public API so existing callers are unchanged:
//          GenerateBarcode(deptName, poNumber, barHeight=80,
//                          moduleWidth=2, showText=true) -> Bitmap
//          SaveBarcodeAsImage(...) -> bool
//          GetBarcodeAsBase64(...) -> data URI
//
//  Encodes  deptName & "|" & poNumber  as CODE_128 (auto subset).
// ════════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ZXing;

public static class BarcodeGenerator
{
    public static Bitmap GenerateBarcode(string departmentName, string poNumber,
        int barHeight = 80, int moduleWidth = 2, bool showText = true)
    {
        string content = SanitiseForCode128B((departmentName ?? "") + "|" + (poNumber ?? ""));
        if (content.Length == 0) content = " ";
        if (moduleWidth < 1) moduleWidth = 1;
        if (barHeight < 1) barHeight = 1;

        // Bare 1-D module matrix (10-module quiet zone, ZXing default).
        var hints = new Dictionary<EncodeHintType, object>
        {
            { EncodeHintType.MARGIN, 10 }
        };

        var matrix = new MultiFormatWriter()
            .encode(content, BarcodeFormat.CODE_128, 0, 0, hints);

        int cols   = matrix.Width;
        int width  = cols * moduleWidth;
        int textH  = showText ? 20 : 0;

        var bmp = new Bitmap(width, barHeight + textH, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            for (int x = 0; x < cols; x++)
                if (matrix[x, 0])
                    g.FillRectangle(Brushes.Black, x * moduleWidth, 0, moduleWidth, barHeight);

            if (showText)
            {
                using (var font = new Font("Arial", 8))
                using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(content, font, Brushes.Black,
                        new RectangleF(0, barHeight, width, textH), fmt);
            }
        }
        return bmp;
    }

    public static bool SaveBarcodeAsImage(string departmentName, string poNumber,
        string savePath, int barHeight = 80, int moduleWidth = 2, bool showText = true)
    {
        try
        {
            using (Bitmap bmp = GenerateBarcode(departmentName, poNumber, barHeight, moduleWidth, showText))
                bmp.Save(savePath, ImageFormat.Png);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("SaveBarcodeAsImage Error: " + ex.Message);
            return false;
        }
    }

    public static string GetBarcodeAsBase64(string departmentName, string poNumber,
        int barHeight = 80, int moduleWidth = 2, bool showText = true)
    {
        using (Bitmap bmp = GenerateBarcode(departmentName, poNumber, barHeight, moduleWidth, showText))
        using (var ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }
    }

    // Keep only printable ASCII 32-126 (Code128-B range)
    private static string SanitiseForCode128B(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new System.Text.StringBuilder(input.Length);
        foreach (char c in input)
            if (c >= 32 && c <= 126) sb.Append(c);
        return sb.ToString();
    }
}
