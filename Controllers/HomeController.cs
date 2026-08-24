using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Models;
using SchoolManagement.Data;
using System.Diagnostics;

namespace SchoolManagement.Controllers;

public partial class HomeController(SchoolRepository repository) : Controller
{
    public IActionResult Index() => View();
    public IActionResult About() => View();
    public IActionResult Gallery() => View();
    
    public async Task<IActionResult> Teachers() => View(await repository.GetTeachersAsync(null));
    
    public async Task<IActionResult> Admissions() 
    {
        var dashboard = await repository.GetDashboardAsync();
        ViewBag.AdmissionsOpen = dashboard.AdmissionsOpen;
        return View();
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitAdmission(string FullName, DateTime DateOfBirth, string Class)
    {
        var dashboard = await repository.GetDashboardAsync();
        if (!dashboard.AdmissionsOpen) return Forbid(); // Reject if closed!
        
        var admNumber = await repository.SubmitAdmissionAsync(FullName, DateOfBirth, Class);
        
        ViewBag.AdmissionsOpen = true;
        ViewBag.Success = true;
        ViewBag.AdmissionNumber = admNumber;
        return View("Admissions");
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

    public IActionResult Fees() => View();
    public IActionResult Exams() => View();
    
    [HttpGet]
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
