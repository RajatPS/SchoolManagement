using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin,Staff")]
public class DashboardApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdminDashboard>> GetDashboard()
    {
        var dashboard = await repository.GetDashboardAsync();
        return Ok(dashboard);
    }

    [HttpPost("admissions-status")]
    public async Task<IActionResult> SetAdmissionsStatus([FromBody] AdmissionsStatusRequest request)
    {
        await repository.SetAdmissionsOpenAsync(request.IsOpen, request.Deadline);
        var updated = await repository.GetDashboardAsync();
        return Ok(new
        {
            message = "Admissions status updated successfully.",
            admissionsOpen = updated.AdmissionsOpen,
            admissionDeadline = updated.AdmissionDeadline
        });
    }
}

public class AdmissionsStatusRequest
{
    public bool IsOpen { get; set; }
    public DateTime? Deadline { get; set; }
}
