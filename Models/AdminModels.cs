namespace SchoolManagement.Models;

public class StudentListItem
{
    public int Id { get; set; }
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string Section { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public string ParentPhone { get; set; } = "";
    public string FeeStatus { get; set; } = "No dues";
    public decimal DueAmount { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class StudentDetails : StudentListItem
{
    public string ParentName { get; set; } = "";
    public string ParentEmail { get; set; } = "";
    public DateTime? DateOfBirth { get; set; }
    public List<StudentFeeItem> Fees { get; set; } = [];
}

public sealed class StudentFeeItem
{
    public int Id { get; set; }
    public DateTime FeeMonth { get; set; }
    public decimal FeeAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string Status { get; set; } = "Pending";
}

public sealed class Teacher
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public DateTime? JoiningDate { get; set; }
    public string Status { get; set; } = "Active";
    public string Qualifications { get; set; } = "";
}

public sealed class AdminDashboard
{
    public int TotalStudents { get; set; }
    public int TotalTeachers { get; set; }
    public int StudentsWithDue { get; set; }
    public decimal TotalDueAmount { get; set; }
    public decimal ThisMonthCollection { get; set; }
    public bool AdmissionsOpen { get; set; }
}

public class StaffUser { public int Id { get; set; } public string Username { get; set; } = ""; public string Role { get; set; } = ""; }
