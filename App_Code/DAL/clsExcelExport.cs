using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// =============================================================================
// clsExcelExport  (C# port of AHDenim's clsExcelExport.vb) - the ONE place that writes Excel files in KSVJ
// -----------------------------------------------------------------------------
// Produces REAL .xlsx (Open XML) files so Excel opens them with NO
// "the file format and extension don't match" warning - unlike the old
// Response.ContentType="application/vnd.ms-excel" + GridView.RenderControl trick
// (which just writes an HTML table with a .xls name).
//
// No third-party libraries: an .xlsx is a ZIP of XML parts, built here with the
// framework's System.IO.Compression (referenced in web.config).
//
// USAGE (drop-in replacement for the old Excel export):
//
//     // from a GridView (bind it first):
//     var titles = new List<string> { companyName, "Account Ledger", "Period: " + df + " to " + dt };
//     clsExcelExport.StreamGridView(Context, gvLedger, "PartyLedger", titles);
//
//     // or straight from a DataTable:
//     clsExcelExport.StreamDataTable(Context, dsReport.Tables[0], "PartyLedger", titles);
//
// Both set the correct headers, write the bytes, and end the response.
//
// KSVJ additions:
//     // a finished report (title lines, group headers, sub-totals, grand total, number / date formats, frozen header):
//     clsExcelExport.StreamReport(Context, rpt, "AccountSummary");     // rpt = RkReport built by KsvjReportBuilders
//     byte[] bytes = clsExcelExport.BuildFromReport(rpt);
// =============================================================================
public static class clsExcelExport
{
    // ---------- public entry points ----------

    public static void StreamGridView(HttpContext ctx, GridView gv, string fileName, List<string> titleLines = null, bool autoWidth = false)
    {
        WriteResponse(ctx, BuildFromGridView(gv, titleLines, autoWidth, HiddenColumns(ctx)), fileName);
    }

    public static void StreamDataTable(HttpContext ctx, DataTable dt, string fileName, List<string> titleLines = null, string groupByColumn = null, bool autoWidth = false, string[] numberRow = null)
    {
        // with group headers or a number row the column positions are fixed by the caller, so nothing is dropped
        bool plain = string.IsNullOrEmpty(groupByColumn) && numberRow == null;
        WriteResponse(ctx, BuildFromDataTable(dt, titleLines, groupByColumn, autoWidth, numberRow, plain ? HiddenColumns(ctx) : null), fileName);
    }

    // Return the bytes without streaming (e.g. to attach to an email or a zip).
    public static byte[] BuildFromGridView(GridView gv, List<string> titleLines = null, bool autoWidth = false, HashSet<string> hidden = null)
    {
        List<string[]> rows = new List<string[]>();
        int headerCount = 0;
        if (gv.HeaderRow != null)
        {
            List<string> hdr = new List<string>();
            foreach (TableCell c in gv.HeaderRow.Cells)
            {
                if (c.Visible) hdr.Add(CellValue(c));
            }
            rows.Add(hdr.ToArray());
            headerCount = 1;
        }
        foreach (GridViewRow r in gv.Rows)
        {
            if (!r.Visible) continue;   // e.g. a row hidden by RowDataBound (nothing to show that day)
            List<string> line = new List<string>();
            foreach (TableCell c in r.Cells)
            {
                if (c.Visible) line.Add(CellValue(c));
            }
            rows.Add(line.ToArray());
        }
        if (hidden != null && headerCount > 0) rows = DropColumns(rows, hidden);
        return BuildXlsx(rows, titleLines, headerCount > 0 ? new HashSet<int> { 0 } : new HashSet<int>(), autoWidth);
    }

    // Cell value = its text, or (for template cells) the text of any child
    // Label/Literal/LinkButton controls.
    private static string CellValue(TableCell cell)
    {
        string t = cell.Text;
        if (string.IsNullOrEmpty(t) && cell.HasControls())
        {
            StringBuilder sb = new StringBuilder();
            CollectText(cell.Controls, sb);
            t = sb.ToString();
        }
        return CleanText(t);
    }

    private static void CollectText(ControlCollection controls, StringBuilder sb)
    {
        foreach (Control c in controls)
        {
            if (c is ITextControl) sb.Append(((ITextControl)c).Text).Append(" ");
            if (c.HasControls()) CollectText(c.Controls, sb);
        }
    }

