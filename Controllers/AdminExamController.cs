using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff")]
[Route("Admin/Exams")]
public class AdminExamController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var exams = await repository.GetExamsAsync();
        return View(exams);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new AdmissionExam { ExamDate = DateTime.Today, RegistrationStart = DateTime.Today, RegistrationEnd = DateTime.Today.AddDays(7) });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdmissionExam exam)
    {
        if (ModelState.IsValid)
        {
            await repository.CreateExamAsync(exam);
            return RedirectToAction(nameof(Index));
        }
        return View(exam);
    }

    [HttpGet("{id}/Results")]
    public async Task<IActionResult> Results(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        var results = await repository.GetExamResultsAsync(id);
        
        ViewBag.Exam = exam;
        
        // Compute summary statistics
        ViewBag.TotalRegistered = results.Count;
        ViewBag.TotalEvaluated = results.Count(r => r.MarksObtained.HasValue);
        ViewBag.Qualified = results.Count(r => r.ResultStatus == "Qualified");
        ViewBag.NotQualified = results.Count(r => r.ResultStatus == "NotQualified");
        ViewBag.AdmissionOffered = results.Count(r => r.ResultStatus == "AdmissionOffered" || r.AdmissionStatus == "Offered");
        ViewBag.Accepted = results.Count(r => r.AdmissionStatus == "Accepted");
        ViewBag.Declined = results.Count(r => r.AdmissionStatus == "Declined");
        ViewBag.Enrolled = results.Count(r => r.ResultStatus == "Enrolled");

        return View(results);
    }

    [HttpPost("{id}/Evaluate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Evaluate(int id)
    {
        await repository.EvaluateExamResultsAsync(id);
        return RedirectToAction(nameof(Results), new { id });
    }
}
