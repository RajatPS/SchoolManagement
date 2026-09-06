using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/admissions")]
[Authorize(Roles = "Admin,Staff")]
public class AdmissionsApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AdmissionApplication>>> GetApplications()
    {
        var applications = await repository.GetAdmissionApplicationsAsync();
        return Ok(applications);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdmissionApplication>> GetApplication(int id)
    {
        var app = await repository.GetAdmissionApplicationByIdAsync(id);
        if (app == null)
        {
            return NotFound(new { message = $"Admission application with ID {id} not found." });
        }
        return Ok(app);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] AdmissionStatusUpdateRequest request)
    {
        var app = await repository.GetAdmissionApplicationByIdAsync(id);
        if (app == null)
        {
            return NotFound(new { message = $"Admission application with ID {id} not found." });
        }

        await repository.UpdateAdmissionApplicationStatusAsync(id, request.Status, request.ExamEligibilityStatus);
        return Ok(new
        {
            message = "Admission status updated successfully.",
            id,
            status = request.Status,
            examEligibilityStatus = request.ExamEligibilityStatus
        });
    }
}

public class AdmissionStatusUpdateRequest
{
    public string Status { get; set; } = "Submitted";
    public string ExamEligibilityStatus { get; set; } = "Eligible";
}
