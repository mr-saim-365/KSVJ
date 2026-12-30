using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsJobDoc : cls_Database
{
    public string DocId { get; set; }
    public string JobId { get; set; }
    public string VoucherType { get; set; }
    public string InvoiceId { get; set; }
    public string CreditNoteId { get; set; }
    public string VoucherId { get; set; }
    public string faDebitNoteId { get; set; }
    public string faCreditNoteId { get; set; }
    public string DocTitle { get; set; }
    public string DocPath { get; set; }
    public string FileExtenstion { get; set; }
    public string CountryId { get; set; }
    public string CompanyId { get; set; }
    public string TransDate { get; set; }
    public string UploadDate { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string ImageShowOnVoucher { get; set; }
    public string ColorID { get; set; }
    public string MainPic { get; set; }
    public string StyleMstID { get; set; }
    public string ProductPicID { get; set; }
    public string ProfilePhoto { get; set; }
    public string UserID { get; set; }

    public clsJobDoc() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    // Parses a display-format date string back to SQL format. Returns NULL literal if empty.
    private string ToSqlDate(string displayDate)
    {
        if (string.IsNullOrEmpty(displayDate))
            return "NULL";

        var fmt = new DateTimeFormatInfo
        {
            ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY,
            LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY
        };

        if (DateTime.TryParse(displayDate, fmt, DateTimeStyles.None, out DateTime parsed))
            return modGeneral.gFixQuotes(parsed.ToString(modGeneral.SQLLONGDATEFORMAT));

        return "NULL";
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec JobDoc_sel "
                          + " @DocId=" + modGeneral.gFixQuotes(DocId)
                          + " , @JobId=" + modGeneral.gFixQuotes(JobId)
                          + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                          + " , @InvoiceId=" + modGeneral.gFixQuotes(InvoiceId)
                          + " , @CreditNoteId=" + modGeneral.gFixQuotes(CreditNoteId)
                          + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                          + " , @faDebitNoteId=" + modGeneral.gFixQuotes(faDebitNoteId)
                          + " , @faCreditNoteId=" + modGeneral.gFixQuotes(faCreditNoteId)
                          + " , @CountryId=" + modGeneral.gFixQuotes(CountryId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            DocId = SafeStr(rs, "DocId");
            JobId = SafeStr(rs, "JobId");
            VoucherType = SafeStr(rs, "VoucherType");
            InvoiceId = SafeStr(rs, "InvoiceId");
            CreditNoteId = SafeStr(rs, "CreditNoteId");
            VoucherId = SafeStr(rs, "VoucherId");
            faDebitNoteId = SafeStr(rs, "faDebitNoteId");
            faCreditNoteId = SafeStr(rs, "faCreditNoteId");
            DocTitle = SafeStr(rs, "DocTitle");
            DocPath = SafeStr(rs, "DocPath");
            FileExtenstion = SafeStr(rs, "FileExtenstion");
            CountryId = SafeStr(rs, "CountryId");
            CompanyId = SafeStr(rs, "CompanyId");

            object rawTransDate = rs["TransDate"];
            if (rawTransDate != DBNull.Value && DateTime.TryParse(rawTransDate.ToString(), out DateTime parsedTrans))
                TransDate = parsedTrans.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            else
                TransDate = "";

            object rawUploadDate = rs["UploadDate"];
            if (rawUploadDate != DBNull.Value && DateTime.TryParse(rawUploadDate.ToString(), out DateTime parsedUpload))
                UploadDate = parsedUpload.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            else
                UploadDate = "";

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool LoadVoucherPrintImage(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec JobDoc_sel "
                        + " @VoucherID=" + modGeneral.gFixQuotes(VoucherId)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @ImageShowOnVoucher=" + modGeneral.gFixQuotes(ImageShowOnVoucher);

            return GetDataSet(ref rs, sSQL);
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

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec JobDoc_sel "
                        + " @DocId=" + modGeneral.gFixQuotes(DocId)
                        + ", @VoucherID=" + modGeneral.gFixQuotes(VoucherId)
                        + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + " , @JobId=" + modGeneral.gFixQuotes(JobId)
                        + " , @InvoiceId=" + modGeneral.gFixQuotes(InvoiceId);

            return GetDataSet(ref rs, sSQL);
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

    public bool LoadAllRecordsProductPic(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Category_Product_Pics_sel "
                        + " @ProductPicID=" + modGeneral.gFixQuotes(ProductPicID)
                        + ", @StyleMstID=" + modGeneral.gFixQuotes(StyleMstID)
                        + ", @ColorID=" + modGeneral.gFixQuotes(ColorID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @MainPic=" + modGeneral.gFixQuotes(MainPic);

            return GetDataSet(ref rs, sSQL);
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

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec JobDoc_ins"
                        + " @JobId =" + modGeneral.gFixQuotes(JobId)
                        + ", @VoucherID =" + modGeneral.gFixQuotes(VoucherId)
                        + ", @InvoiceId =" + modGeneral.gFixQuotes(InvoiceId)
                        + ", @DocTitle =" + modGeneral.gFixQuotes(DocTitle)
                        + ", @DocPath =" + modGeneral.gFixQuotes(DocPath)
                        + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @ShowOnVoucher =" + modGeneral.gFixQuotes(ImageShowOnVoucher)
                        + " ,@TransDate= " + ToSqlDate(TransDate)
                        + ", @UploadDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no ID was returned by the stored procedure.";
                return false;
            }

            CountryId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool UserPictures()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_mst_UpdateProfilePhoto "
                        + " @UserID =" + modGeneral.gFixQuotes(UserID)
                        + ", @ProfilePhoto =" + modGeneral.gFixQuotes(ProfilePhoto);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Update succeeded but no ID was returned by the stored procedure.";
                return false;
            }

            CountryId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertProductPic()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Category_Product_Pics_ins"
                        + " @StyleMstID =" + modGeneral.gFixQuotes(StyleMstID)
                        + ", @ColorID =" + modGeneral.gFixQuotes(ColorID)
                        + ", @DocTitle =" + modGeneral.gFixQuotes(DocTitle)
                        + ", @DocPath =" + modGeneral.gFixQuotes(DocPath)
                        + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @MainPic =" + modGeneral.gFixQuotes(MainPic)
                        + " ,@TransDate= " + ToSqlDate(TransDate)
                        + ", @UploadDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no ID was returned by the stored procedure.";
                return false;
            }

            CountryId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec JobDoc_upd"
                        + " @DocId =" + modGeneral.gFixQuotes(DocId)
                        + ", @JobId =" + modGeneral.gFixQuotes(JobId)
                        + ", @VoucherType =" + modGeneral.gFixQuotes(VoucherType)
                        + ", @InvoiceId =" + modGeneral.gFixQuotes(InvoiceId)
                        + ", @CreditNoteId =" + modGeneral.gFixQuotes(CreditNoteId)
                        + ", @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + ", @faDebitNoteId =" + modGeneral.gFixQuotes(faDebitNoteId)
                        + ", @faCreditNoteId =" + modGeneral.gFixQuotes(faCreditNoteId)
                        + ", @DocTitle =" + modGeneral.gFixQuotes(DocTitle)
                        + ", @DocPath =" + modGeneral.gFixQuotes(DocPath)
                        + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@TransDate= " + ToSqlDate(TransDate)
                        + ", @UploadDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool Delete()
    {
        try
        {
            string sSQL = "exec JobDoc_del"
                        + "  @DocId =" + modGeneral.gFixQuotes(DocId)
                        + "  ,@companyID =" + modGeneral.gFixQuotes(CompanyId);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for DocId " + DocId + ".";

            return rtn;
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

    public bool DeleteProductPic()
    {
        try
        {
            string sSQL = "exec Category_Product_Pics_del"
                        + "  @ProductPicID =" + modGeneral.gFixQuotes(ProductPicID)
                        + "  ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for ProductPicID " + ProductPicID + ".";

            return rtn;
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
}