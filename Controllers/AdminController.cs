using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff")]
[Route("Admin")]
public class AdminController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await repository.GetDashboardAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("admissions-status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdmissionsStatus(bool isOpen)
    {
        await repository.SetAdmissionsOpenAsync(isOpen);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("Staff")]
    public async Task<IActionResult> StaffList()
    {
        return View(await repository.GetStaffListAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Staff/Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStaff(string username, string password, string fullName, string email)
    {
        await repository.CreateStaffAsync(username, password, fullName, email);
        return RedirectToAction(nameof(StaffList));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Staff/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStaff(int id)
    {
        await repository.DeleteStaffAsync(id);
        return RedirectToAction(nameof(StaffList));
    }
}
