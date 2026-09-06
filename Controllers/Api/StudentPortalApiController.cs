using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/student-portal")]
[Authorize(Roles = "Student")]
public class StudentPortalApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<StudentDetails>> GetProfile()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found." });
        }

        var details = await repository.GetStudentAsync(student.Id);
        return Ok(details ?? student);
    }

    [HttpGet("fees")]
    public async Task<IActionResult> GetFees()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found." });
        }

        var schedule = await repository.GetStudentFeeScheduleSummaryAsync(student.Id);
        if (schedule == null)
        {
            return NotFound(new { message = "Student fee record not found." });
        }

        return Ok(schedule);
    }

    [HttpGet("exams")]
    public async Task<ActionResult<List<StudentExamResultViewModel>>> GetExams()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null)
        {
            return NotFound(new { message = "Student profile not found." });
        }

        var results = await repository.GetStudentExamResultsAsync(student.Id);
        return Ok(results);
    }
}
