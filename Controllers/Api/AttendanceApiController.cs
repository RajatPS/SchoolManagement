using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/attendance")]
public class AttendanceApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet("class")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> GetClassAttendance([FromQuery] string className, [FromQuery] string section, [FromQuery] DateTime? date)
    {
        if (string.IsNullOrWhiteSpace(className) || string.IsNullOrWhiteSpace(section))
        {
            return BadRequest(new { success = false, message = "ClassName and Section are required." });
        }

        DateTime attDate = date?.Date ?? DateTime.Today;
        var roster = await repository.GetClassAttendanceRosterAsync(className, section, attDate);
        return Ok(roster);
    }

    [HttpPost("class")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> SaveClassAttendance([FromBody] ClassAttendanceSubmission submission)
    {
        if (submission == null || string.IsNullOrWhiteSpace(submission.ClassName) || submission.Records == null || !submission.Records.Any())
        {
            return BadRequest(new { success = false, message = "Valid class attendance submission data is required." });
        }

        DateTime attDate = submission.Date.Date;
        string recordedBy = User.Identity?.Name ?? "Staff";

        var list = submission.Records.Select(r => (r.StudentId, r.Status, r.Remarks)).ToList();
        await repository.SaveClassAttendanceAsync(attDate, recordedBy, list);

        await repository.LogAuditAsync("RecordAttendance", "ClassAttendance", null, $"Recorded attendance for {submission.ClassName} - {submission.Section} on {attDate:yyyy-MM-dd} ({list.Count} students)");

        return Ok(new { success = true, message = $"Attendance for {submission.ClassName} ({submission.Section}) saved successfully.", count = list.Count });
    }

    [HttpGet("student")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyAttendance()
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return NotFound(new { message = "Student not found." });

        var summary = await repository.GetStudentAttendanceSummaryAsync(student.Id);
        return Ok(summary);
    }
}
