using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff")]
[Route("Admin/Teachers")]
public class TeacherController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search) => View(await repository.GetTeachersAsync(search));

    [HttpGet("search")]
    public async Task<IActionResult> Search(string? search) => PartialView("_TeacherRows", await repository.GetTeachersAsync(search));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id) { var teacher=await repository.GetTeacherAsync(id); return teacher is null?NotFound():View(teacher); }

    [HttpGet("create")]
    public IActionResult Create() => View();

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Teacher teacher) { if(!ModelState.IsValid)return View(teacher); await repository.CreateTeacherAsync(teacher); return RedirectToAction(nameof(Index)); }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id) { var teacher=await repository.GetTeacherAsync(id); return teacher is null?NotFound():View(teacher); }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Teacher teacher) { if(id!=teacher.Id)return BadRequest(); if(!ModelState.IsValid)return View(teacher); await repository.UpdateTeacherAsync(teacher); return RedirectToAction(nameof(Details),new{id}); }

    [HttpPost("{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id) { await repository.DeleteTeacherAsync(id); return RedirectToAction(nameof(Index)); }
}
