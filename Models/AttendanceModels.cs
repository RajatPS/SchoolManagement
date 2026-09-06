using System;
using System.Collections.Generic;
using System.Linq;

namespace SchoolManagement.Models;

public class AttendanceRosterItem
{
    public int StudentId { get; set; }
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string Section { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public string Status { get; set; } = "Present"; // Present, Absent, Leave
    public string? Remarks { get; set; }
}

public class ClassAttendanceSubmission
{
    public string ClassName { get; set; } = "";
    public string Section { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public List<StudentAttendanceInput> Records { get; set; } = [];
}

public class StudentAttendanceInput
{
    public int StudentId { get; set; }
    public string Status { get; set; } = "Present";
    public string? Remarks { get; set; }
}

public class StudentAttendanceSummary
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string AdmissionNumber { get; set; } = "";
    public int TotalDays { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int LeaveDays { get; set; }
    public double AttendancePercentage => TotalDays > 0 ? Math.Round((double)PresentDays / TotalDays * 100, 1) : 100.0;
    public List<StudentDailyAttendanceRecord> RecentHistory { get; set; } = [];
}

public class StudentDailyAttendanceRecord
{
    public DateTime Date { get; set; }
    public string Status { get; set; } = "Present";
    public string? Remarks { get; set; }
    public string? RecordedBy { get; set; }
}

public class StudentMonthAttendanceSummary
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = "";
    public int TotalDays { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int LeaveDays { get; set; }
    public double AttendancePercentage => TotalDays > 0 ? Math.Round((double)PresentDays / TotalDays * 100, 1) : 100.0;
    public List<StudentDailyAttendanceRecord> DailyRecords { get; set; } = [];
}

public class StudentYearlyAttendanceOverview
{
    public string AcademicSession { get; set; } = "2026-27";
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string AdmissionNumber { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string Section { get; set; } = "";
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public StudentMonthAttendanceSummary CurrentMonth { get; set; } = new();
    public List<StudentMonthAttendanceSummary> AllMonths { get; set; } = [];
    public int OverallTotalDays => AllMonths.Sum(m => m.TotalDays);
    public int OverallPresentDays => AllMonths.Sum(m => m.PresentDays);
    public int OverallAbsentDays => AllMonths.Sum(m => m.AbsentDays);
    public int OverallLeaveDays => AllMonths.Sum(m => m.LeaveDays);
    public double OverallAttendancePercentage => OverallTotalDays > 0 ? Math.Round((double)OverallPresentDays / OverallTotalDays * 100, 1) : 100.0;
}

public class ClassMonthlyAttendanceGrid
{
    public string ClassName { get; set; } = "Class 1";
    public string Section { get; set; } = "A";
    public string AcademicSession { get; set; } = "2026-27";
    public int Year { get; set; } = DateTime.Today.Year;
    public int Month { get; set; } = DateTime.Today.Month;
    public string MonthName => new DateTime(Year, Month, 1).ToString("MMMM yyyy");
    public int DaysInMonth => DateTime.DaysInMonth(Year, Month);
    public List<StudentMonthlyGridRow> Students { get; set; } = [];
}

public class StudentMonthlyGridRow
{
    public int StudentId { get; set; }
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string RollNumber { get; set; } = "";
    public Dictionary<int, string> DailyStatuses { get; set; } = new(); // Day number (1..31) -> "Present", "Absent", "Leave", ""
    public int TotalPresent => DailyStatuses.Values.Count(s => s == "Present");
    public int TotalAbsent => DailyStatuses.Values.Count(s => s == "Absent");
    public int TotalLeave => DailyStatuses.Values.Count(s => s == "Leave");
    public int TotalMarkedDays => TotalPresent + TotalAbsent + TotalLeave;
    public double AttendancePercentage => TotalMarkedDays > 0 ? Math.Round((double)TotalPresent / TotalMarkedDays * 100, 1) : 100.0;
}

public class MonthlyAttendanceUploadRow
{
    public int LineNumber { get; set; }
    public string AdmissionNumber { get; set; } = "";
    public DateTime Date { get; set; }
    public string Status { get; set; } = "Present";
    public string? Remarks { get; set; }
}

public class MonthlyAttendanceImportResult
{
    public int SuccessCount { get; set; }
    public int UpdatedCount { get; set; }
    public int ErrorCount { get; set; }
    public List<string> Errors { get; set; } = [];
}

public class MonthlyGridSaveRequest
{
    public string ClassName { get; set; } = "Class 1";
    public string Section { get; set; } = "A";
    public string AcademicSession { get; set; } = "2026-27";
    public int Year { get; set; } = DateTime.Today.Year;
    public int Month { get; set; } = DateTime.Today.Month;
    public List<StudentDayAttendanceUpdate> Updates { get; set; } = [];
}

public class StudentDayAttendanceUpdate
{
    public int StudentId { get; set; }
    public int Day { get; set; }
    public string Status { get; set; } = "Present";
}