    // groupByColumn (optional): inserts a bold group-header row (just the group
    // value in column A) whenever that column's value changes - the rows must
    // already be sorted by it. Existing callers that don't pass it are unaffected.
    // groupByColumn may be several comma-separated columns ("Branch,Sub Department,Department"):
    // nested headers, each level indented one step further. autoWidth (optional) sizes each
    // column to its content so text isn't cut off when the file is opened.
    public static byte[] BuildFromDataTable(DataTable dt, List<string> titleLines = null, string groupByColumn = null, bool autoWidth = false, string[] numberRow = null, HashSet<string> hidden = null)
    {
        List<string[]> rows = new List<string[]>();
        HashSet<int> boldRows = new HashSet<int>();

        List<string> hdr = new List<string>();
        foreach (DataColumn col in dt.Columns)
        {
            hdr.Add(col.ColumnName);
        }
        rows.Add(hdr.ToArray());
        boldRows.Add(0);

        List<string> groupCols = new List<string>();
        if (!string.IsNullOrEmpty(groupByColumn))
            foreach (string gc in groupByColumn.Split(','))
                if (dt.Columns.Contains(gc.Trim())) groupCols.Add(gc.Trim());
        string[] lastGroups = new string[groupCols.Count];
        bool changed = false;

        foreach (DataRow dr in dt.Rows)
        {
            changed = false;
            for (int gi = 0; gi < groupCols.Count; gi++)
            {
                string g = dr[groupCols[gi]] == DBNull.Value ? "" : Convert.ToString(dr[groupCols[gi]]);
                // once a higher level changes, every level below it starts a new header too
                if (changed || lastGroups[gi] == null || g != lastGroups[gi])
                {
                    changed = true;
                    lastGroups[gi] = g;
                    string[] groupRow = new string[dt.Columns.Count];
                    groupRow[0] = new string(' ', gi * 4) + g;
                    for (int i = 1; i < groupRow.Length; i++) groupRow[i] = "";
                    rows.Add(groupRow);
                    boldRows.Add(rows.Count - 1);
                }
            }

            List<string> line = new List<string>();
            foreach (DataColumn col in dt.Columns)
            {
                line.Add(dr[col] == DBNull.Value ? "" : Convert.ToString(dr[col]));
            }
            rows.Add(line.ToArray());
        }
        if (hidden != null) rows = DropColumns(rows, hidden);
        return BuildXlsx(rows, titleLines, boldRows, autoWidth, numberRow);
    }

    // ---------- columns hidden on screen ----------
    // js/ColumnPicker.js: drag a column header out of a report table to hide it; the names of the hidden columns are kept in a cookie
    // ("ch_" + the page path in lower case, every other character replaced by "_"). Nothing is hidden when there is no cookie.

    private static string NormName(string s)
    {
        return Regex.Replace(s ?? "", @"\s+", " ").Trim().ToLowerInvariant();
    }

    private static HashSet<string> HiddenColumns(HttpContext ctx)
    {
        var names = new HashSet<string>();
        try
        {
            string key = "ch_" + Regex.Replace(ctx.Request.Url.AbsolutePath.ToLowerInvariant(), "[^a-z0-9]", "_");
            HttpCookie ck = ctx.Request.Cookies[key];
            if (ck == null || string.IsNullOrEmpty(ck.Value)) return names;
            string[] list = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string[]>(HttpUtility.UrlDecode(ck.Value));
            if (list != null) foreach (string n in list) names.Add(NormName(n));
        }
        catch { }
        return names;
    }

    // drops the columns whose header (first row) is in the hidden set; always keeps at least one column
    private static List<string[]> DropColumns(List<string[]> rows, HashSet<string> hidden)
    {
        if (hidden == null || hidden.Count == 0 || rows.Count == 0) return rows;
        string[] head = rows[0];
        var keep = new List<int>();
        for (int i = 0; i < head.Length; i++)
            if (!hidden.Contains(NormName(head[i]))) keep.Add(i);
        if (keep.Count == 0 || keep.Count == head.Length) return rows;
        var res = new List<string[]>();
        foreach (string[] r in rows)
        {
            var nr = new List<string>();
            foreach (int i in keep) nr.Add(i < r.Length ? r[i] : "");
            res.Add(nr.ToArray());
        }
        return res;
    }

    // the same for a finished report (RkReport): a copy without the hidden columns
    private static RkReport DropReportColumns(RkReport rep, HashSet<string> hidden)
    {
        if (hidden == null || hidden.Count == 0 || rep.Columns == null) return rep;
        var keep = new List<int>();
        for (int i = 0; i < rep.Columns.Length; i++)
            if (!hidden.Contains(NormName(rep.Columns[i].Header))) keep.Add(i);
        if (keep.Count == 0 || keep.Count == rep.Columns.Length) return rep;
        // the band titles no longer fit once columns are dropped: one header row then
        var res = new RkReport { Title = rep.Title, Landscape = rep.Landscape, SheetName = rep.SheetName, BlankZeros = rep.BlankZeros };
        res.Lines.AddRange(rep.Lines);
        res.Columns = keep.Select(i => rep.Columns[i]).ToArray();
        foreach (RkRow r in rep.Rows)
        {
            var nr = new RkRow { Kind = r.Kind, Label = r.Label };
            if (r.Cells != null) nr.Cells = keep.Select(i => i < r.Cells.Length ? r.Cells[i] : null).ToArray();
            res.Rows.Add(nr);
        }
        return res;
    }

    // ---------- core ----------

    private static void WriteResponse(HttpContext ctx, byte[] bytes, string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) fileName = "Export";
        if (!fileName.ToLower().EndsWith(".xlsx")) fileName += ".xlsx";
        ctx.Response.Clear();
        ctx.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        ctx.Response.AddHeader("content-disposition", "attachment;filename=\"" + fileName + "\"");
        ctx.Response.AddHeader("Content-Length", bytes.Length.ToString());

        // the browser may close the connection while the file is sent (download cancelled, page left, a second click):
        // nobody is waiting for the answer then, so this is not an error
        try
        {
            if (ctx.Response.IsClientConnected)
            {
                ctx.Response.BinaryWrite(bytes);
                ctx.Response.Flush();
            }
        }
        catch (HttpException) { }

