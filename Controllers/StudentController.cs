using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff")]
[Route("Admin/Students")]
public class StudentController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? className, string? section, string? dueFilter) 
        => View(await repository.GetStudentsAsync(search, className, section, dueFilter));

    [HttpGet("search")]
    public async Task<IActionResult> Search(string? search, string? className, string? section, string? dueFilter) => PartialView("_StudentRows", await repository.GetStudentsAsync(search, className, section, dueFilter));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) { var student=await repository.GetStudentAsync(id); if(student is null)return NotFound(); student.Fees=await repository.GetStudentFeesAsync(id); return View(student); }

    [HttpGet("create")]
    public IActionResult Create() => View();

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentDetails student) { if(!ModelState.IsValid)return View(student); await repository.CreateStudentAsync(student); return RedirectToAction(nameof(Index)); }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id) { var student=await repository.GetStudentAsync(id); return student is null?NotFound():View(student); }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentDetails student) { if(id!=student.Id)return BadRequest(); if(!ModelState.IsValid)return View(student); await repository.UpdateStudentAsync(student); return RedirectToAction(nameof(Details),new{id}); }

    [HttpGet("{id:int}/fees")]
    public async Task<IActionResult> Fees(int id) { var student=await repository.GetStudentAsync(id); if(student is null)return NotFound(); student.Fees=await repository.GetStudentFeesAsync(id); return View(student); }

    [HttpPost("{id:int}/fees/pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayFee(int id, int feeId, decimal amount, string? paymentMethod, string? notes)
    {
        await repository.RecordFeePaymentAsync(feeId, amount, paymentMethod, notes);
        return RedirectToAction(nameof(Fees), new { id });
    }

    [HttpPost("{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id) { await repository.DeleteStudentAsync(id); return RedirectToAction(nameof(Index)); }
}
