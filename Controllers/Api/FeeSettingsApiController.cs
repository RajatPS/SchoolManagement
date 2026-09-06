using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api")]
public class FeeSettingsApiController(SchoolRepository repository) : ControllerBase
{
    // 1. Academic Session Endpoints
    [HttpGet("admin/academic-session")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetAcademicSession()
    {
        var session = await repository.GetAcademicSessionAsync();
        return Ok(new
        {
            startMonth = session.StartMonth,
            endMonth = session.EndMonth,
            year = session.Year,
            displayName = session.DisplayName,
            months = session.GetSessionMonths()
        });
    }

    [HttpPost("admin/academic-session")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveAcademicSession([FromBody] AcademicSessionSetting request)
    {
        if (request.StartMonth < 1 || request.StartMonth > 12 || request.EndMonth < 1 || request.EndMonth > 12)
        {
            return BadRequest(new { success = false, message = "Start Month and End Month must be between 1 and 12." });
        }

        int year = request.Year > 2000 ? request.Year : DateTime.Now.Year;
        await repository.SaveAcademicSessionAsync(request.StartMonth, request.EndMonth, year);

        var updated = await repository.GetAcademicSessionAsync();
        return Ok(new
        {
            success = true,
            message = "Academic session updated successfully.",
            session = updated
        });
    }

    // 2. Class Fee Structure Endpoints
    [HttpGet("admin/class-fees")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetClassFees()
    {
        var fees = await repository.GetClassFeeSettingsAsync();
        return Ok(fees);
    }

    [HttpGet("admin/class-fees/{className}")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetClassFee(string className)
    {
        var fee = await repository.GetClassFeeSettingAsync(className);
        if (fee == null) return NotFound(new { message = $"No fee configuration found for {className}" });
        return Ok(fee);
    }

    [HttpPost("admin/class-fees")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveClassFee([FromBody] ClassFeeSetting fee)
    {
        if (string.IsNullOrWhiteSpace(fee.ClassName))
        {
            return BadRequest(new { success = false, message = "Class name is required." });
        }

        await repository.SaveClassFeeSettingAsync(fee);
        return Ok(new { success = true, message = $"Fee structure for {fee.ClassName} saved successfully.", fee });
    }

    // 3. Student Fee Schedule for Admin/Staff inspection
    [HttpGet("students/{studentId:int}/fee-schedule")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetStudentFeeSchedule(int studentId)
    {
        var schedule = await repository.GetStudentFeeScheduleSummaryAsync(studentId);
        if (schedule == null) return NotFound(new { message = "Student not found." });
        return Ok(schedule);
    }
}
