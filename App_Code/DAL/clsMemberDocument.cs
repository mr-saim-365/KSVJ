using System;
using System.Collections;
using System.Data;

// Per-member document manager (CNIC copies, certificates, misc. attachments) -
// stores files under ~/Admin/Documents/MemberDocs/{MemberID}/ and tracks them
// in the EXISTING tb_member_doc table (244 legacy rows already in it - e.g.
// "Zaheer NIC"/"Zaheer NIC Back") rather than a new table, so member
// documents aren't split across two places. That table is shared by several
// attachment types (WifeID/ChildID/EducationSupportID/LoanID columns), all
// NULL for plain member-level docs, which is what this class writes.
//
// The key column is DocId. DocPath is kept relative to ~/Admin/Documents/ ("MemberDocs/2/2.jpg").
public class clsMemberDocument : cls_Database
{
    public int DocID { get; set; }
    public string MemberID { get; set; }
    public string CompanyID { get; set; }
    public string FileName { get; set; }   // maps to DocTitle
    public string FilePath { get; set; }   // maps to DocPath
    public string FileExt { get; set; }    // maps to FileExtenstion (sic - matches the table's own spelling)
    public int FileSizeKB { get; set; }    // not persisted - tb_member_doc has no size column; computed from disk by the caller
    public string UploadedBy { get; set; } // not persisted - tb_member_doc has no such column

    /// <summary>True when the document belongs to the given member (used so a member cannot delete / download another member's file).</summary>
    public bool IsOwnedBy(string memberId)
    {
        try
        {
            string sql = "SELECT COUNT(1) AS Cnt FROM tb_member_doc " +
                         "WHERE DocId = @DocID AND MemberID = @MemberID AND CompanyID = @CompanyID AND Del = '0'";

            var ht = new Hashtable
            {
                { "@DocID", DocID },
                { "@MemberID", memberId },
                { "@CompanyID", CompanyID }
            };

            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, sql, ht))
                return false;

            return ds.Tables.Count > 0 &&
                   ds.Tables[0].Rows.Count > 0 &&
                   Convert.ToInt32(ds.Tables[0].Rows[0]["Cnt"]) > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Loads DocTitle/DocPath/FileExtenstion for one document, scoped to CompanyID so a guessed DocID can't reach another company's file.</summary>
    public bool LoadDocumentByID()
    {
        try
        {
            string sql = "SELECT DocTitle, DocPath, FileExtenstion FROM tb_member_doc " +
                         "WHERE DocId = @DocID AND CompanyID = @CompanyID AND Del = '0'";

            var ht = new Hashtable
            {
                { "@DocID", DocID },
                { "@CompanyID", CompanyID }
            };

            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, sql, ht))
                return false;

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                ErrMessage = "Document not found.";
                return false;
            }

            DataRow row = ds.Tables[0].Rows[0];
            FileName = row["DocTitle"].ToString();
            FilePath = row["DocPath"].ToString();
            FileExt = row["FileExtenstion"].ToString();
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

    public bool LoadDocuments(ref DataSet ds)
    {
        try
        {
            string sql =
                "SELECT DocId, DocTitle, DocPath, FileExtenstion, UploadDate " +
                "FROM tb_member_doc " +
                "WHERE MemberID = @MemberID AND CompanyID = @CompanyID AND Del = '0' " +
                "ORDER BY UploadDate DESC";

            var ht = new Hashtable
            {
                { "@MemberID", MemberID },
                { "@CompanyID", CompanyID }
            };

            return GetDataSet(ref ds, sql, ht);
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

    /// <summary>Every path ever recorded for the member, deleted rows included: a file in the folder that is not in this list has no record.</summary>
    public bool LoadAllPaths(ref DataSet ds)
    {
        try
        {
            var ht = new Hashtable { { "@MemberID", MemberID } };
            return GetDataSet(ref ds, "SELECT DocPath FROM tb_member_doc WHERE MemberID = @MemberID", ht);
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

    /// <summary>
    /// Inserts the metadata row first (DocPath left blank) so the caller can
    /// name the physical file after the generated ID - avoids filename
    /// collisions without needing to invent its own unique-name scheme.
    /// </summary>
    public bool InsertDocument()
    {
        try
        {
            string sql =
                "INSERT INTO tb_member_doc " +
                "(MemberID, CompanyID, DocTitle, DocPath, FileExtenstion, UploadDate, Del) " +
                "VALUES " +
                "(@MemberID, @CompanyID, @DocTitle, '', @FileExtenstion, GETDATE(), '0'); " +
                "SELECT SCOPE_IDENTITY();";

            var ht = new Hashtable
            {
                { "@MemberID", MemberID },
                { "@CompanyID", CompanyID },
                { "@DocTitle", FileName },
                { "@FileExtenstion", FileExt }
            };

            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, sql, ht))
                return false;

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                ErrMessage = "Insert succeeded but no ID was returned.";
                return false;
            }

            DocID = Convert.ToInt32(ds.Tables[0].Rows[0][0]);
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

    public bool UpdateDocumentPath()
    {
        try
        {
            string sql = "UPDATE tb_member_doc SET DocPath = @DocPath WHERE DocId = @DocID";

            var ht = new Hashtable
            {
                { "@DocPath", FilePath },
                { "@DocID", DocID }
            };

            return Execute(sql, ht);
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

    /// <summary>Soft delete - same Del='0'/'1' convention as member/registration deletes elsewhere in this app.</summary>
    public bool DeleteDocument()
    {
        try
        {
            string sql = "UPDATE tb_member_doc SET Del = '1' WHERE DocId = @DocID AND CompanyID = @CompanyID";

            var ht = new Hashtable
            {
                { "@DocID", DocID },
                { "@CompanyID", CompanyID }
            };

            return Execute(sql, ht);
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
