using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/notices")]
public class NoticesApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> GetNotices([FromQuery] string? targetAudience, [FromQuery] string? targetClass)
    {
        string? audience = targetAudience;
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Student")) audience = "Students";
            else if (User.IsInRole("Teacher")) audience = "Teachers";
        }

        var notices = await repository.GetNoticesAsync(audience, targetClass);
        return Ok(notices);
    }

    [HttpPost("")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateNotice([FromBody] CreateNoticeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
        {
            return BadRequest(new { success = false, message = "Notice title and content are required." });
        }

        var notice = new NoticeItem
        {
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            TargetAudience = string.IsNullOrWhiteSpace(request.TargetAudience) ? "All" : request.TargetAudience,
            TargetClass = request.TargetClass,
            ExpiresAt = request.ExpiresAt,
            CreatedBy = User.Identity?.Name ?? "Administration",
            PublishedAt = DateTime.Now
        };

        await repository.CreateNoticeAsync(notice);
        await repository.LogAuditAsync("Create", "Notice", notice.Id, $"Published notice: {notice.Title}");

        return CreatedAtAction(nameof(GetNotices), new { id = notice.Id }, new { success = true, message = "Notice published successfully.", notice });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteNotice(int id)
    {
        await repository.DeleteNoticeAsync(id);
        await repository.LogAuditAsync("Delete", "Notice", id, $"Deleted notice #{id}");
        return Ok(new { success = true, message = $"Notice {id} deleted successfully." });
    }
}
