using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Models;
using SchoolManagement.Data;
using System.Diagnostics;

namespace SchoolManagement.Controllers;

public partial class HomeController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Home")]
    [HttpGet("Home/Index")]
    public IActionResult Index() => View();

    [HttpGet("About")]
    [HttpGet("Home/About")]
    [HttpGet("OurSchool")]
    public IActionResult About() => View();

    [HttpGet("Gallery")]
    [HttpGet("Home/Gallery")]
    public IActionResult Gallery() => View();

    [HttpGet("Teachers")]
    [HttpGet("Home/Teachers")]
    public async Task<IActionResult> Teachers() => View(await repository.GetTeachersAsync(null));

    [HttpGet("Home/Admissions")]
    [HttpGet("Home/Admission")]
    [HttpGet("Admissions")]
    [HttpGet("Admission")]
    public async Task<IActionResult> Admissions()
    {
        var dashboard = await repository.GetDashboardAsync();
        ViewBag.AdmissionsOpen = dashboard.AdmissionsOpen;
        ViewBag.AdmissionDeadline = dashboard.AdmissionDeadline;

        var model = new AdmissionApplicationModel();
        if (User?.Identity?.IsAuthenticated == true)
        {
            var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
            if (student != null)
            {
                model.FullName = student.FullName;
                model.Email = student.ParentEmail;
                model.GuardianPhone = student.ParentPhone;
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitAdmission(SchoolManagement.Models.AdmissionApplicationModel model)
    {
        var dashboard = await repository.GetDashboardAsync();
        if (!dashboard.AdmissionsOpen)
        {
            ModelState.AddModelError("", "Admissions are currently closed. New applications cannot be accepted at this time.");
            ViewBag.AdmissionsOpen = false;
            ViewBag.AdmissionDeadline = dashboard.AdmissionDeadline;
            return View("Admissions", model);
        }

        if (!ModelState.IsValid)
        {
            ViewBag.AdmissionsOpen = true;
            ViewBag.AdmissionDeadline = dashboard.AdmissionDeadline;
            return View("Admissions", model);
        }

        string? birthCertPath = null;
        string? aadhaarPath = null;
        string? marksheetPath = null;
        string? transferCertPath = null;

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "admissions");
        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

        var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };

        string? SaveFile(Microsoft.AspNetCore.Http.IFormFile? file, string prefix, out string? errorMsg)
        {
            errorMsg = null;
            if (file == null) return null;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext) || file.Length > 5 * 1024 * 1024)
            {
                errorMsg = $"Invalid file type or size for {prefix} (max 5MB). Allowed: pdf, jpg, png.";
                return null;
            }
            string safeName = prefix + "_" + Guid.NewGuid().ToString("N") + ext;
            var filePath = Path.Combine(uploadsFolder, safeName);
            using var stream = new FileStream(filePath, FileMode.Create);
            file.CopyTo(stream);
            return "/uploads/admissions/" + safeName;
        }

        birthCertPath = SaveFile(model.BirthCertificate, "birth", out var e1);
        if (e1 != null) { ModelState.AddModelError("BirthCertificate", e1); ViewBag.AdmissionsOpen = true; return View("Admissions", model); }

        aadhaarPath = SaveFile(model.AadhaarCard, "aadhaar", out var e2);
        if (e2 != null) { ModelState.AddModelError("AadhaarCard", e2); ViewBag.AdmissionsOpen = true; return View("Admissions", model); }

        marksheetPath = SaveFile(model.PreviousMarksheet, "marksheet", out var e3);
        if (e3 != null) { ModelState.AddModelError("PreviousMarksheet", e3); ViewBag.AdmissionsOpen = true; return View("Admissions", model); }

        transferCertPath = SaveFile(model.TransferCertificate, "tc", out var e4);
        if (e4 != null) { ModelState.AddModelError("TransferCertificate", e4); ViewBag.AdmissionsOpen = true; return View("Admissions", model); }

        try
        {
            var admNumber = await repository.SubmitAdmissionAsync(model, birthCertPath, aadhaarPath, marksheetPath, transferCertPath);
            ViewBag.AdmissionsOpen = true;
            ViewBag.Success = true;
            ViewBag.AdmissionNumber = admNumber;
            return View("Admissions");
        }
        catch (InvalidOperationException ex) when (ex.Message == "DUPLICATE_APPLICATION")
        {
            ModelState.AddModelError("", "An application for this student (same name, date of birth, and class) already exists. Please contact the school if you believe this is an error.");
            ViewBag.AdmissionsOpen = true;
            return View("Admissions", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> ExamRegistration()
    {
        var exams = await repository.GetExamsAsync();
        var openExams = exams.Where(e => e.Status == "Active" && e.RegistrationStart <= DateTime.Now && e.RegistrationEnd >= DateTime.Now).ToList();
        ViewBag.OpenExams = openExams;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExamRegistration(SchoolManagement.Models.ExamRegistrationViewModel model)
    {
        if (ModelState.IsValid)
        {
            string appNumber = await repository.RegisterForExamAsync(model.ExamId, model.FullName, model.DateOfBirth, model.ClassName);
            ViewBag.Success = true;
            ViewBag.AppNumber = appNumber;
        }

        var exams = await repository.GetExamsAsync();
        ViewBag.OpenExams = exams.Where(e => e.Status == "Active" && e.RegistrationStart <= DateTime.Now && e.RegistrationEnd >= DateTime.Now).ToList();
        return View(model);
    }

    [HttpGet("Fees")]
    [HttpGet("Home/Fees")]
    public IActionResult Fees() => View();

    [HttpGet("Exams")]
    [HttpGet("Home/Exams")]
    public IActionResult Exams() => View();

    [HttpGet("Contact")]
    [HttpGet("Home/Contact")]
    public IActionResult Contact() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(string name, string email, string message)
    {
        await repository.RecordContactMessageAsync(name, email, message);
        ViewBag.Success = true;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
