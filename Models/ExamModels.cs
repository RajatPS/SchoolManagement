namespace SchoolManagement.Models;

public class AdmissionExam
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public string ClassName { get; set; } = "";
    public DateTime ExamDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal TotalMarks { get; set; }
    public string PassingMethod { get; set; } = "MinimumPercentage"; // TopN, TopPercentage, MinimumPlusSeats
    public decimal PassingValue { get; set; }
    public int AvailableSeats { get; set; }
    public DateTime RegistrationStart { get; set; }
    public DateTime RegistrationEnd { get; set; }
    public DateTime? ResultDeclarationDatetime { get; set; }
    public bool AllowLateEntry { get; set; }
    public int LateEntryWindowMinutes { get; set; }
    public DateTime? AnswerKeyReleaseDatetime { get; set; }
    public string? QuestionPaperPath { get; set; }
    public string Status { get; set; } = "Active";
}

public class ExamApplication
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int ExamId { get; set; }
    public string ApplicationNumber { get; set; } = "";
    public string Status { get; set; } = "Registered";
    public DateTime CreatedAt { get; set; }

    // Navigation properties (mapped in UI logic)
    public string? StudentName { get; set; }
    public string? ExamName { get; set; }
}

public class ExamAttempt
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public DateTime? SubmissionTime { get; set; }
    public string AttemptStatus { get; set; } = "Pending";
    public decimal? MarksObtained { get; set; }
    public decimal? Percentage { get; set; }
    public int? ExamRank { get; set; }
}

public class AdmissionOffer
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public DateTime OfferDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string Status { get; set; } = "Offered";
    public DateTime? AcceptedDate { get; set; }
    public DateTime? DeclinedDate { get; set; }
    public DateTime? WithdrawalDate { get; set; }
    public string? Reason { get; set; }
}

public class ExamResultViewModel
{
    public int Rank { get; set; }
    public int ApplicationId { get; set; }
    public int? AdmissionApplicationId { get; set; }
    public string StudentName { get; set; } = "";
    public string ApplicationNumber { get; set; } = "";
    public string? AdmissionNumber { get; set; }
    public string ClassName { get; set; } = "";
    public decimal? MarksObtained { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal? Percentage { get; set; }
    public string ResultStatus { get; set; } = ""; // Qualified / Not Qualified
    public string AdmissionStatus { get; set; } = "";
    public bool IsAdmitted => !string.IsNullOrEmpty(AdmissionNumber);
}

public class ExamRegistrationViewModel
{
    public int ExamId { get; set; }
    public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string ClassName { get; set; } = "";
}

public class ExamQuestion
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public string QuestionText { get; set; } = "";
    public string QuestionType { get; set; } = "SingleMCQ";
    public string OptionA { get; set; } = "";
    public string OptionB { get; set; } = "";
    public string OptionC { get; set; } = "";
    public string OptionD { get; set; } = "";
    public string CorrectOption { get; set; } = ""; // A, B, C, D
    public decimal Marks { get; set; } = 1.0m;
    public string? Difficulty { get; set; }
    public int OrderIndex { get; set; }
}

public class ExamStudentAnswer
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public int QuestionId { get; set; }
    public string SelectedOption { get; set; } = "";
    public bool IsCorrect { get; set; }
    public decimal MarksAwarded { get; set; }
}
