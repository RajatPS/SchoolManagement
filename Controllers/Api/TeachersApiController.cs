using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/teachers")]
[Authorize(Roles = "Admin,Staff")]
public class TeachersApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Teacher>>> GetTeachers([FromQuery] string? search)
    {
        var teachers = await repository.GetTeachersAsync(search);
        return Ok(teachers);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Teacher>> GetTeacher(int id)
    {
        var teacher = await repository.GetTeacherAsync(id);
        if (teacher == null)
        {
            return NotFound(new { message = $"Teacher with ID {id} not found." });
        }
        return Ok(teacher);
    }

    [HttpPost]
    public async Task<ActionResult<Teacher>> CreateTeacher([FromBody] Teacher teacher)
    {
        ModelState.Remove("EmployeeId");
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await repository.CreateTeacherAsync(teacher);
        return CreatedAtAction(nameof(GetTeacher), new { id = teacher.Id }, teacher);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTeacher(int id, [FromBody] Teacher teacher)
    {
        if (id != teacher.Id)
        {
            return BadRequest(new { message = "Teacher ID mismatch." });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existing = await repository.GetTeacherAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Teacher with ID {id} not found." });
        }

        await repository.UpdateTeacherAsync(teacher);
        return Ok(new { message = "Teacher updated successfully.", teacher });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTeacher(int id)
    {
        var existing = await repository.GetTeacherAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Teacher with ID {id} not found." });
        }

        await repository.DeleteTeacherAsync(id);
        return Ok(new { message = $"Teacher {id} deleted successfully." });
    }
}
