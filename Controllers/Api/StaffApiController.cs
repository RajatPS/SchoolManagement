using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/staff")]
public class StaffApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StaffMember>>> GetStaffMembers([FromQuery] string? search)
    {
        return Ok(await repository.GetStaffMembersAsync(search));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StaffMember>> GetStaffMember(int id)
    {
        var staff = await repository.GetStaffMemberAsync(id);
        if (staff == null) return NotFound(new { message = $"Staff member #{id} not found." });
        return Ok(staff);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateStaffMember([FromBody] StaffMember staff)
    {
        if (string.IsNullOrWhiteSpace(staff.FullName))
        {
            return BadRequest(new { message = "Full name is required." });
        }

        if (staff.JoiningDate == default)
        {
            staff.JoiningDate = DateTime.Today;
        }

        await repository.CreateStaffMemberAsync(staff);
        return CreatedAtAction(nameof(GetStaffMember), new { id = staff.Id }, staff);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStaffMember(int id, [FromBody] StaffMember staff)
    {
        if (id != staff.Id) return BadRequest(new { message = "ID mismatch." });
        var existing = await repository.GetStaffMemberAsync(id);
        if (existing == null) return NotFound(new { message = $"Staff member #{id} not found." });

        await repository.UpdateStaffMemberAsync(staff);
        return Ok(new { message = "Staff member updated successfully." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteStaffMember(int id)
    {
        var existing = await repository.GetStaffMemberAsync(id);
        if (existing == null) return NotFound(new { message = $"Staff member #{id} not found." });

        await repository.DeleteStaffMemberAsync(id);
        return Ok(new { message = $"Staff member #{id} deleted successfully." });
    }
}
