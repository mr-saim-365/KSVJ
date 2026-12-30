// ════════════════════════════════════════════════════════════════
//  QRCodeGenerator.cs  —  App_Code/QRCodeGenerator.cs
//
//  Was: 451 lines of hand-rolled QR (GF(256), Reed-Solomon, masking,
//       capped at QR version 4).
//  Now: backed by ZXing.Net (already referenced: packages\ZXing.Net),
//       which removes the version cap and the fragile bit-math, while
//       keeping the SAME public API so QRHelper and callers are unchanged:
//          GetQRUri(content, pixelSize=4, quietZone=3) -> data URI
//          GetQRCodeAsBase64(text, pixelSize=4, quietZone=4) -> data URI
//          GenerateQRCode(text, pixelSize=4, quietZone=4) -> Bitmap
//
//  pixelSize = pixels per QR module; quietZone = blank modules around.
// ════════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ZXing;
using ZXing.QrCode.Internal;

public static class QRCodeGenerator
{
    // ── Universal entry point (kept identical to the VB version) ──
    public static string GetQRUri(string content, int pixelSize = 4, int quietZone = 3)
        => GetQRCodeAsBase64((content ?? "").ToUpper().Trim(), pixelSize, quietZone);

    public static string GetQRCodeAsBase64(string text, int pixelSize = 4, int quietZone = 4)
    {
        using (Bitmap bmp = GenerateQRCode(text, pixelSize, quietZone))
        using (var ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }
    }

    public static Bitmap GenerateQRCode(string text, int pixelSize = 4, int quietZone = 4)
    {
        if (string.IsNullOrEmpty(text)) text = " ";
        if (pixelSize < 1) pixelSize = 1;
        if (quietZone < 0) quietZone = 0;

        // Encode to a bare module matrix (no margin — we add the quiet zone).
        var hints = new Dictionary<EncodeHintType, object>
        {
            { EncodeHintType.ERROR_CORRECTION, ErrorCorrectionLevel.M },
            { EncodeHintType.MARGIN, 0 },
            { EncodeHintType.CHARACTER_SET, "UTF-8" }
        };

        var matrix = new MultiFormatWriter()
            .encode(text, BarcodeFormat.QR_CODE, 0, 0, hints);

        int modules = matrix.Width;                       // square
        int side    = (modules + 2 * quietZone) * pixelSize;

        var bmp = new Bitmap(side, side, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            for (int y = 0; y < modules; y++)
                for (int x = 0; x < modules; x++)
                    if (matrix[x, y])
                        g.FillRectangle(Brushes.Black,
                            (quietZone + x) * pixelSize,
                            (quietZone + y) * pixelSize,
                            pixelSize, pixelSize);
        }
        return bmp;
    }
}
