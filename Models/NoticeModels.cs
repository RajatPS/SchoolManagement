namespace SchoolManagement.Models;

public class NoticeItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string TargetAudience { get; set; } = "All"; // All, Students, Teachers, Class
    public string? TargetClass { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime PublishedAt { get; set; } = DateTime.Now;
    public DateTime? ExpiresAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class CreateNoticeRequest
{
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string TargetAudience { get; set; } = "All";
    public string? TargetClass { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
