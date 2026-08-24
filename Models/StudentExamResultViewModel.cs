namespace SchoolManagement.Models;

public class StudentExamResultViewModel
{
    public int ExamId { get; set; }
    public int ApplicationId { get; set; }
    public string ExamName { get; set; } = "";
    public string ApplicationNumber { get; set; } = "";
    public DateTime ExamDate { get; set; }
    public DateTime? ResultDeclarationDatetime { get; set; }
    public decimal? MarksObtained { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal? Percentage { get; set; }
    public int Rank { get; set; }
    public string ResultStatus { get; set; } = "";
    public string AdmissionStatus { get; set; } = "";
    
    // Core logic property
    public bool IsResultPublished => ResultDeclarationDatetime.HasValue && ResultDeclarationDatetime.Value <= DateTime.Now;
}
