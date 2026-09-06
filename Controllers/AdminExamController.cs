using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff")]
[Route("Admin/Exams")]
[Route("AdminExam")]
public class AdminExamController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var exams = await repository.GetExamsAsync();
        ViewBag.QuestionCounts = await repository.GetExamQuestionCountsAsync();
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

    [HttpPost("{id}/Admit/{appId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdmitApplicant(int id, int appId)
    {
        try
        {
            var admissionNumber = await repository.SelectAndAdmitApplicantAsync(appId);
            TempData["SuccessMessage"] = $"Applicant successfully enrolled with Admission Number: {admissionNumber}";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to admit applicant: {ex.Message}";
        }
        return RedirectToAction(nameof(Results), new { id });
    }

    // ─── Question Paper Management ──────────────────────────────────

    [HttpGet("{id}/Questions")]
    public async Task<IActionResult> Questions(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        var questions = await repository.GetExamQuestionsAsync(id);
        ViewBag.Exam = exam;
        return View(questions);
    }

    [HttpGet("{id}/Questions/Add")]
    public async Task<IActionResult> AddQuestion(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        var existingQuestions = await repository.GetExamQuestionsAsync(id);
        ViewBag.Exam = exam;
        return View(new ExamQuestion
        {
            ExamId = id,
            Marks = 1.0m,
            OrderIndex = existingQuestions.Count + 1
        });
    }

    [HttpPost("{id}/Questions/Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQuestion(int id, ExamQuestion question)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        question.ExamId = id;
        ModelState.Remove("QuestionType");
        if (!ModelState.IsValid) { ViewBag.Exam = exam; return View(question); }

        question.QuestionType = "SingleMCQ";
        await repository.CreateQuestionAsync(question);
        return RedirectToAction(nameof(Questions), new { id });
    }

    [HttpGet("{id}/Questions/{qid}/Edit")]
    public async Task<IActionResult> EditQuestion(int id, int qid)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        var question = await repository.GetQuestionByIdAsync(qid);
        if (question == null || question.ExamId != id) return NotFound();

        ViewBag.Exam = exam;
        return View(question);
    }

    [HttpPost("{id}/Questions/{qid}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditQuestion(int id, int qid, ExamQuestion question)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        question.Id = qid;
        question.ExamId = id;
        ModelState.Remove("QuestionType");
        if (!ModelState.IsValid) { ViewBag.Exam = exam; return View(question); }

        question.QuestionType = "SingleMCQ";
        await repository.UpdateQuestionAsync(question);
        return RedirectToAction(nameof(Questions), new { id });
    }

    [HttpPost("{id}/Questions/{qid}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(int id, int qid)
    {
        await repository.DeleteQuestionAsync(qid);
        return RedirectToAction(nameof(Questions), new { id });
    }

    [HttpPost("{id}/ToggleStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        // DB ENUM supports 'Active' and 'Inactive'. We use Inactive = Draft/Unpublished.
        string newStatus = exam.Status == "Active" ? "Inactive" : "Active";
        await repository.UpdateExamStatusAsync(id, newStatus);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id}/UploadPaper")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadQuestionPaper(int id, Microsoft.AspNetCore.Http.IFormFile file)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null) return NotFound();

        if (file != null && file.Length > 0)
        {
            var allowedExt = new[] { ".pdf", ".doc", ".docx" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExt.Contains(ext) || file.Length > 10 * 1024 * 1024)
            {
                TempData["Error"] = "Invalid file type or size. Only PDF/DOC files under 10MB are allowed.";
                return RedirectToAction(nameof(Questions), new { id });
            }

            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "exams");
            if (!Directory.Exists(uploadsDir)) Directory.CreateDirectory(uploadsDir);

            var fileName = $"paper_exam_{id}_{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsDir, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            await repository.UpdateExamQuestionPaperPathAsync(id, $"/uploads/exams/{fileName}");
            await repository.LogAuditAsync("UploadQuestionPaper", "AdmissionExam", id, $"Uploaded question paper document for exam {exam.Name}");
        }

        return RedirectToAction(nameof(Questions), new { id });
    }
}