        ctx.Response.End();      // stops the page here, so no page HTML is appended to the file
    }

    // the XML of one worksheet
    private static string SheetXml(List<string[]> rows, List<string> titleLines, HashSet<int> boldRowIndices, bool autoWidth = false, string[] numberRow = null, bool styled = false, HashSet<int> tallRows = null, bool hasDrawing = false)
    {
        StringBuilder sheet = new StringBuilder();
        sheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        // styled (the backup workbook): the header row stays on screen while scrolling, a filter on every column
        if (styled) sheet.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/><selection pane=\"bottomLeft\"/></sheetView></sheetViews>");
        if (autoWidth && rows.Count > 0)
        {
            int nCols = rows[0].Length;
            sheet.Append("<cols>");
            for (int c = 0; c < nCols; c++)
            {
                int maxLen = 6;
                for (int ri = 0; ri < rows.Count; ri++)
                {
                    // bold rows other than the header are group headers: they sit in column A and overflow to the right
                    if (ri != 0 && boldRowIndices.Contains(ri)) continue;
                    string[] r = rows[ri];
                    if (c < r.Length && r[c] != null && r[c].Length > maxLen) maxLen = r[c].Length;
                }
                if (maxLen > 60) maxLen = 60;
                sheet.Append("<col min=\"" + (c + 1) + "\" max=\"" + (c + 1) + "\" width=\"" + (maxLen + 2) + "\" customWidth=\"1\"/>");
            }
            sheet.Append("</cols>");
        }
        sheet.Append("<sheetData>");

        int rowNum = 0;

        if (titleLines != null && titleLines.Count > 0)
        {
            foreach (string t in titleLines)
            {
                rowNum += 1;
                sheet.Append("<row r=\"" + rowNum + "\">");
                sheet.Append(CellXml("A" + rowNum, t, true));
                sheet.Append("</row>");
            }
            rowNum += 1;   // blank spacer row after the titles
        }

        // Optional numbering row above the headings (1, 2, 3 ... as in a printed register); blank entries stay empty.
        if (numberRow != null)
        {
            rowNum += 1;
            sheet.Append("<row r=\"" + rowNum + "\">");
            for (int col = 0; col < numberRow.Length; col++)
                if (!string.IsNullOrEmpty(numberRow[col])) sheet.Append(CellXml(ColLetter(col) + rowNum, numberRow[col], true));
            sheet.Append("</row>");
        }

        int dataIndex = 0;
        foreach (string[] r in rows)
        {
            rowNum += 1;
            sheet.Append("<row r=\"" + rowNum + "\"" + (styled && dataIndex == 0 ? " ht=\"30\" customHeight=\"1\"" : tallRows != null && tallRows.Contains(dataIndex) ? " ht=\"42\" customHeight=\"1\"" : "") + ">");
            bool isHeader = boldRowIndices.Contains(dataIndex);
            for (int col = 0; col <= r.Length - 1; col++)
            {
                // group-header row: leave the empty cells truly empty so the header text can overflow across them
                if (isHeader && dataIndex != 0 && col > 0 && string.IsNullOrEmpty(r[col])) continue;
                sheet.Append(CellXml(ColLetter(col) + rowNum, r[col], isHeader, styled ? 2 : 0));
            }
            sheet.Append("</row>");
            dataIndex += 1;
        }

        sheet.Append("</sheetData>");
        if (styled && rows.Count > 0 && rows[0].Length > 0)
            sheet.Append("<autoFilter ref=\"A1:" + ColLetter(rows[0].Length - 1) + rowNum + "\"/>");
        if (hasDrawing)
            sheet.Append("<drawing r:id=\"rId1\"/>");
        sheet.Append("</worksheet>");
        return sheet.ToString();
    }

    private static byte[] BuildXlsx(List<string[]> rows, List<string> titleLines, HashSet<int> boldRowIndices, bool autoWidth = false, string[] numberRow = null)
    {
        string sheet = SheetXml(rows, titleLines, boldRowIndices, autoWidth, numberRow);

        using (MemoryStream ms = new MemoryStream())
        {
            using (ZipArchive zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                WriteEntry(zip, "[Content_Types].xml", ContentTypesXml());
                WriteEntry(zip, "_rels/.rels", RootRelsXml());
                WriteEntry(zip, "xl/workbook.xml", WorkbookXml());
                WriteEntry(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml());
                WriteEntry(zip, "xl/styles.xml", StylesXml());
                WriteEntry(zip, "xl/worksheets/sheet1.xml", sheet);
            }
            return ms.ToArray();
        }
    }

    // ---------- one workbook, one sheet per table (a full backup of several tables) ----------

    // Every table becomes a sheet of its own (sheet name = the key, cleaned to Excel's rules); the first row is the bold header,
    // columns are sized to their content. Nothing is dropped (the hidden-column cookie of the screen does not apply to a backup).
    // imageLoader: a column named "Photo" holds the path of a picture; the loader returns its bytes (a small JPEG, null = none) and
    // the picture is placed in that cell (the path text is not written). Without a loader the column is left as it is.
    public static byte[] BuildWorkbook(IList<KeyValuePair<string, DataTable>> sheets, List<string> titleLines = null, Func<string, byte[]> imageLoader = null)
    {
        var names = new List<string>();
        var xmls = new List<string>();
        var pictures = new List<List<KeyValuePair<int, byte[]>>>();     // per sheet: (0-based row, jpeg) pairs of the Photo column
        int photoColumn;

        foreach (var kv in sheets)
        {
            string name = Regex.Replace(kv.Key ?? "", @"[\\/?*\[\]:]", " ").Trim();
            if (name.Length == 0) name = "Sheet" + (names.Count + 1);
            if (name.Length > 31) name = name.Substring(0, 31);
            string baseName = name;
            for (int n = 2; names.Contains(name); n++)
                name = baseName.Substring(0, Math.Min(baseName.Length, 28)) + " " + n;

            DataTable dt = kv.Value;
            var rows = new List<string[]>();
            rows.Add(dt.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray());

            photoColumn = imageLoader != null && dt.Columns.Contains("Photo") ? dt.Columns["Photo"].Ordinal : -1;
            var pics = new List<KeyValuePair<int, byte[]>>();
            var tall = new HashSet<int>();

            foreach (DataRow dr in dt.Rows)
            {
                string[] line = dt.Columns.Cast<DataColumn>().Select(c => dr[c] == DBNull.Value ? "" : Convert.ToString(dr[c])).ToArray();

                if (photoColumn >= 0)
                {
                    byte[] jpg = line[photoColumn].Trim().Length == 0 ? null : imageLoader(line[photoColumn].Trim());
                    line[photoColumn] = "";

                    if (jpg != null)
                    {
                        pics.Add(new KeyValuePair<int, byte[]>(rows.Count, jpg));     // rows.Count = this row's index in the sheet (header = 0)
                        tall.Add(rows.Count);
                    }
                }

                rows.Add(line);
            }

            names.Add(name);
            pictures.Add(pics);
            xmls.Add(SheetXml(rows, titleLines, new HashSet<int> { 0 }, true, null, true, tall, pics.Count > 0));
        }

        var ct = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Default Extension=\"jpeg\" ContentType=\"image/jpeg\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        var wb =new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        var rels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");

        for (int i = 0; i < names.Count; i++)
        {
            int id = i + 1;
            ct.Append("<Override PartName=\"/xl/worksheets/sheet" + id + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
            wb.Append("<sheet name=\"" + Esc(names[i]) + "\" sheetId=\"" + id + "\" r:id=\"rId" + id + "\"/>");
            rels.Append("<Relationship Id=\"rId" + id + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet" + id + ".xml\"/>");

            if (pictures[i].Count > 0)
                ct.Append("<Override PartName=\"/xl/drawings/drawing" + id + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/>");
        }

        ct.Append("</Types>");
        wb.Append("</sheets></workbook>");
        rels.Append("<Relationship Id=\"rId" + (names.Count + 1) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");

        using (MemoryStream ms = new MemoryStream())
        {
            using (ZipArchive zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                WriteEntry(zip, "[Content_Types].xml", ct.ToString());
                WriteEntry(zip, "_rels/.rels", RootRelsXml());
                WriteEntry(zip, "xl/workbook.xml", wb.ToString());
                WriteEntry(zip, "xl/_rels/workbook.xml.rels", rels.ToString());
                WriteEntry(zip, "xl/styles.xml", BackupStylesXml());
                int image = 0;

                for (int i = 0; i < xmls.Count; i++)
                {
                    int id = i + 1;
                    WriteEntry(zip, "xl/worksheets/sheet" + id + ".xml", xmls[i]);

                    if (pictures[i].Count == 0)
                        continue;

                    // the pictures of this sheet: one drawing, one relationship per picture, the jpeg files under xl/media
                    var dr = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<xdr:wsDr xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" " +
                        "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
                    var drRels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
                    int k = 0;

                    foreach (var p in pictures[i])
                    {
                        k++;
                        image++;
                        string rid = "rId" + k;
                        WriteBytes(zip, "xl/media/image" + image + ".jpeg", p.Value);
                        drRels.Append("<Relationship Id=\"" + rid + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"../media/image" + image + ".jpeg\"/>");
                        // 50 x 50 pixels (476250 EMU), 4 pixels in from the top left corner of the cell
                        dr.Append("<xdr:oneCellAnchor><xdr:from><xdr:col>" + PhotoColumnIndex(sheets[i].Value) + "</xdr:col><xdr:colOff>38100</xdr:colOff><xdr:row>" + p.Key + "</xdr:row><xdr:rowOff>38100</xdr:rowOff></xdr:from>" +
                            "<xdr:ext cx=\"476250\" cy=\"476250\"/><xdr:pic><xdr:nvPicPr><xdr:cNvPr id=\"" + (k + 1) + "\" name=\"Photo " + k + "\"/><xdr:cNvPicPr/></xdr:nvPicPr>" +
                            "<xdr:blipFill><a:blip r:embed=\"" + rid + "\"/><a:stretch><a:fillRect/></a:stretch></xdr:blipFill>" +
                            "<xdr:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"476250\" cy=\"476250\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></xdr:spPr></xdr:pic><xdr:clientData/></xdr:oneCellAnchor>");
                    }

                    dr.Append("</xdr:wsDr>");
                    drRels.Append("</Relationships>");
                    WriteEntry(zip, "xl/drawings/drawing" + id + ".xml", dr.ToString());
                    WriteEntry(zip, "xl/drawings/_rels/drawing" + id + ".xml.rels", drRels.ToString());
                    WriteEntry(zip, "xl/worksheets/_rels/sheet" + id + ".xml.rels",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing" + id + ".xml\"/></Relationships>");
                }
            }
            return ms.ToArray();
        }
    }

    private static int PhotoColumnIndex(DataTable dt)
    {
        return dt.Columns.Contains("Photo") ? dt.Columns["Photo"].Ordinal : 0;
    }

    private static void WriteBytes(ZipArchive zip, string name, byte[] data)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.NoCompression);     // jpeg is compressed already
        using (Stream s = entry.Open())
            s.Write(data, 0, data.Length);
    }

    public static void StreamWorkbook(HttpContext ctx, IList<KeyValuePair<string, DataTable>> sheets, string fileName, List<string> titleLines = null, Func<string, byte[]> imageLoader = null)
    {
        WriteResponse(ctx, BuildWorkbook(sheets, titleLines, imageLoader), fileName);
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using (StreamWriter sw = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
        {
            sw.Write(content);
        }
    }

    // A cell is written as a NUMBER when it looks like an amount/short integer
    // (so Excel can sum it), otherwise as inline text - long codes like account
    // numbers stay text so they don't lose digits or turn into 1.2E+13.
    private static string CellXml(string cellRef, string raw, bool bold, int dataStyle = 0)
    {
        string styleAttr = bold ? " s=\"1\"" : dataStyle > 0 ? " s=\"" + dataStyle + "\"" : "";
        if (raw == null) raw = "";
        string num = raw.Replace(",", "").Trim();
        if (num.Length > 0 && Regex.IsMatch(num, @"^-?\d+(\.\d+)?$")
            && (num.Contains(".") || num.TrimStart('-').Length <= 9)
            && !(num.Length > 1 && num[0] == '0' && num[1] != '.'))      // 0300 / 0082 are codes: keep the leading zero
        {
            return "<c r=\"" + cellRef + "\"" + styleAttr + "><v>" + num + "</v></c>";
        }
        return "<c r=\"" + cellRef + "\" t=\"inlineStr\"" + styleAttr +
               "><is><t xml:space=\"preserve\">" + Esc(raw) + "</t></is></c>";
    }

    private static string CleanText(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = Regex.Replace(s, "<[^>]+>", "");     // strip HTML tags (badges, links, etc.)
        s = HttpUtility.HtmlDecode(s);           // &nbsp; &amp; &mdash; -> real chars
        return s.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private static string Esc(string s)
    {
        return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static string ColLetter(int index)
    {
        string s = "";
        index += 1;
        while (index > 0)
        {
            int m = (index - 1) % 26;
            s = (char)(65 + m) + s;
            index = (index - m) / 26;
        }
        return s;
    }

    // ---------- static Open XML parts ----------

    private static string ContentTypesXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>";
    }

    private static string RootRelsXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>";
    }

    private static string WorkbookXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheets><sheet name=\"Sheet1\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>";
    }

    private static string WorkbookRelsXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            "</Relationships>";
    }

    private static string StylesXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills>" +
            "<borders count=\"1\"><border/></borders>" +
            "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs>" +
            "<cellXfs count=\"2\"><xf/><xf fontId=\"1\" applyFont=\"1\"/></cellXfs>" +
            "</styleSheet>";
    }

    // styles of the backup workbook: 1 = header (white bold on dark blue, centred, wrapped, thin border), 2 = data cell (thin light border)
    private static string BackupStylesXml()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1F3A5F\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
            "<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border>" +
            "<border><left style=\"thin\"><color rgb=\"FFBFC7D5\"/></left><right style=\"thin\"><color rgb=\"FFBFC7D5\"/></right>" +
            "<top style=\"thin\"><color rgb=\"FFBFC7D5\"/></top><bottom style=\"thin\"><color rgb=\"FFBFC7D5\"/></bottom><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs>" +
            "<cellXfs count=\"3\"><xf/>" +
            "<xf fontId=\"1\" fillId=\"2\" borderId=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\" wrapText=\"1\"/></xf>" +
            "<xf borderId=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"top\"/></xf></cellXfs>" +
            "</styleSheet>";
    }

    // ---------- KSVJ reports (RkReport model of ReportKit) ----------

    public static void StreamReport(HttpContext ctx, RkReport rep, string fileName)
    {
        WriteResponse(ctx, BuildFromReport(DropReportColumns(rep, HiddenColumns(ctx))), fileName);
    }

    // ---------------------------------------------------------------- Excel (.xlsx written by hand)

    private static string X(string s)
    {
        if (s == null) return "";

        var sb = new StringBuilder(s.Length);

        foreach (char ch in s)
        {
            if (ch == '\t' || ch == '\n' || ch == '\r' || ch >= 0x20)
            {
                if (ch == '&') sb.Append("&amp;");
                else if (ch == '<') sb.Append("&lt;");
                else if (ch == '>') sb.Append("&gt;");
                else if (ch == '"') sb.Append("&quot;");
                else sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    private static string ColName(int index)     // 0 -> A
    {
        string s = "";
        index++;
        while (index > 0)
        {
            int m = (index - 1) % 26;
            s = (char)('A' + m) + s;
            index = (index - 1) / 26;
        }
        return s;
    }

    // style ids written in styles.xml below
    private const int StText = 0, StTitle = 1, StBold = 2, StHead = 3, StNum = 4, StDate = 5, StBoldNum = 6, StGroup = 7, StInt = 8, StSub = 9, StLine = 10,
                      StNumBlank0 = 11, StBoldNumDash0 = 12, StHeadCenter = 13, StSubNote = 14, StSubLeft = 15;

    public static byte[] BuildFromReport(RkReport rep)
    {
        int n = rep.Columns.Length;
        var sb = new StringBuilder();
        int row = 0;

        var imgBytes = new List<byte[]>();
        var imgByPath = new Dictionary<string, int>();   // same photo / avatar is stored once
        var anchors = new List<int[]>();                  // { row, col, imageIndex }
        bool hasImg = Array.Exists(rep.Columns, x => x.Kind == "img");

        Func<int, string, int, string> text = (col, val, style) =>
            "<c r=\"" + ColName(col) + row + "\" t=\"inlineStr\" s=\"" + style + "\"><is><t xml:space=\"preserve\">" + X(val) + "</t></is></c>";

        Func<int, decimal, int, string> number = (col, val, style) =>
            "<c r=\"" + ColName(col) + row + "\" s=\"" + style + "\"><v>" + val.ToString(CultureInfo.InvariantCulture) + "</v></c>";

        Func<int, DateTime, int, string> date = (col, val, style) =>
            "<c r=\"" + ColName(col) + row + "\" s=\"" + style + "\"><v>" + val.ToOADate().ToString(CultureInfo.InvariantCulture) + "</v></c>";

        sb.Append("<sheetData>");

        row++; sb.Append("<row r=\"").Append(row).Append("\">").Append(text(0, rep.Title, StTitle)).Append("</row>");

        foreach (string l in rep.Lines)
        {
            row++; sb.Append("<row r=\"").Append(row).Append("\">").Append(text(0, l, StLine)).Append("</row>");
        }

        row++;      // blank line
        row++;
        var merges = new List<string>();
        int numSt = rep.BlankZeros ? StNumBlank0 : StNum;
        int sumSt = rep.BlankZeros ? StBoldNumDash0 : StBoldNum;

        if (ReportKit.HasBands(rep))
        {
            // two header rows: band titles over their columns, columns without a band merged over both rows
            int top = row;
            sb.Append("<row r=\"").Append(row).Append("\">");
            int col = 0;

            foreach (RkBand b in rep.Bands)
            {
                if (string.IsNullOrEmpty(b.Label))
                    for (int k = 0; k < b.Span; k++, col++)
                    {
                        sb.Append(text(col, rep.Columns[col].Header, StHeadCenter));
                        merges.Add(ColName(col) + top + ":" + ColName(col) + (top + 1));
                    }
                else
                {
                    sb.Append(text(col, b.Label, StHeadCenter));
                    for (int k = 1; k < b.Span; k++) sb.Append("<c r=\"").Append(ColName(col + k)).Append(row).Append("\" s=\"").Append(StHeadCenter).Append("\"/>");
                    if (b.Span > 1) merges.Add(ColName(col) + top + ":" + ColName(col + b.Span - 1) + top);
                    col += b.Span;
                }
            }

            sb.Append("</row>");
            row++;
            sb.Append("<row r=\"").Append(row).Append("\">");
            col = 0;

            foreach (RkBand b in rep.Bands)
                for (int k = 0; k < b.Span; k++, col++)
                    sb.Append(string.IsNullOrEmpty(b.Label)
                        ? "<c r=\"" + ColName(col) + row + "\" s=\"" + StHeadCenter + "\"/>"
                        : text(col, rep.Columns[col].Header, StHeadCenter));

            sb.Append("</row>");
        }
        else
        {
            sb.Append("<row r=\"").Append(row).Append("\">");
            for (int i = 0; i < n; i++) sb.Append(text(i, rep.Columns[i].Header, StHead));
            sb.Append("</row>");
        }

        int headerRow = row;

        foreach (RkRow r in rep.Rows)
        {
            row++;
            sb.Append("<row r=\"").Append(row).Append("\"");
            if (hasImg && r.Kind == "data") sb.Append(" ht=\"34\" customHeight=\"1\"");
            sb.Append(">");

            if (r.Kind == "group")
            {
                sb.Append(text(0, r.Label, StGroup));
                for (int i = 1; i < n; i++) sb.Append("<c r=\"").Append(ColName(i)).Append(row).Append("\" s=\"").Append(StGroup).Append("\"/>");
            }
            else if (r.Kind == "subtotal" || r.Kind == "total")
            {
                int first = n;
                for (int i = 0; i < n; i++) if (r.Cells[i] != null) { first = i; break; }
                if (first == 0) first = 1;

                // "Subtotal\tSummary for X": first part in column A, the rest in the column before the sums
                string[] lp = (r.Label ?? "").Split(new[] { '\t' }, 2);
                bool split = lp.Length == 2 && first >= 2;

                for (int i = 0; i < n; i++)
                {
                    if (split && i == 0) sb.Append(text(i, lp[0], StSubLeft));
                    else if (split && i == first - 1) sb.Append(text(i, lp[1], r.Kind == "subtotal" ? StSubNote : StSubLeft));
                    else if (!split && i == first - 1) sb.Append(text(i, (r.Label ?? "").Replace('\t', ' '), StSub));
                    else if (i >= first && r.Cells[i] != null) sb.Append(number(i, Convert.ToDecimal(r.Cells[i], CultureInfo.InvariantCulture), sumSt));
                    else sb.Append("<c r=\"").Append(ColName(i)).Append(row).Append("\" s=\"").Append(StSub).Append("\"/>");
                }
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    object v = r.Cells[i];
                    RkColumn c = rep.Columns[i];

                    if (c.Kind == "img")
                    {
                        string key = Convert.ToString(v) ?? "";
                        int idx;

                        if (!imgByPath.TryGetValue(key, out idx))
                        {
                            byte[] tb = ReportKit.ThumbBytes(key);
                            idx = tb == null ? -1 : imgBytes.Count;
                            if (tb != null) imgBytes.Add(tb);
                            imgByPath[key] = idx;
                        }

                        if (idx >= 0) anchors.Add(new[] { row, i, idx });
                        continue;
                    }

                    if (v == null) continue;

                    try
                    {
                        if (c.Kind == "num") sb.Append(number(i, Convert.ToDecimal(v, CultureInfo.InvariantCulture), numSt));
                        else if (c.Kind == "int") sb.Append(number(i, Convert.ToDecimal(v, CultureInfo.InvariantCulture), StInt));
                        else if (c.Kind == "date" && v is DateTime) sb.Append(date(i, (DateTime)v, StDate));
                        else sb.Append(text(i, ReportKit.Fmt(v, c), StText));
                    }
                    catch
                    {
                        sb.Append(text(i, Convert.ToString(v), StText));
                    }
                }
            }

            sb.Append("</row>");
        }

        sb.Append("</sheetData>");

        if (merges.Count > 0)
        {
            sb.Append("<mergeCells count=\"").Append(merges.Count).Append("\">");
            foreach (string m in merges) sb.Append("<mergeCell ref=\"").Append(m).Append("\"/>");
            sb.Append("</mergeCells>");
        }

        var cols = new StringBuilder("<cols>");
        for (int i = 0; i < n; i++)
        {
            double w;
            if (!double.TryParse(rep.Columns[i].Width, NumberStyles.Any, CultureInfo.InvariantCulture, out w))
                w = rep.Columns[i].Kind == "num" ? 15 : rep.Columns[i].Kind == "date" ? 13 : rep.Columns[i].Kind == "int" ? 10 : 22;
            cols.Append("<col min=\"").Append(i + 1).Append("\" max=\"").Append(i + 1).Append("\" width=\"").Append(w.ToString(CultureInfo.InvariantCulture)).Append("\" customWidth=\"1\"/>");
        }
        cols.Append("</cols>");

        string sheet =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
           "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheetPr><pageSetUpPr fitToPage=\"1\"/></sheetPr>" +
            "<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"" + headerRow + "\" topLeftCell=\"A" + (headerRow + 1) + "\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>" +
            "<sheetFormatPr defaultRowHeight=\"15\"/>" +
            cols + sb +
            "<pageMargins left=\"0.4\" right=\"0.4\" top=\"0.5\" bottom=\"0.5\" header=\"0.3\" footer=\"0.3\"/>" +
            "<pageSetup paperSize=\"9\" orientation=\"" + (rep.Landscape ? "landscape" : "portrait") + "\" fitToWidth=\"1\" fitToHeight=\"0\"/>" +
            (anchors.Count > 0 ? "<drawing r:id=\"rId1\"/>" : "") +
            "</worksheet>";

        string styles =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<numFmts count=\"4\"><numFmt numFmtId=\"164\" formatCode=\"#,##0.00;[Red]-#,##0.00\"/><numFmt numFmtId=\"165\" formatCode=\"dd\\-mmm\\-yyyy\"/>" +
            "<numFmt numFmtId=\"166\" formatCode=\"#,##0.00;[Red]-#,##0.00;\"/><numFmt numFmtId=\"167\" formatCode=\"#,##0.00;[Red]-#,##0.00;&quot;-&quot;\"/></numFmts>" +
            "<fonts count=\"5\">" +
            "<font><sz val=\"10\"/><name val=\"Arial\"/></font>" +
            "<font><b/><sz val=\"14\"/><name val=\"Arial\"/></font>" +
            "<font><b/><sz val=\"10\"/><name val=\"Arial\"/></font>" +
            "<font><b/><sz val=\"10\"/><color rgb=\"FFFFFFFF\"/><name val=\"Arial\"/></font>" +
            "<font><i/><sz val=\"8\"/><name val=\"Arial\"/></font>" +
            "</fonts>" +
            "<fills count=\"5\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF0D1F3C\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE9EEF5\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDFE7F1\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"16\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"><alignment vertical=\"top\" wrapText=\"1\"/></xf>" +                              // 0 text
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +                                                              // 1 title
            "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +                                                              // 2 bold
            "<xf numFmtId=\"0\" fontId=\"3\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"><alignment vertical=\"center\" wrapText=\"1\"/></xf>" + // 3 header
            "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +                                                     // 4 number
            "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"><alignment horizontal=\"center\"/></xf>" +              // 5 date
            "<xf numFmtId=\"164\" fontId=\"2\" fillId=\"4\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\"/>" +                     // 6 bold number
            "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +                                              // 7 group
            "<xf numFmtId=\"3\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +                                                      // 8 integer
     "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"4\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"><alignment horizontal=\"right\"/></xf>" +          // 9 sub / total label
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"><alignment vertical=\"top\"/></xf>" +                                              // 10 title line, no wrap
            "<xf numFmtId=\"166\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +                                                     // 11 number, 0 shows empty
            "<xf numFmtId=\"167\" fontId=\"2\" fillId=\"4\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\"><alignment horizontal=\"right\"/></xf>" + // 12 bold number, 0 shows -
            "<xf numFmtId=\"0\" fontId=\"3\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"><alignment horizontal=\"center\" vertical=\"center\" wrapText=\"1\"/></xf>" + // 13 header, centred
            "<xf numFmtId=\"0\" fontId=\"4\" fillId=\"4\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +                                              // 14 sub-total note (italic)
            "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"4\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +                                              // 15 sub-total label, left
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>";

        string sheetName = (rep.SheetName ?? "Report");
        foreach (char bad in new[] { '\\', '/', '?', '*', '[', ']', ':' }) sheetName = sheetName.Replace(bad, ' ');
        if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);

        using (var ms = new MemoryStream())
        {
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                Add(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Default Extension=\"jpg\" ContentType=\"image/jpeg\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                    "<Override PartName=\"/xl/drawings/drawing1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/>" +
                    "</Types>");
                Add(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                Add(zip, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    "<sheets><sheet name=\"" + X(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                Add(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
                Add(zip, "xl/styles.xml", styles);
                Add(zip, "xl/worksheets/sheet1.xml", sheet);

                if (anchors.Count > 0)
                {
                    Add(zip, "xl/worksheets/_rels/sheet1.xml.rels",
                        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing1.xml\"/></Relationships>");

                    var dr = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                        "<xdr:wsDr xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");

                    for (int k = 0; k < anchors.Count; k++)
                    {
                        int[] a = anchors[k];
                        dr.Append("<xdr:oneCellAnchor><xdr:from><xdr:col>").Append(a[1]).Append("</xdr:col><xdr:colOff>38100</xdr:colOff><xdr:row>")
                          .Append(a[0] - 1).Append("</xdr:row><xdr:rowOff>38100</xdr:rowOff></xdr:from><xdr:ext cx=\"342900\" cy=\"342900\"/>")
                          .Append("<xdr:pic><xdr:nvPicPr><xdr:cNvPr id=\"").Append(k + 2).Append("\" name=\"Photo ").Append(k + 1)
                          .Append("\"/><xdr:cNvPicPr><a:picLocks noChangeAspect=\"1\"/></xdr:cNvPicPr></xdr:nvPicPr>")
                          .Append("<xdr:blipFill><a:blip r:embed=\"rId").Append(a[2] + 1).Append("\"/><a:stretch><a:fillRect/></a:stretch></xdr:blipFill>")
                          .Append("<xdr:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"342900\" cy=\"342900\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></xdr:spPr></xdr:pic><xdr:clientData/></xdr:oneCellAnchor>");
                    }
                    dr.Append("</xdr:wsDr>");
                    Add(zip, "xl/drawings/drawing1.xml", dr.ToString());

                    var rels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
                    for (int m = 0; m < imgBytes.Count; m++)
                    {
                        rels.Append("<Relationship Id=\"rId").Append(m + 1).Append("\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"../media/image").Append(m + 1).Append(".jpg\"/>");
                        ZipArchiveEntry me = zip.CreateEntry("xl/media/image" + (m + 1) + ".jpg");
                        using (var s = me.Open()) s.Write(imgBytes[m], 0, imgBytes[m].Length);
                    }
                    rels.Append("</Relationships>");
                    Add(zip, "xl/drawings/_rels/drawing1.xml.rels", rels.ToString());
                }
            }

            return ms.ToArray();
        }
    }

    // several finished reports in ONE workbook, one sheet each (sheet name = the key). Every sheet is written exactly like a single report
    // (same styles, frozen header, number and date formats), so the sheets are taken from BuildFromReport and put together.
    // Reports with a photo column are not supported here (a sheet with a picture keeps no picture).
    public static byte[] BuildWorkbookFromReports(IList<KeyValuePair<string, RkReport>> reports)
    {
        var names = new List<string>();
        var sheetXml = new List<string>();
        string styles = null;

        foreach (var kv in reports)
        {
            using (var src = new ZipArchive(new MemoryStream(BuildFromReport(kv.Value)), ZipArchiveMode.Read))
            {
                string s = ReadEntry(src, "xl/worksheets/sheet1.xml");
                int d = s.IndexOf("<drawing ", StringComparison.Ordinal);

                if (d >= 0)
                    s = s.Substring(0, d) + s.Substring(s.IndexOf("/>", d, StringComparison.Ordinal) + 2);

                if (styles == null)
                    styles = ReadEntry(src, "xl/styles.xml");

                sheetXml.Add(s);
            }

            string name = Regex.Replace(kv.Key ?? "", @"[\\/?*\[\]:]", " ").Trim();
            if (name.Length == 0) name = "Sheet" + (names.Count + 1);
            if (name.Length > 31) name = name.Substring(0, 31);
            string baseName = name;
            for (int n = 2; names.Contains(name); n++)
                name = baseName.Substring(0, Math.Min(baseName.Length, 28)) + " " + n;
            names.Add(name);
        }

        var ct = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        var wb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        var rels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");

        for (int i = 0; i < names.Count; i++)
        {
            int id = i + 1;
            ct.Append("<Override PartName=\"/xl/worksheets/sheet" + id + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
            wb.Append("<sheet name=\"" + X(names[i]) + "\" sheetId=\"" + id + "\" r:id=\"rId" + id + "\"/>");
            rels.Append("<Relationship Id=\"rId" + id + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet" + id + ".xml\"/>");
        }

        ct.Append("</Types>");
        wb.Append("</sheets></workbook>");
        rels.Append("<Relationship Id=\"rId" + (names.Count + 1) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");

        using (var ms = new MemoryStream())
        {
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                Add(zip, "[Content_Types].xml", ct.ToString());
                Add(zip, "_rels/.rels", RootRelsXml());
                Add(zip, "xl/workbook.xml", wb.ToString());
                Add(zip, "xl/_rels/workbook.xml.rels", rels.ToString());
                Add(zip, "xl/styles.xml", styles ?? StylesXml());

                for (int i = 0; i < sheetXml.Count; i++)
                    Add(zip, "xl/worksheets/sheet" + (i + 1) + ".xml", sheetXml[i]);
            }

            return ms.ToArray();
        }
    }

    public static void StreamReports(HttpContext ctx, IList<KeyValuePair<string, RkReport>> reports, string fileName)
    {
        WriteResponse(ctx, BuildWorkbookFromReports(reports), fileName);
    }

    private static string ReadEntry(ZipArchive zip, string name)
    {
        using (var sr = new StreamReader(zip.GetEntry(name).Open(), new UTF8Encoding(false)))
            return sr.ReadToEnd();
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry e = zip.CreateEntry(name);

        using (var s = e.Open())
        {
            byte[] b = new UTF8Encoding(false).GetBytes(content);
            s.Write(b, 0, b.Length);
        }
    }
}
