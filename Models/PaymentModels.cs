namespace SchoolManagement.Models;

public class PaymentTransaction
{
    public int Id { get; set; }
    public int? StudentId { get; set; }
    public int? ApplicationId { get; set; }
    public string RazorpayOrderId { get; set; } = "";
    public string? RazorpayPaymentId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string PaymentPurpose { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public string? Signature { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? ReferenceId { get; set; }
}
