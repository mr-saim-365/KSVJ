using System.Data;

public class MemberPdfData
{
    // =========================
    // Personal Information
    // =========================


    public string MemberId { get; set; }
    public string MembershipNo { get; set; }
    public string MembershipDate { get; set; }
    public string PicPath { get; set; }
    public string MemberType { get; set; }
    public string MemberName { get; set; }
    public string FatherName { get; set; }

    public string CNIC { get; set; }
    public string CellNo { get; set; }
    public string DOB { get; set; }

    public string Gender { get; set; }
    public string Email { get; set; }
    public string BloodGroup { get; set; }

    public string Family { get; set; }
    public string MaritalStatus { get; set; }
    public string Status { get; set; }

    public string Country { get; set; }
    public string City { get; set; }
    public string Address { get; set; }


    // =========================
    // Other Information
    // =========================

    public DataTable Education { get; set; }
    public DataTable Professional { get; set; }
    public DataTable Wife { get; set; }
    public DataTable Children { get; set; }


    // =========================
    // Constructor
    // =========================

    public MemberPdfData()
    {
        Education = new DataTable();
        Professional = new DataTable();
        Wife = new DataTable();
        Children = new DataTable();
    }
}