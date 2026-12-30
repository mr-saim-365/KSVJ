using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.UI.WebControls;

/// <summary>
/// C# equivalent of the VB modGeneral module.
/// VB modules become static classes in C#.
/// </summary>
public static class modGeneral
{
    public static cls_Database objDataBase = new cls_Database();
    public static string gCompanyId = "2";

    public const string LONGDATEFORMATDISPLAY = "dd-MM-yyyy HH:mm tt";
    public const string SHORTDATEFORMATDISPLAY = "dd-MM-yyyy";
    public const string SQLSHORTDATEFORMAT     = "yyyy-MM-dd";
    public const string SQLLONGDATEFORMAT      = "yyyy-MM-dd HH:mm:ss";

    public static bool ShowDetailError = false;

    public const int TYPE_ADMINISTRATOR = 1;
    public const int TYPE_GENERAL_USER  = 3;
    public const string OUTOFSTOCK      = "";

    public static string strYourSiteFQDN = "http://212.64.150.170";

    // =============================================
    // AccountType enum
    // =============================================
    public enum AccountType
    {
        Receivable             = 1,
        OtherCurrentAsset      = 2,
        FixedAsset             = 3,
        OtherAsset             = 4,
        AccountPayable         = 5,
        TradingExpense         = 6,
        AdministrativeExpense  = 7,
        CapitalAccount         = 8,
        Sales                  = 9,
        CostofGoodSold         = 10,
        OtherBusinessReceipts  = 11,
        ProfitLossAccount      = 12,
        BankBalance            = 13,
        CashBalance            = 14,
        StocksinHand           = 15,
        ManufacturingExpense   = 16
    }

    // =============================================
    // SortMode enum
    // =============================================
    public enum SortMode
    {
        ByTextAsc,   // default
        ByTextDesc,
        ByIdAsc,
        ByIdDesc
    }

    // =============================================
    // gFixQuotes
    // =============================================
    public static string gFixQuotes(string sText)
    {
        if (sText == null)
            return "NULL";
        else if (sText.Trim().Length == 0)
            return "NULL";
        else
            return "'" + sText.Replace("'", "''") + "'";
    }

    /// <summary>Overload accepting any object — converts to string first.</summary>
    public static string gFixQuotes(object value)
    {
        return gFixQuotes(value?.ToString());
    }

    /// <summary>
    /// Turns a PicPath value from a *_temp table into a "~/"-rooted virtual
    /// path safe to pass to ResolveUrl/Image.ImageUrl. Temp PicPath values
    /// come from two different sources that don't agree on format: the
    /// COPY mode of sp_tb_member_mst_temp/_wife_det_temp/_child_det_temp
    /// snapshots the value straight off the live table (already "~/Admin/"
    /// rooted), while a fresh photo saved through the temp-side upload
    /// helpers (SaveRegistrationPhoto, SaveMemberChildPhoto) may be an
    /// older bare-relative value ("Documents/...") from before those were
    /// fixed to also save rooted. Checking for the "~/" prefix here handles
    /// both without needing a data migration.
    /// </summary>
    public static string ResolveAdminPicPath(string picPath)
    {
        if (string.IsNullOrEmpty(picPath))
            return null;

        return picPath.StartsWith("~/", StringComparison.Ordinal)
            ? picPath
            : "~/Admin/" + picPath;
    }

    // =============================================
    // gFixDoubleQuotes
    // =============================================
    public static string gFixDoubleQuotes(string sText)
    {
        if (sText == null)
            return "";
        else if (sText.Trim().Length == 0)
            return "";
        else
            return "\"" + sText.Replace("\"", "\"\"") + "\"";
    }

    // =============================================
    // gFixADONull
    // =============================================
    public static object gFixADONull(Type pType, object pColumnValue)
    {
        switch (pType.Name)
        {
            case "Int16":
            case "Int32":
            case "Int64":
            case "UInt32":
            case "Decimal":
            case "Double":
            case "Single":
                return pColumnValue.ToString() == "" ? (object)0 : pColumnValue;

            case "String":
                return "" + pColumnValue;

            case "DateTime":
                return "" + pColumnValue;

            case "Boolean":
                return pColumnValue.ToString() == "" ? (object)0 : pColumnValue;

            default:
                return pColumnValue;
        }
    }

    // =============================================
    // GetFileName
    // =============================================
    public static string GetFileName(string strPath)
    {
        int lastSlash = strPath.LastIndexOf('\\');
        if (lastSlash > 0)
            return strPath.Substring(lastSlash + 1);
        else
            return strPath;
    }

    // =============================================
    // Encrypt / Decrypt  (XOR 13 — same logic)
    // =============================================
    public static string Encrypt(string sString)
    {
        char[] chars = sString.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            chars[i] = (char)(chars[i] ^ 13);
        return new string(chars);
    }

    public static string Decrypt(string sString)
    {
        // XOR 13 is its own inverse
        char[] chars = sString.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            chars[i] = (char)(chars[i] ^ 13);
        return new string(chars);
    }

