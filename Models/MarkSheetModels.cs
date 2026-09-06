namespace SchoolManagement.Models;

public sealed class AcademicSessionItem
{
    public int Id { get; set; }
    public string SessionName { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsActive { get; set; }
}

public sealed class ExaminationItem
{
    public int Id { get; set; }
    public string AcademicSession { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string ExamType { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
}

public sealed class SubjectItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public sealed class ClassSubjectItem
{
    public int Id { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string SubjectCode { get; set; } = string.Empty;
    public decimal FullMarks { get; set; } = 100m;
    public decimal PassMarks { get; set; } = 33m;
    public bool IsCompulsory { get; set; } = true;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class GradeScaleItem
{
    public int Id { get; set; }
    public string Grade { get; set; } = string.Empty;
    public decimal MinPercentage { get; set; }
    public decimal MaxPercentage { get; set; }
    public decimal GradePoint { get; set; }
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class MarkSheetListItem
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string AdmissionNumber { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string AcademicSession { get; set; } = string.Empty;
    public int ExaminationId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public string ExamCode { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public decimal TotalFullMarks { get; set; }
    public decimal TotalObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public string Grade { get; set; } = string.Empty;
    public string ResultStatus { get; set; } = "Passed"; // Passed, Failed, Needs Improvement
    public string Status { get; set; } = "Draft"; // Draft, Published
    public string? Remarks { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class MarkSheetDetailItem
{
    public int Id { get; set; }
    public int MarkSheetId { get; set; }
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string SubjectCode { get; set; } = string.Empty;
    public decimal FullMarks { get; set; }
    public decimal PassMarks { get; set; }
    public decimal ObtainedMarks { get; set; }
    public string Grade { get; set; } = string.Empty;
    public decimal GradePoint { get; set; }
    public bool IsPassed { get; set; }
    public string? Remarks { get; set; }
}

public sealed class MarkSheetFullViewModel
{
    public MarkSheetListItem Header { get; set; } = new();
    public List<MarkSheetDetailItem> Details { get; set; } = [];
    public StudentDetails? Student { get; set; }
    public List<GradeScaleItem> GradeScales { get; set; } = [];
}

public sealed class MarkSheetIndexViewModel
{
    public string SelectedSession { get; set; } = string.Empty;
    public int? SelectedExamId { get; set; }
    public string SelectedClass { get; set; } = string.Empty;
    public string SelectedSection { get; set; } = string.Empty;
    public string SelectedStatus { get; set; } = string.Empty;
    public string SearchTerm { get; set; } = string.Empty;

    public List<AcademicSessionItem> Sessions { get; set; } = [];
    public List<ExaminationItem> Exams { get; set; } = [];
    public List<string> Classes { get; set; } = [];
    public List<string> Sections { get; set; } = [];

    public List<MarkSheetListItem> MarkSheets { get; set; } = [];
}

public sealed class MarkEntryRosterStudent
{
    public int StudentId { get; set; }
    public string AdmissionNumber { get; set; } = string.Empty;
    public string RollNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int? ExistingMarkSheetId { get; set; }
    public string ExistingStatus { get; set; } = "Draft";
    public string? ExistingRemarks { get; set; }
    public decimal? TotalObtained { get; set; }
    public decimal? Percentage { get; set; }
    public string? Grade { get; set; }
    public string? ResultStatus { get; set; }
    public Dictionary<int, decimal?> SubjectMarks { get; set; } = [];
}

public sealed class MarkEntryPageViewModel
{
    public string SelectedSession { get; set; } = string.Empty;
    public int SelectedExamId { get; set; }
    public string SelectedClass { get; set; } = string.Empty;
    public string SelectedSection { get; set; } = string.Empty;

    public List<AcademicSessionItem> Sessions { get; set; } = [];
    public List<ExaminationItem> Exams { get; set; } = [];
    public List<ClassSubjectItem> ClassSubjects { get; set; } = [];
    public List<MarkEntryRosterStudent> Students { get; set; } = [];
    public List<GradeScaleItem> GradeScales { get; set; } = [];
}

public sealed class SaveMarksSubmissionModel
{
    public string AcademicSession { get; set; } = string.Empty;
    public int ExaminationId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public bool PublishAll { get; set; }
    public List<StudentMarkRowInput> Students { get; set; } = [];
}

public sealed class StudentMarkRowInput
{
    public int StudentId { get; set; }
    public string? Remarks { get; set; }
    public string Status { get; set; } = "Draft"; // Draft or Published
    public List<SubjectMarkInput> Marks { get; set; } = [];
}

public sealed class SubjectMarkInput
{
    public int SubjectId { get; set; }
    public decimal FullMarks { get; set; } = 100m;
    public decimal PassMarks { get; set; } = 33m;
    public decimal? ObtainedMarks { get; set; }
    public string? Remarks { get; set; }
}
