using System;
using System.Collections;
using System.Data;

// Committee master (table master_Committee): Management, Education, ...
public class clsCommittee : cls_Database
{
    public string CommitteeID { get; set; }
    public string CompanyID { get; set; }
    public string CommitteeName { get; set; }
    public bool IsActive { get; set; }
    public string UserId { get; set; }

    public bool Load(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds,
                "SELECT CommitteeID, CommitteeName, IsActive FROM master_Committee WHERE CompanyID = @CompanyID ORDER BY CommitteeName",
                new Hashtable { { "@CompanyID", Number(CompanyID) } });
        }
        finally
        {
            CloseDatabase();
        }
    }

    /// <summary>Adds a committee (CommitteeID empty) or updates it. A name can be used only once.</summary>
    public bool Save()
    {
        string name = (CommitteeName ?? "").Trim();
        if (name.Length == 0)
        {
            ErrMessage = "Enter the committee name.";
            return false;
        }

        try
        {
            DataSet ds = new DataSet();
            const string sql = @"
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM master_Committee WHERE CompanyID = @CompanyID AND CommitteeName = @Name AND CommitteeID <> @ID)
    SELECT 'This committee name already exists.';
ELSE IF @ID = 0
BEGIN
    INSERT INTO master_Committee (CompanyID, CommitteeName, IsActive, CreatedBy) VALUES (@CompanyID, @Name, @IsActive, @User);
    SELECT '';
END
ELSE
BEGIN
    UPDATE master_Committee SET CommitteeName = @Name, IsActive = @IsActive, LastUpdateBy = @User, LastUpdateOn = GETDATE()
    WHERE CommitteeID = @ID AND CompanyID = @CompanyID;
    SELECT CASE WHEN @@ROWCOUNT = 0 THEN 'Committee not found.' ELSE '' END;
END";

            if (!GetDataSet(ref ds, sql, new Hashtable
                {
                    { "@ID", Number(CommitteeID) },
                    { "@CompanyID", Number(CompanyID) },
                    { "@Name", name },
                    { "@IsActive", IsActive },
                    { "@User", Number(UserId) }
                }))
                return false;

            ErrMessage = Convert.ToString(ds.Tables[0].Rows[0][0]);
            return ErrMessage.Length == 0;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool Delete()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("committee", CommitteeID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    private static int Number(string value)
    {
        int n;
        return int.TryParse(value, out n) ? n : 0;
    }
}