    // =============================================
    // SetTextInCombo
    // =============================================
    public static void SetTextInCombo(DropDownList pobjCombo, string pValue)
    {
        for (int index = 0; index < pobjCombo.Items.Count; index++)
        {
            if (string.Compare(pobjCombo.Items[index].Text, pValue, StringComparison.OrdinalIgnoreCase) == 0)
            {
                pobjCombo.SelectedIndex = index;
                break;
            }
        }
    }

    // =============================================
    // SetValueInCombo
    // =============================================
    public static void SetValueInCombo(DropDownList pobjCombo, string pValue)
    {
        for (int index = 0; index < pobjCombo.Items.Count; index++)
        {
            if (pobjCombo.Items[index].Value == pValue)
            {
                pobjCombo.SelectedIndex = index;
                break;
            }
        }
    }

    // =============================================
    // PopulateComboBoxGrid  (no leading blank item)
    // =============================================
    public static void PopulateComboBoxGrid(DataSet lbDS, DropDownList objList,
                                            string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();

        for (int i = 0; i < lbDS.Tables[0].Rows.Count; i++)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[i][TextColumn] + "",
                lbDS.Tables[0].Rows[i][idColumn].ToString()));
    }

    // =============================================
    // PopulateComboBoxDash  (leading dash item)
    // =============================================
    public static void PopulateComboBoxDash(DataSet lbDS, DropDownList objList,
                                            string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();
        objList.Items.Add(new ListItem(Title, ""));

        for (int i = 0; i < lbDS.Tables[0].Rows.Count; i++)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[i][TextColumn] + "",
                lbDS.Tables[0].Rows[i][idColumn].ToString()));
    }

    // =============================================
    // PopulateDropDown  (with SortMode)
    // =============================================
    public static void PopulateDropDown(DataSet lbDS, DropDownList objList,
                                        string idColumn, string textColumn,
                                        string title,
                                        SortMode sortMode = SortMode.ByTextAsc)
    {
        if (lbDS == null || lbDS.Tables.Count == 0) return;
        if (objList == null) return;

        string sortExpression;
        switch (sortMode)
        {
            case SortMode.ByTextAsc:  sortExpression = textColumn + " ASC";  break;
            case SortMode.ByTextDesc: sortExpression = textColumn + " DESC"; break;
            case SortMode.ByIdAsc:    sortExpression = idColumn   + " ASC";  break;
            case SortMode.ByIdDesc:   sortExpression = idColumn   + " DESC"; break;
            default:                  sortExpression = textColumn + " ASC";  break;
        }

        lbDS.Tables[0].DefaultView.Sort = sortExpression;
        objList.Items.Clear();
        objList.Items.Add(new ListItem(title, "0"));

        foreach (DataRowView row in lbDS.Tables[0].DefaultView)
        {
            string displayText = row[textColumn] != DBNull.Value ? row[textColumn].ToString() : string.Empty;
            string idValue     = row[idColumn]   != DBNull.Value ? row[idColumn].ToString()   : "0";
            objList.Items.Add(new ListItem(displayText, idValue));
        }
    }

    // =============================================
    // PopulateComboBox (DropDownList overload)
    // =============================================
    public static void PopulateComboBox(DataSet lbDS, DropDownList objList,
                                        string idColumn, string TextColumn, string Title)
    {
        if (lbDS == null || lbDS.Tables.Count == 0) return;
        if (objList == null) return;

        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();
        objList.Items.Add(new ListItem(Title, "0"));

        foreach (DataRowView row in lbDS.Tables[0].DefaultView)
        {
            string displayText = row[TextColumn] != DBNull.Value ? row[TextColumn].ToString() : string.Empty;
            string idValue     = row[idColumn]   != DBNull.Value ? row[idColumn].ToString()   : "0";
            objList.Items.Add(new ListItem(displayText, idValue));
        }
    }

    // =============================================
    // PopulateComboBox (ListBox overload)
    // =============================================
    public static void PopulateComboBox(DataSet lbDS, ListBox objList,
                                        string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();

        for (int i = 0; i < lbDS.Tables[0].Rows.Count; i++)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[i][TextColumn] + "",
                lbDS.Tables[0].Rows[i][idColumn].ToString()));
    }

    // =============================================
    // PopulateComboBoxRealTime
    // =============================================
    public static void PopulateComboBoxRealTime(DataSet lbDS, DropDownList objList,
                                                string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();
        objList.Items.Add(new ListItem(Title, "0"));

        for (int i = 0; i < lbDS.Tables[0].DefaultView.Count; i++)
        {
            DataRowView row = lbDS.Tables[0].DefaultView[i];
            objList.Items.Add(new ListItem(row[TextColumn] + "", row[idColumn].ToString()));
        }

        objList.Attributes.Add("onkeyup",
            "filterDropdown(this, document.getElementById('" + objList.ClientID + "'));");
    }

    // =============================================
    // PopulateDropDownList  (no leading blank item)
    // =============================================
    public static void PopulateDropDownList(DataSet lbDS, DropDownList objList,
                                            string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();

        for (int i = 0; i < lbDS.Tables[0].Rows.Count; i++)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[i][TextColumn] + "",
                lbDS.Tables[0].Rows[i][idColumn].ToString()));
    }

    // =============================================
    // PopulateOnlyGBPCurrency  (first row only)
    // =============================================
    public static void PopulateOnlyGBPCurrency(DataSet lbDS, DropDownList objList,
                                               string idColumn, string TextColumn, string Title)
    {
        lbDS.Tables[0].DefaultView.Sort = TextColumn + " ASC";
        objList.Items.Clear();
        objList.Items.Add(new ListItem(Title, "0"));

        // Only the first row, matching the VB  For i = 0 To 0
        if (lbDS.Tables[0].Rows.Count > 0)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[0][TextColumn] + "",
                lbDS.Tables[0].Rows[0][idColumn].ToString()));
    }

    // =============================================
    // PopulateComboBoxCustomeSort  (no sort applied)
    // =============================================
    public static void PopulateComboBoxCustomeSort(DataSet lbDS, DropDownList objList,
                                                   string idColumn, string TextColumn, string Title)
    {
        objList.Items.Clear();
        objList.Items.Add(new ListItem(Title, "0"));

        for (int i = 0; i < lbDS.Tables[0].Rows.Count; i++)
            objList.Items.Add(new ListItem(
                lbDS.Tables[0].Rows[i][TextColumn] + "",
                lbDS.Tables[0].Rows[i][idColumn].ToString()));
    }

    // =============================================
    // SetValueInListBox
    // =============================================
    public static void SetValueInListBox(ListBox objListBox, DataSet objDataSet, string ValueColumn)
    {
        for (int index = 0; index < objListBox.Items.Count; index++)
        {
            for (int index1 = 0; index1 < objDataSet.Tables[0].Rows.Count; index1++)
            {
                if (objListBox.Items[index].Value ==
                    objDataSet.Tables[0].Rows[index1][ValueColumn].ToString())
                {
                    objListBox.Items[index].Selected = true;
                }
            }
        }
    }

    // =============================================
    // GetSearchText
    // =============================================
    public static string[] GetSearchText(string SearchString)
    {
        var KeyWordToSearch = new System.Collections.Generic.List<string> { "" };

        if (SearchString.Trim() == "")
            return KeyWordToSearch.ToArray();

        SearchString = SearchString.Trim();

        if (SearchString.Contains(" "))
        {
            KeyWordToSearch[0] = SearchString;

            string[] KeyWords = SearchString.Split(' ');
            string tempText = "";

            foreach (string kw in KeyWords)
            {
                if (kw.Length > 3)
                {
                    KeyWordToSearch.Add(kw);
                    tempText += " " + kw;
                }
            }

            if (tempText.Trim() != "")
            {
                // Replace spaces with the character-class pattern
                KeyWordToSearch.Add(tempText.Trim().Replace(" ", "[-.,?;''\"``~]"));
            }
        }
        else
        {
            KeyWordToSearch[0] = SearchString;
        }

        // Remove trailing empty entry if present
        while (KeyWordToSearch.Count > 0 &&
               KeyWordToSearch[KeyWordToSearch.Count - 1] == "")
            KeyWordToSearch.RemoveAt(KeyWordToSearch.Count - 1);

        return KeyWordToSearch.ToArray();
    }

    // =============================================
    // GetConditionFor
    // =============================================
    public static string GetConditionFor(string[] strKeyWords, string strColumn)
    {
        string strConditions = "";

        foreach (string kw in strKeyWords)
            strConditions += strColumn + " like '" + kw + "' or ";

        int lastOr = strConditions.LastIndexOf(" or ");
        return lastOr >= 0 ? strConditions.Substring(0, lastOr) : strConditions;
    }

    // =============================================
    // GeneratePassword
    // =============================================
    public static string GeneratePassword()
    {
        clsPasswordGenerator KeyGen = new clsPasswordGenerator();
        KeyGen.KeyLetters = "abcdefghijklmnopqrstuvwxyz";
        KeyGen.KeyNumbers = "0123456789";
        KeyGen.KeyChars   = 8;
        return KeyGen.Generate();
    }

    // =============================================
    // GenerateHash  (MD5, lowercase hex)
    // =============================================
    public static string GenerateHash(string SourceText)
    {
        byte[] byteSourceText = Encoding.Default.GetBytes(SourceText);

        using (MD5 md5 = new MD5CryptoServiceProvider())
        {
            byte[] byteHash = md5.ComputeHash(byteSourceText);

            StringBuilder sb = new StringBuilder(32);
            foreach (byte b in byteHash)
            {
                if (b < 16) sb.Append("0");
                sb.Append(Convert.ToString(b, 16));
            }
            return sb.ToString();
        }
    }

    // =============================================
    // FormatDKKCur
    // =============================================
    public static string FormatDKKCur(double value)
    {
        return value.ToString("F2", CultureInfo.CreateSpecificCulture("da-DK"));
    }
}
