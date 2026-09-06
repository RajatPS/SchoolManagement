using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff,Teacher")]
[Route("Admin/Students")]
[Route("Student")]
[Route("Students")]
public class StudentController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? search, string? className, string? section, string? dueFilter)
    {
        ViewBag.IsFeeMode = !string.IsNullOrEmpty(dueFilter);
        return View(await repository.GetStudentsAsync(search, className, section, dueFilter));
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(string? search, string? className, string? section, string? dueFilter) => PartialView("_StudentRows", await repository.GetStudentsAsync(search, className, section, dueFilter));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) { var student=await repository.GetStudentAsync(id); if(student is null)return NotFound(); student.Fees=await repository.GetStudentFeesAsync(id); return View(student); }

    [HttpGet("create")]
    [Authorize(Roles = "Admin,Staff")]
    public IActionResult Create() => View();

    [HttpPost("create")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentDetails student) { if(!ModelState.IsValid)return View(student); await repository.CreateStudentAsync(student); return RedirectToAction(nameof(Index)); }

    [HttpGet("{id:int}/edit")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Edit(int id) { var student=await repository.GetStudentAsync(id); return student is null?NotFound():View(student); }

    [HttpPost("{id:int}/edit")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentDetails student) { if(id!=student.Id)return BadRequest(); if(!ModelState.IsValid)return View(student); await repository.UpdateStudentAsync(student); return RedirectToAction(nameof(Details),new{id}); }

    [HttpGet("{id:int}/fees")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Fees(int id) 
    { 
        var student = await repository.GetStudentAsync(id); 
        if (student is null) return NotFound(); 
        return View(student); 
    }

    [HttpPost("{id:int}/fees/pay")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayFee(int id, int feeId, decimal amount, string? paymentMethod, string? notes, DateTime? feeMonth)
    {
        await repository.RecordFeePaymentAsync(feeId, amount, paymentMethod, notes, id, null, feeMonth);
        return RedirectToAction(nameof(Fees), new { id });
    }

    [HttpPost("{id:int}/delete")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id) { await repository.DeleteStudentAsync(id); return RedirectToAction(nameof(Index)); }
}
