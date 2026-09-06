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
    public int DueMonths { get; set; }
    public string Status { get; set; } = "Active";
    public bool UsesBus { get; set; }
    public decimal BusFee { get; set; }
    public bool UsesBoarding { get; set; }
    public decimal BoardingFee { get; set; }
    public decimal OtherFee { get; set; }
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
    public string MonthName { get; set; } = "";
    public int MonthIndex { get; set; }
    public decimal FeeAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string Status { get; set; } = "Pending";
    public string? ReceiptNumber { get; set; }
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
    public decimal Salary { get; set; } = 30000.00m;
    public string Status { get; set; } = "Active";
    public string Qualifications { get; set; } = "";
}

public sealed class StaffMember
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Department { get; set; } = "Administration";
    public string Designation { get; set; } = "Staff Member";
    public DateTime JoiningDate { get; set; }
    public decimal Salary { get; set; } = 20000.00m;
    public string Status { get; set; } = "Active";
}

public sealed class SalaryCycle
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeType { get; set; } = "Teacher"; // Teacher or Staff
    public string EmployeeName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime DueDate { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal Deductions { get; set; }
    public decimal Adjustments { get; set; }
    public decimal NetSalary { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount => Math.Max(0, NetSalary - PaidAmount);
    public string Status { get; set; } = "Due"; // Scheduled, Due, Paid, Failed, Cancelled, OnHold
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class SalaryPaymentRecord
{
    public int Id { get; set; }
    public int SalaryCycleId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeType { get; set; } = "Teacher";
    public string EmployeeName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string? TransactionReference { get; set; }
    public string PaymentStatus { get; set; } = "Paid";
    public DateTime PaymentDate { get; set; }
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
}

public sealed class EmployeeBankAccount
{
    public int Id { get; set; }
    public string EmployeeType { get; set; } = "Teacher"; // Teacher or Staff
    public int EmployeeId { get; set; }
    public string AccountHolderName { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string MaskedAccountNumber =>
        string.IsNullOrEmpty(AccountNumber) ? "" :
        AccountNumber.Length > 4 ? new string('X', Math.Max(0, AccountNumber.Length - 4)) + AccountNumber[^4..] :
        AccountNumber;
    public string IfscCode { get; set; } = "";
    public string BankName { get; set; } = "";
    public string AccountType { get; set; } = "Savings";
    public bool IsVerified { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class SaveBankAccountRequest
{
    public string EmployeeType { get; set; } = "Teacher";
    public int EmployeeId { get; set; }
    public string AccountHolderName { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string ConfirmAccountNumber { get; set; } = "";
    public string IfscCode { get; set; } = "";
    public string BankName { get; set; } = "";
    public string AccountType { get; set; } = "Savings";
}

public sealed class EmployeePayrollItem
{
    public int EmployeeId { get; set; }
    public string EmployeeType { get; set; } = "Teacher"; // Teacher or Staff
    public string FullName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public string DepartmentOrSubject { get; set; } = "";
    public DateTime JoiningDate { get; set; }
    public decimal Salary { get; set; }
    public string EmploymentStatus { get; set; } = "Active";
    public int CurrentCycleId { get; set; }
    public DateTime CurrentCycleStart { get; set; }
    public DateTime CurrentCycleEnd { get; set; }
    public DateTime DueDate { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal Deductions { get; set; }
    public decimal Adjustments { get; set; }
    public decimal NetSalary { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount => Math.Max(0, NetSalary - PaidAmount);
    public string Status { get; set; } = "Due"; // Due, Paid, Scheduled
    public bool IsPayable => EmploymentStatus == "Active" && Status == "Due" && DateTime.Today >= DueDate.Date && OutstandingAmount > 0;

    // Bank Account details
    public bool HasBankAccount { get; set; }
    public string? MaskedBankAccount { get; set; }
    public string? BankName { get; set; }
    public string? IfscCode { get; set; }
    public string? AccountHolderName { get; set; }
}

public sealed class PayrollSummary
{
    public int TeacherActiveCount { get; set; }
    public decimal TeacherSalaryDue { get; set; }
    public decimal TeacherSalaryPaid { get; set; }
    public int TeachersAwaitingPayment { get; set; }

    public int StaffActiveCount { get; set; }
    public decimal StaffSalaryDue { get; set; }
    public decimal StaffSalaryPaid { get; set; }
    public int StaffAwaitingPayment { get; set; }

    public decimal TotalSalaryDue { get; set; }
    public decimal TotalSalaryPaid { get; set; }
    public int TotalEmployeesDue { get; set; }
    public int TotalEmployeesPaid { get; set; }
}

public sealed class PaySalaryRequest
{
    public int SalaryCycleId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeType { get; set; } = "Teacher";
    public decimal Amount { get; set; }
    public decimal Deductions { get; set; }
    public decimal Adjustments { get; set; }
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
}

public sealed class BulkPaySalaryRequest
{
    public List<int> CycleIds { get; set; } = [];
    public string PaymentMethod { get; set; } = "Bank Transfer";
    public string? Notes { get; set; }
}

public sealed class BulkPayrollResult
{
    public int TotalProcessed { get; set; }
    public int TotalSuccess { get; set; }
    public int TotalFailed { get; set; }
    public decimal TotalAmountPaid { get; set; }
    public List<string> SuccessMessages { get; set; } = [];
    public List<string> ErrorMessages { get; set; } = [];
    public List<string> MissingBankEmployees { get; set; } = [];
}

public sealed class AdminDashboard
{
    public int TotalStudents { get; set; }
    public int TotalTeachers { get; set; }
    public int StudentsWithDue { get; set; }
    public decimal TotalDueAmount { get; set; }
    public decimal TotalExpectedFees { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal ThisMonthCollection { get; set; }
    public bool AdmissionsOpen { get; set; }
    public DateTime? AdmissionDeadline { get; set; }
    public int TotalAdmissionApplications { get; set; }
    public PayrollSummary Payroll { get; set; } = new();
    public List<EmployeePayrollItem> DueSalaries { get; set; } = [];
}

public class StaffUser { public int Id { get; set; } public string Username { get; set; } = ""; public string Role { get; set; } = ""; }

