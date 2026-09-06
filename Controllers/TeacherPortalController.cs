using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Teacher")]
[Route("Teacher")]
public class TeacherPortalController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Dashboard")]
    public async Task<IActionResult> Index()
    {
        var dashboard = await repository.GetDashboardAsync();
        var notices = await repository.GetNoticesAsync("Teachers");
        ViewBag.Notices = notices;
        return View(dashboard);
    }

    [HttpGet("Students")]
    public async Task<IActionResult> Students(string? search, string? className, string? section)
    {
        var students = await repository.GetStudentsAsync(search, className, section, null);
        return View("~/Views/Student/Index.cshtml", students);
    }

    [HttpGet("Attendance")]
    public IActionResult Attendance()
    {
        return View();
    }

    [HttpGet("Salary")]
    public async Task<IActionResult> Salary()
    {
        string username = User.Identity?.Name ?? "";
        var teachers = await repository.GetTeachersAsync(null);
        var teacher = teachers.FirstOrDefault(t =>
            t.EmployeeId.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.Email.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.FullName.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.FullName.StartsWith(username, StringComparison.OrdinalIgnoreCase) ||
            username.StartsWith(t.FullName.Split(' ')[0], StringComparison.OrdinalIgnoreCase));

        if (teacher == null)
        {
            teacher = teachers.FirstOrDefault();
        }

        if (teacher == null)
        {
            return NotFound("Teacher profile not found.");
        }

        var history = await repository.GetEmployeeSalaryHistoryAsync("Teacher", teacher.Id);
        var allList = await repository.GetEmployeePayrollListAsync("Teacher", null, teacher.FullName);
        var current = allList.FirstOrDefault(i => i.EmployeeId == teacher.Id);

        ViewBag.Teacher = teacher;
        ViewBag.CurrentCycle = current;
        return View(history);
    }
}
