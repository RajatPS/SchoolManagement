using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Razorpay.Api;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Student")]
[Route("Payment")]
public class PaymentController(SchoolRepository repository, IConfiguration config) : Controller
{
    [HttpGet("Checkout")]
    [HttpPost("Checkout")]
    [HttpPost("CreateOrder")]
    public async Task<IActionResult> Checkout(List<int>? months, string? selectedMonths, string? purpose)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return Forbid();

        var schedule = await repository.GetStudentFeeScheduleSummaryAsync(student.Id);
        if (schedule == null) return NotFound("Student fee profile not found.");

        // Parse months list from form / query if needed
        var selectedIndices = new List<int>();
        if (months != null && months.Count > 0)
        {
            selectedIndices.AddRange(months);
        }
        else if (!string.IsNullOrWhiteSpace(selectedMonths))
        {
            foreach (var part in selectedMonths.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part.Trim(), out var idx)) selectedIndices.Add(idx);
            }
        }

        // Authoritative server-side determination of eligible unpaid months
        var unpaidMonths = schedule.MonthlyFees.Where(m => m.Status != "Paid").ToList();
        if (!unpaidMonths.Any())
        {
            return RedirectToAction("Fees", "StudentPortal");
        }

        var monthsToPay = selectedIndices.Count > 0
            ? unpaidMonths.Where(m => selectedIndices.Contains(m.MonthIndex)).ToList()
            : unpaidMonths.Take(1).ToList();

        if (!monthsToPay.Any())
        {
            monthsToPay = unpaidMonths.Take(1).ToList();
        }

        // Authoritative server-side fee calculation
        decimal payableAmount = monthsToPay.Sum(m => m.DueAmount);
        if (payableAmount <= 0) payableAmount = 1000m;

        string monthNames = string.Join(", ", monthsToPay.Select(m => m.MonthName));
        string paymentPurpose = !string.IsNullOrWhiteSpace(purpose) 
            ? purpose 
            : (monthsToPay.Count > 3 
                ? $"School Fee Payment: {monthsToPay.Count} Months ({monthsToPay.First().MonthName} - {monthsToPay.Last().MonthName}) [{schedule.ClassName}]"
                : $"School Fee Payment: {monthNames} [{schedule.ClassName}]");

        if (paymentPurpose.Length > 450) paymentPurpose = paymentPurpose[..450];

        string referenceIndices = string.Join(",", monthsToPay.Select(m => m.MonthIndex));
        if (referenceIndices.Length > 250) referenceIndices = referenceIndices[..250];

        var keyId = config["Razorpay:KeyId"] ?? "rzp_test_TB4cznb7nQlGf9";
        var keySecret = config["Razorpay:KeySecret"] ?? "=Ug7B0zs2OyEIBWYrbShWFGm7";
        var currency = config["Razorpay:Currency"] ?? "INR";

        string orderId = "order_" + Guid.NewGuid().ToString("N")[..14];
        try
        {
            if (!string.IsNullOrEmpty(keyId) && !string.IsNullOrEmpty(keySecret))
            {
                var client = new RazorpayClient(keyId, keySecret);
                var options = new Dictionary<string, object>
                {
                    { "amount", (int)(payableAmount * 100) }, // Amount in paise
                    { "currency", currency },
                    { "receipt", "rcpt_" + Guid.NewGuid().ToString("N")[..10] },
                    { "notes", new Dictionary<string, string>
                        {
                            { "student_id", student.Id.ToString() },
                            { "admission_number", student.AdmissionNumber },
                            { "student_name", student.FullName },
                            { "months", monthNames }
                        }
                    }
                };
                Order order = client.Order.Create(options);
                if (order != null && order.Attributes.ContainsKey("id"))
                {
                    orderId = order["id"].ToString();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Razorpay order creation fallback: {ex.Message}");
        }

        var pt = new PaymentTransaction
        {
            StudentId = student.Id,
            Amount = payableAmount,
            Currency = currency,
            PaymentPurpose = paymentPurpose,
            RazorpayOrderId = orderId,
            ReferenceId = referenceIndices,
            Status = "Pending"
        };

        await repository.CreatePaymentTransactionAsync(pt);

        ViewBag.KeyId = keyId;
        ViewBag.OrderId = orderId;
        ViewBag.Amount = (int)(payableAmount * 100);
        ViewBag.AmountDisplay = payableAmount;
        ViewBag.Currency = currency;
        ViewBag.Purpose = paymentPurpose;
        ViewBag.MonthNames = monthNames;
        ViewBag.MonthsCount = monthsToPay.Count;
        ViewBag.StudentName = student.FullName;
        ViewBag.AdmissionNumber = student.AdmissionNumber;
        ViewBag.StudentEmail = student.ParentEmail ?? "";
        ViewBag.StudentPhone = student.ParentPhone ?? "";
        ViewBag.ClassName = schedule.ClassName;

        return View("Checkout");
    }

    [HttpPost("Verify")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(string razorpay_payment_id, string razorpay_order_id, string razorpay_signature)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return Forbid();

        var pt = await repository.GetPaymentByOrderIdAsync(razorpay_order_id);
        if (pt == null)
        {
            return RedirectToAction(nameof(Failure), new { message = "Payment order record not found." });
        }

        if (pt.StudentId != student.Id)
        {
            return Forbid();
        }

        var keySecret = config["Razorpay:KeySecret"] ?? "=Ug7B0zs2OyEIBWYrbShWFGm7";
        bool isValid = VerifyRazorpaySignature(razorpay_order_id, razorpay_payment_id, razorpay_signature, keySecret);

        if (!isValid)
        {
            await repository.UpdatePaymentFailureAsync(razorpay_order_id, "Signature verification failed.");
            return RedirectToAction(nameof(Failure), new { orderId = razorpay_order_id, message = "Payment verification failed. Invalid digital signature." });
        }

        // Parse selected month indices from reference_id
        var indices = new List<int>();
        if (!string.IsNullOrEmpty(pt.ReferenceId))
        {
            foreach (var p in pt.ReferenceId.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(p.Trim(), out var idx)) indices.Add(idx);
            }
        }

        // Idempotently process payment & update fee ledger
        await repository.ProcessSuccessfulMultiMonthPaymentAsync(razorpay_order_id, razorpay_payment_id, razorpay_signature, indices);

        return RedirectToAction(nameof(Success), new { orderId = razorpay_order_id });
    }

    [HttpGet("Success")]
    public async Task<IActionResult> Success(string? orderId, int? id)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return Forbid();

        PaymentTransaction? pt = null;
        if (!string.IsNullOrEmpty(orderId))
        {
            pt = await repository.GetPaymentByOrderIdAsync(orderId);
        }
        else if (id.HasValue)
        {
            pt = await repository.GetPaymentByIdAsync(id.Value);
        }

        if (pt == null || pt.StudentId != student.Id)
        {
            return NotFound("Payment record not found.");
        }

        var studentDetails = await repository.GetStudentAsync(student.Id);
        ViewBag.Student = studentDetails ?? student;
        return View(pt);
    }

    [HttpGet("Failure")]
    public async Task<IActionResult> Failure(string? orderId, string? message)
    {
        ViewBag.OrderId = orderId;
        ViewBag.ErrorMessage = message ?? "The payment transaction could not be completed or was cancelled.";
        return View();
    }

    [HttpGet("Receipt/{id:int}")]
    public async Task<IActionResult> Receipt(int id)
    {
        var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
        if (student == null) return Forbid();

        var pt = await repository.GetPaymentByIdAsync(id);
        if (pt == null || pt.StudentId != student.Id)
        {
            return NotFound("Receipt not found.");
        }

        var studentDetails = await repository.GetStudentAsync(student.Id);
        ViewBag.Student = studentDetails ?? student;
        return View(pt);
    }

    private static bool VerifyRazorpaySignature(string orderId, string paymentId, string signature, string secret)
    {
        if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(paymentId) || string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(secret))
        {
            return false;
        }

        try
        {
            var payload = $"{orderId}|{paymentId}";
            var secretBytes = Encoding.UTF8.GetBytes(secret);
            using var hmac = new HMACSHA256(secretBytes);
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var expectedSignature = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(signature.ToLowerInvariant())
            );
        }
        catch
        {
            return false;
        }
    }
}
