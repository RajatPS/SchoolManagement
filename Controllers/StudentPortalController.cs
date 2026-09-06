using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Student")]
[Route("StudentPortal")]
public class StudentPortalController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound("Student profile not found.");

        ViewBag.CanTakeEntranceExam = false;
        return View(student);
    }

    [HttpGet("Attendance")]
    public async Task<IActionResult> Attendance(int? year, int? month, string? monthSelector)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound("Student profile not found.");

        int y = year ?? DateTime.Today.Year;
        int m = month ?? DateTime.Today.Month;

        if (!string.IsNullOrEmpty(monthSelector))
        {
            if (DateTime.TryParseExact(monthSelector + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var parsed))
            {
                y = parsed.Year;
                m = parsed.Month;
            }
        }

        var overview = await repository.GetStudentYearlyAttendanceOverviewAsync(student.Id);
        overview.SelectedYear = y;
        overview.SelectedMonth = m;

        // Find selected month's summary
        var selMonth = overview.AllMonths.FirstOrDefault(x => x.Year == y && x.Month == m);
        if (selMonth != null)
        {
            overview.CurrentMonth = selMonth;
        }
        else
        {
            overview.CurrentMonth = new StudentMonthAttendanceSummary
            {
                Year = y,
                Month = m,
                MonthName = new DateTime(y, m, 1).ToString("MMMM yyyy")
            };
        }

        ViewBag.Year = y;
        ViewBag.Month = m;
        ViewBag.MonthName = new DateTime(y, m, 1).ToString("MMMM yyyy");

        return View(overview);
    }

    [HttpGet("Fees")]
    public async Task<IActionResult> Fees()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound("Student profile not found.");

        var schedule = await repository.GetStudentFeeScheduleSummaryAsync(student.Id);
        return View(schedule);
    }

    [HttpGet("Exams")]
    public IActionResult MyExams()
    {
        TempData["InfoMessage"] = "Entrance examinations are for prospective applicants during the admission process. Your enrollment is already active.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Exams/{examId}/Result")]
    public IActionResult ExamResult(int examId)
    {
        TempData["InfoMessage"] = "Entrance examinations are for prospective applicants during the admission process.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Exams/{examId}/Take")]
    public IActionResult TakeExam(int examId)
    {
        TempData["InfoMessage"] = "Entrance examinations are for prospective applicants during the admission process.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Exams/{examId}/Take")]
    [ValidateAntiForgeryToken]
    public IActionResult TakeExam(int examId, IFormCollection form)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Exams/{examId}/ReviewAnswers")]
    public IActionResult ReviewAnswers(int examId)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("MarkSheets")]
    public async Task<IActionResult> MarkSheets()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound("Student profile not found.");

        var markSheets = await repository.GetMarkSheetsByStudentIdAsync(student.Id, publishedOnly: true);
        ViewBag.Student = student;
        return View(markSheets);
    }

    [HttpGet("MarkSheets/{id:int}")]
    public async Task<IActionResult> MarkSheetDetails(int id)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound("Student profile not found.");

        var markSheet = await repository.GetMarkSheetByIdAsync(id);
        if (markSheet == null || markSheet.Header.StudentId != student.Id || markSheet.Header.Status != "Published")
        {
            TempData["InfoMessage"] = "Mark sheet is not available or not yet published.";
            return RedirectToAction(nameof(MarkSheets));
        }

        return View(markSheet);
    }
}
