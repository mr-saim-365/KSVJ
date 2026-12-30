using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

public class clsPdfHelper
{
    // ─── PAGE NUMBER EVENT ────────────────────────────────────────────────────────

    public class PageNumberEvent : PdfPageEventHelper
    {
        private BaseFont bf = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, false);

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            PdfContentByte cb = writer.DirectContent;
            float x = (document.Left + document.Right) / 2;
            float y = document.Bottom - 10;
            cb.BeginText();
            cb.SetFontAndSize(bf, 8);
            cb.ShowTextAligned(Element.ALIGN_CENTER, "Page " + writer.PageNumber, x, y, 0);
            cb.EndText();
        }
    }

    // ─── DELEGATE ─────────────────────────────────────────────────────────────────

    public delegate void RowRendererDelegate(PdfPTable table, DataTable dt, List<PdfColumn> columns);

    // ─── SUPPORTING CLASSES ───────────────────────────────────────────────────────

    public class PdfCompany
    {
        public string Name { get; set; }
        public string Address { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string STRNo { get; set; }
        /// <summary>Must be a fully resolved physical path (Server.MapPath already applied).</summary>
        public string LogoPath { get; set; }
    }

    public class PdfPOInfoRow
    {
        public string Label { get; set; }
        public string Value { get; set; }
        /// <summary>True = label spans 1 col, value spans 3.</summary>
        public bool FullWidth { get; set; } = false;
    }

    public class PdfPOInfo
    {
        public List<PdfPOInfoRow> Rows { get; set; } = new List<PdfPOInfoRow>();
    }

    public class PdfColumn
    {
        public string Header { get; set; }
        public string Field { get; set; }
        public int Width { get; set; }
        public BaseColor BackgroundColor { get; set; }
        public int Align { get; set; } = Element.ALIGN_LEFT;
        /// <summary>Auto-increment row number instead of reading a field.</summary>
        public bool IsSerial { get; set; } = false;
        /// <summary>Set False for Rate, GST%, and other non-summable columns.</summary>
        public bool ShowTotal { get; set; } = true;
        /// <summary>Renders 1/True as "✓", 0/False as "".</summary>
        public bool IsBoolYesNo { get; set; } = false;
        public bool IsNumeric { get; set; } = false;
    }

    // ─── MAIN GENERATE METHOD ─────────────────────────────────────────────────────

    public static byte[] Generate(
        PdfCompany company,
        string title,
        DataTable dt,
        List<PdfColumn> columns,
        PdfPOInfo poInfo = null,
        bool showFooter = true,
        string specialInstructions = "",
        string noteText = "",
        RowRendererDelegate rowRenderer = null,
        byte[] barcodeBytes = null,
        byte[] qrBytes = null)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            Document doc = new Document(PageSize.A4, 25, 25, 25, 25);
            PdfWriter writer = PdfWriter.GetInstance(doc, ms);
            writer.PageEvent = new PageNumberEvent();
            doc.Open();

            AddCompanyHeader(doc, company, qrBytes);
            AddTitleBar(doc, title);

            if (poInfo != null)
                AddInfo(doc, poInfo);

            AddDynamicTable(doc, dt, columns, rowRenderer);

            if (showFooter)
            {
                AddSpecialInstructions(doc, specialInstructions);
                AddSignatureTable(doc);

                if (barcodeBytes != null)
                    AddBarcode(doc, barcodeBytes);

                if (!string.IsNullOrEmpty(noteText))
                    AddNote(doc, noteText);
            }

            doc.Close();
            return ms.ToArray();
        }
    }

    // ─── COMPANY HEADER ───────────────────────────────────────────────────────────

    private static void AddCompanyHeader(Document doc, PdfCompany company, byte[] qrBytes = null)
    {
        // 3 columns: Logo | Company Info | QR Code
        PdfPTable table = new PdfPTable(3);
        table.WidthPercentage = 100;
        table.SetWidths(new float[] { 12f, 76f, 12f });

        // ── Logo (left) ──
        PdfPCell logoCell;
        if (!string.IsNullOrEmpty(company.LogoPath))
        {
            try
            {
                iTextSharp.text.Image logo = iTextSharp.text.Image.GetInstance(company.LogoPath);
                logo.ScaleAbsolute(70, 70);
                logoCell = new PdfPCell(logo);
            }
            catch
            {
                logoCell = new PdfPCell(new Phrase(""));
            }
        }
        else
        {
            logoCell = new PdfPCell(new Phrase(""));
        }
        logoCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        logoCell.VerticalAlignment = Element.ALIGN_MIDDLE;
        table.AddCell(logoCell);

        // ── Company info (centre) ──
        Font fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
        Font fontNormal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

        Paragraph info = new Paragraph();
        info.Alignment = Element.ALIGN_CENTER;
        info.Leading = 13.0f;
        info.Add(new Phrase(company.Name + "\n", fontTitle));
        info.Add(new Phrase("Postal Address: " + company.Address + "\n", fontNormal));
        info.Add(new Phrase("Email: " + company.Email + "   Phone: " + company.Phone + "\n", fontNormal));
        info.Add(new Phrase("Sales Tax Reg No: " + company.STRNo, fontNormal));

        PdfPCell infoCell = new PdfPCell();
        infoCell.AddElement(info);
        infoCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        infoCell.HorizontalAlignment = Element.ALIGN_CENTER;
        infoCell.VerticalAlignment = Element.ALIGN_MIDDLE;
        table.AddCell(infoCell);

        // ── QR Code (right) ──
        PdfPCell qrCell;
        if (qrBytes != null && qrBytes.Length > 0)
        {
            try
            {
                iTextSharp.text.Image qrImg = iTextSharp.text.Image.GetInstance(qrBytes);
                qrImg.ScaleAbsolute(70, 70);
                qrCell = new PdfPCell(qrImg);
                qrCell.HorizontalAlignment = Element.ALIGN_RIGHT;
            }
            catch
            {
                qrCell = new PdfPCell(new Phrase(""));
            }
        }
        else
        {
            qrCell = new PdfPCell(new Phrase(""));
        }
        qrCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        qrCell.VerticalAlignment = Element.ALIGN_MIDDLE;
        table.AddCell(qrCell);

        doc.Add(table);
    }

    // ─── TITLE + DOC# + DATE BAR ──────────────────────────────────────────────────

    private static void AddTitleBar(Document doc, string title)
    {
        Font fontBold = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
        Font fontNormal = FontFactory.GetFont(FontFactory.HELVETICA, 10);

        PdfPTable titleTable = new PdfPTable(2);
        titleTable.WidthPercentage = 100;
        titleTable.SetWidths(new float[] { 70f, 30f });
        titleTable.SpacingBefore = 6;
        titleTable.SpacingAfter = 4;

        PdfPCell leftCell = new PdfPCell(new Phrase(title, fontBold));
        leftCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        leftCell.HorizontalAlignment = Element.ALIGN_LEFT;
        titleTable.AddCell(leftCell);

        PdfPTable rightTable = new PdfPTable(1);
        rightTable.WidthPercentage = 100;

        PdfPCell docCell = new PdfPCell(new Phrase("Doc #: __________________", fontNormal));
        docCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        docCell.HorizontalAlignment = Element.ALIGN_RIGHT;
        rightTable.AddCell(docCell);

        PdfPCell dateCell = new PdfPCell(new Phrase("Date & Time: " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss"), fontNormal));
        dateCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        dateCell.HorizontalAlignment = Element.ALIGN_RIGHT;
        rightTable.AddCell(dateCell);

        PdfPCell rightCell = new PdfPCell(rightTable);
        rightCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
        titleTable.AddCell(rightCell);

        doc.Add(titleTable);
    }

    // ─── PO INFO TABLE ────────────────────────────────────────────────────────────

    private static void AddInfo(Document doc, PdfPOInfo poInfo)
    {
        if (poInfo == null || poInfo.Rows == null || poInfo.Rows.Count == 0) return;

        Font fontLabel = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
        Font fontValue = FontFactory.GetFont(FontFactory.HELVETICA, 8);
        BaseColor headerBg = new BaseColor(220, 220, 220);

        PdfPTable table = new PdfPTable(4);
        table.WidthPercentage = 100;
        table.SetWidths(new float[] { 18f, 32f, 22f, 28f });
        table.SpacingBefore = 6;
        table.SpacingAfter = 8;

        int pairsInCurrentRow = 0;

        foreach (PdfPOInfoRow row in poInfo.Rows)
        {
            if (row.FullWidth)
            {
                // Flush any half-built normal row first
                if (pairsInCurrentRow == 1)
                {
                    table.AddCell(new PdfPCell(new Phrase("", fontLabel))
                        { BackgroundColor = headerBg, Padding = 4, Border = iTextSharp.text.Rectangle.BOX });
                    table.AddCell(new PdfPCell(new Phrase("", fontValue))
                        { Padding = 4, Border = iTextSharp.text.Rectangle.BOX });
                    pairsInCurrentRow = 0;
                }

                // Label cell (1 col)
                PdfPCell lc = new PdfPCell(new Phrase(row.Label, fontLabel));
                lc.BackgroundColor = headerBg;
                lc.Padding = 4;
                lc.Border = iTextSharp.text.Rectangle.BOX;
                table.AddCell(lc);

                // Value cell (3 cols)
                PdfPCell vc = new PdfPCell(new Phrase(row.Value, fontValue));
                vc.Colspan = 3;
                vc.Padding = 4;
                vc.Border = iTextSharp.text.Rectangle.BOX;
                table.AddCell(vc);
            }
            else
            {
                // Normal pair
                PdfPCell lc = new PdfPCell(new Phrase(row.Label, fontLabel));
                lc.BackgroundColor = headerBg;
                lc.Padding = 4;
                lc.Border = iTextSharp.text.Rectangle.BOX;
                table.AddCell(lc);

                PdfPCell vc = new PdfPCell(new Phrase(row.Value, fontValue));
                vc.Padding = 4;
                vc.Border = iTextSharp.text.Rectangle.BOX;
                table.AddCell(vc);

                pairsInCurrentRow++;
                if (pairsInCurrentRow == 2) pairsInCurrentRow = 0;
            }
        }

        // Pad incomplete final row
        if (pairsInCurrentRow == 1)
        {
            table.AddCell(new PdfPCell(new Phrase("", fontLabel))
                { BackgroundColor = headerBg, Padding = 4, Border = iTextSharp.text.Rectangle.BOX });
            table.AddCell(new PdfPCell(new Phrase("", fontValue))
                { Padding = 4, Border = iTextSharp.text.Rectangle.BOX });
        }

        doc.Add(table);
    }

    // ─── DATA TABLE ───────────────────────────────────────────────────────────────

    private static void AddDynamicTable(Document doc, DataTable dt, List<PdfColumn> columns, RowRendererDelegate rowRenderer = null)
    {
        if (columns == null || columns.Count == 0) return;

        PdfPTable table = new PdfPTable(columns.Count);
        table.WidthPercentage = 100;
        table.HeaderRows = 1;

        float[] widths = new float[columns.Count];
        for (int i = 0; i < columns.Count; i++)
            widths[i] = columns[i].Width;
        table.SetWidths(widths);

        Font fontHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
        Font fontCell = FontFactory.GetFont(FontFactory.HELVETICA, 8);

        // ── Header row ──
        foreach (PdfColumn col in columns)
        {
            PdfPCell cell = new PdfPCell(new Phrase(col.Header, fontHeader));
            cell.BackgroundColor = rowRenderer != null ? BaseColor.WHITE : BaseColor.LIGHT_GRAY;
            cell.HorizontalAlignment = Element.ALIGN_CENTER;
            cell.Padding = 4;
            table.AddCell(cell);
        }

        if (rowRenderer != null)
        {
            // ── Custom row rendering (e.g. grouped ledger) ──
            rowRenderer(table, dt, columns);
        }
        else
        {
            // ── Default row rendering ──
            Dictionary<string, double> totals = new Dictionary<string, double>();
            foreach (PdfColumn col in columns)
                totals[col.Field] = 0;

            if (dt != null && dt.Rows.Count > 0)
            {
                int srNo = 1;

                foreach (DataRow row in dt.Rows)
                {
                    foreach (PdfColumn col in columns)
                    {
                        PdfPCell cell;

                        if (col.IsSerial)
                        {
                            cell = new PdfPCell(new Phrase(srNo.ToString(), fontCell));
                            cell.HorizontalAlignment = Element.ALIGN_CENTER;
                        }
                        else if (col.IsBoolYesNo)
                        {
                            string raw = row[col.Field].ToString().Trim().ToLower();
                            bool isChecked = (raw == "1" || raw == "true" || raw == "yes");
                            string symbol = isChecked ? "\u2713" : "";
                            cell = new PdfPCell(new Phrase(symbol, fontCell));
                            cell.HorizontalAlignment = Element.ALIGN_CENTER;
                        }
                        else
                        {
                            object rawObj = row[col.Field];
                            string text;

                            if (rawObj == DBNull.Value || rawObj == null)
                            {
                                text = "";
                            }
                            else if (rawObj is DateTime)
                            {
                                text = ((DateTime)rawObj).ToString("dd-MMM-yy");
                            }
                            else if (col.IsNumeric && double.TryParse(rawObj.ToString(), out double num))
                            {
                                text = num.ToString("n2");
                                if (col.ShowTotal)
                                    totals[col.Field] += num;
                            }
                            else
                            {
                                text = rawObj.ToString();
                            }

                            cell = new PdfPCell(new Phrase(text, fontCell));
                            cell.HorizontalAlignment = col.Align;
                        }

                        cell.Padding = 4;
                        table.AddCell(cell);
                    }

                    srNo++;
                }

                // ── Total row ──
                bool isFirst = true;
                foreach (PdfColumn col in columns)
                {
                    if (isFirst)
                    {
                        PdfPCell tc = new PdfPCell(new Phrase("Total", fontHeader));
                        tc.HorizontalAlignment = Element.ALIGN_LEFT;
                        tc.Padding = 4;
                        table.AddCell(tc);
                        isFirst = false;
                    }
                    else if (col.IsSerial)
                    {
                        table.AddCell(new PdfPCell(new Phrase("", fontHeader)) { Padding = 4 });
                    }
                    else if (col.ShowTotal)
                    {
                        double v = totals[col.Field];
                        PdfPCell tc = new PdfPCell(new Phrase(v != 0 ? v.ToString("n2") : "", fontHeader));
                        tc.HorizontalAlignment = Element.ALIGN_RIGHT;
                        tc.Padding = 4;
                        table.AddCell(tc);
                    }
                    else
                    {
                        table.AddCell(new PdfPCell(new Phrase("", fontHeader)) { Padding = 4 });
                    }
                }
            }
            else
            {
                PdfPCell noCell = new PdfPCell(new Phrase("No record found.", fontCell));
                noCell.Colspan = columns.Count;
                noCell.HorizontalAlignment = Element.ALIGN_CENTER;
                noCell.Padding = 6;
                table.AddCell(noCell);
            }
        }

        doc.Add(table);
    }

    // ─── SPECIAL INSTRUCTIONS ─────────────────────────────────────────────────────

    private static void AddSpecialInstructions(Document doc, string customText = "")
    {
        Font fontHeading = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        fontHeading.SetStyle(iTextSharp.text.Font.UNDERLINE);
        Font fontBody = FontFactory.GetFont(FontFactory.HELVETICA, 10);

        Paragraph heading = new Paragraph("SPECIAL INSTRUCTIONS:", fontHeading);
        heading.SpacingBefore = 8;
        heading.SpacingAfter = 4;
        doc.Add(heading);

        Paragraph body = new Paragraph();
        body.Font = fontBody;
        body.SpacingAfter = 20;

        string line1 = string.IsNullOrEmpty(customText)
            ? "All terms will be in accordance with approved sample."
            : customText;

        body.Add(new Chunk(line1, fontBody));
        body.Add(Chunk.NEWLINE);
        body.Add(new Chunk(
            "All goods must be Azo free, lead free, sharp edge free & must pass from metal detector as per WHO standard. " +
            "If we found any from these we reserve the right to return all goods.", fontBody));

        doc.Add(body);
    }

    // ─── SIGNATURE TABLE ──────────────────────────────────────────────────────────

    private static void AddSignatureTable(Document doc)
    {
        Font fontSign = FontFactory.GetFont(FontFactory.HELVETICA, 10);

        PdfPTable table = new PdfPTable(3);
        table.WidthPercentage = 100;
        table.SetWidths(new float[] { 33f, 34f, 33f });
        table.SpacingBefore = 50;
        table.SpacingAfter = 0;

        string[] labels = { "Issued By", "Approved By", "Received By" };
        int[] aligns = { Element.ALIGN_LEFT, Element.ALIGN_CENTER, Element.ALIGN_RIGHT };

        for (int i = 0; i < labels.Length; i++)
        {
            Paragraph p = new Paragraph();
            p.Alignment = aligns[i];
            p.Add(new Chunk("___________________________", fontSign));
            p.Add(Chunk.NEWLINE);
            p.Add(new Chunk(labels[i], fontSign));

            PdfPCell cell = new PdfPCell();
            cell.Border = iTextSharp.text.Rectangle.NO_BORDER;
            cell.HorizontalAlignment = aligns[i];
            cell.AddElement(p);
            table.AddCell(cell);
        }

        doc.Add(table);
    }

    // ─── NOTE ─────────────────────────────────────────────────────────────────────

    private static void AddNote(Document doc, string noteText)
    {
        Font fontNoteLabel = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
        fontNoteLabel.SetStyle(iTextSharp.text.Font.BOLD | iTextSharp.text.Font.UNDERLINE);
        Font fontNoteBody = FontFactory.GetFont(FontFactory.HELVETICA, 9);

        Paragraph para = new Paragraph();
        para.SpacingBefore = 4;
        para.Add(new Chunk("NOTE: ", fontNoteLabel));
        para.Add(new Chunk(noteText, fontNoteBody));
        doc.Add(para);
    }

    // ─── APPEND SUMMARY TABLE ─────────────────────────────────────────────────────

    public static byte[] AppendSummaryTable(byte[] inputPdfBytes, List<string[]> summaryData)
    {
        byte[] finalPdfBytes;

        using (MemoryStream finalStream = new MemoryStream())
        {
            using (PdfReader reader = new PdfReader(inputPdfBytes))
            {
                using (PdfStamper stamper = new PdfStamper(reader, finalStream))
                {
                    int lastPage = reader.NumberOfPages;
                    iTextSharp.text.Rectangle pageSize = reader.GetPageSize(lastPage);
                    float pageWidth = pageSize.Width;

                    LocationListener listener = new LocationListener();
                    PdfReaderContentParser parser = new PdfReaderContentParser(reader);
                    parser.ProcessContent(lastPage, listener);

                    float tableTop = listener.GetMainTableBottomY() - 15.0f;

                    Font boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
                    Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

                    PdfPTable summaryTable = new PdfPTable(3);
                    summaryTable.TotalWidth = 290.0f;
                    summaryTable.LockedWidth = true;
                    summaryTable.SetWidths(new float[] { 130.0f, 50.0f, 110.0f });

                    foreach (string[] item in summaryData)
                    {
                        PdfPCell cellLabel = new PdfPCell(new Phrase(item[0], boldFont));
                        cellLabel.Border = iTextSharp.text.Rectangle.BOX;
                        cellLabel.Padding = 5;
                        cellLabel.HorizontalAlignment = Element.ALIGN_LEFT;
                        summaryTable.AddCell(cellLabel);

                        PdfPCell cellDrCr = new PdfPCell(new Phrase(item[1], normalFont));
                        cellDrCr.Border = iTextSharp.text.Rectangle.BOX;
                        cellDrCr.Padding = 5;
                        cellDrCr.HorizontalAlignment = Element.ALIGN_CENTER;
                        summaryTable.AddCell(cellDrCr);

                        PdfPCell cellValue = new PdfPCell(new Phrase(item[2], normalFont));
                        cellValue.Border = iTextSharp.text.Rectangle.BOX;
                        cellValue.Padding = 5;
                        cellValue.HorizontalAlignment = Element.ALIGN_RIGHT;
                        summaryTable.AddCell(cellValue);
                    }

                    float tableWidth = 290.0f;
                    float tableHeight = summaryTable.TotalHeight;
                    float marginRight = 25.0f;

                    float colX = pageWidth - tableWidth - marginRight;
                    float tableBottom = tableTop - tableHeight;

                    PdfContentByte cb = stamper.GetOverContent(lastPage);
                    ColumnText ct = new ColumnText(cb);
                    ct.SetSimpleColumn(colX, tableBottom, colX + tableWidth, tableTop);
                    ct.AddElement(summaryTable);
                    ct.Go();
                }
            }

            finalPdfBytes = finalStream.ToArray();
        }

        return finalPdfBytes;
    }

    // ─── LOCATION LISTENER ────────────────────────────────────────────────────────

    public class LocationListener : IRenderListener
    {
        public float MinY { get; set; } = float.MaxValue;
        private List<float> allYValues = new List<float>();

        public void RenderText(TextRenderInfo renderInfo)
        {
            float y = renderInfo.GetBaseline().GetStartPoint()[1];
            allYValues.Add(y);
        }

        /// <summary>
        /// Call after ProcessContent to get the bottom of the MAIN table.
        /// Ignores the very lowest value (usually the page footer).
        /// </summary>
        public float GetMainTableBottomY()
        {
            if (allYValues.Count == 0) return 200.0f;
            allYValues.Sort();
            // Skip the bottom-most value (page number footer) and take the next one
            if (allYValues.Count > 1)
                return allYValues[1]; // second lowest = bottom of actual table content
            return allYValues[0];
        }

        public void BeginTextBlock() { }
        public void EndTextBlock() { }
        public void RenderImage(ImageRenderInfo renderInfo) { }
    }

    // ─── BARCODE ──────────────────────────────────────────────────────────────────

    private static void AddBarcode(Document doc, byte[] barcodeBytes)
    {
        if (barcodeBytes == null || barcodeBytes.Length == 0) return;

        try
        {
            Font fontSmall = FontFactory.GetFont(FontFactory.HELVETICA, 9);

            iTextSharp.text.Image barcodeImage = iTextSharp.text.Image.GetInstance(barcodeBytes);
            float maxWidth = 300f;
            float origWidth = barcodeImage.Width;
            float origHeight = barcodeImage.Height;
            float scale = Math.Min(maxWidth / origWidth, 2.0f);
            barcodeImage.ScaleAbsolute(origWidth * scale, origHeight * scale);

            PdfPTable wrapTable = new PdfPTable(1);
            wrapTable.WidthPercentage = 100;
            wrapTable.SpacingBefore = 15;
            wrapTable.SpacingAfter = 4;

            PdfPCell imgCell = new PdfPCell();
            imgCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
            imgCell.PaddingBottom = 4;
            imgCell.HorizontalAlignment = Element.ALIGN_LEFT;
            imgCell.AddElement(barcodeImage);
            imgCell.AddElement(new Phrase("\"This is an automatically generated barcode.\"", fontSmall));
            wrapTable.AddCell(imgCell);

            doc.Add(wrapTable);
        }
        catch
        {
            // Silently skip barcode on error
        }
    }
}
