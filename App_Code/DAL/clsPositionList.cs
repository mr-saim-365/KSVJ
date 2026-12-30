using System;
using System.Collections;
using System.Data;

// Position List (table master_ElectionPosition): the position names reused every election year.
public class clsPositionList : cls_Database
{
    public bool Load(string companyId, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds,
                "SELECT PositionListID, PositionName, OrderID, Sits FROM master_ElectionPosition WHERE CompanyID = @CompanyID ORDER BY OrderID, PositionName",
                new Hashtable { { "@CompanyID", Number(companyId) } });
        }
        finally
        {
            CloseDatabase();
        }
    }

    /// <summary>Adds a name (id empty) or updates it. A name can be used only once.</summary>
    public bool Save(string id, string companyId, string name, int order, int sits, string userId)
    {
        try
        {
            DataSet ds = new DataSet();
            const string sql = @"
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM master_ElectionPosition WHERE CompanyID = @CompanyID AND PositionName = @Name AND PositionListID <> @ID)
    SELECT 'This position name is already in the list.';
ELSE IF @ID = 0
BEGIN
    INSERT INTO master_ElectionPosition (CompanyID, PositionName, OrderID, Sits, LastUpdateBy, LastUpdateOn) VALUES (@CompanyID, @Name, @Order, @Sits, @User, GETDATE());
    SELECT '';
END
ELSE
BEGIN
    DECLARE @Old NVARCHAR(150) = (SELECT PositionName FROM master_ElectionPosition WHERE PositionListID = @ID AND CompanyID = @CompanyID);
    IF @Old IS NULL
        SELECT 'Position not found.';
    ELSE
    BEGIN
        BEGIN TRAN;
        UPDATE master_ElectionPosition SET PositionName = @Name, OrderID = @Order, Sits = @Sits, LastUpdateBy = @User, LastUpdateOn = GETDATE()
        WHERE PositionListID = @ID AND CompanyID = @CompanyID;
        -- the new name and order also go to the positions of open years; closed years stay as they were
        UPDATE p SET PositionName = @Name, OrderID = @Order
        FROM tb_Election_Position p
        JOIN tb_Election_Years y ON y.ElectionYearID = p.ElectionYearID
        WHERE y.CompanyID = @CompanyID AND ISNULL(y.Active, 0) = 0 AND LTRIM(RTRIM(p.PositionName)) = @Old;
        COMMIT;
        SELECT '';
    END
END";

            if (!GetDataSet(ref ds, sql, new Hashtable
                {
                    { "@ID", Number(id) }, { "@CompanyID", Number(companyId) }, { "@Name", name },
                    { "@Order", order }, { "@Sits", sits }, { "@User", Number(userId) }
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

    public bool Delete(string id)
    {
        // the years keep their own copy of the name, so removing it here changes no election
        var bin = new clsRecycleBin();
        if (bin.Remove("positionname", id)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    /// <summary>Gives a year's position the order number of its name in the list.</summary>
    public bool SetOrder(string electionPositionId, int order)
    {
        try
        {
            return Execute("UPDATE tb_Election_Position SET OrderID = @Order WHERE ElectionPositionID = @ID",
                new Hashtable { { "@Order", order }, { "@ID", Number(electionPositionId) } });
        }
        finally
        {
            CloseDatabase();
        }
    }

    private static int Number(string value)
    {
        int n;
        return int.TryParse(value, out n) ? n : 0;
    }
}
