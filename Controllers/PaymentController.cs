using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Razorpay.Api;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers;

[Route("Payment")]
public class PaymentController(SchoolRepository repository, IConfiguration config) : Controller
{
    [HttpPost("Checkout")]
    [Authorize]
    public async Task<IActionResult> Checkout(decimal amount, string purpose, string? referenceId = null)
    {
        var keyId = config["Razorpay:KeyId"];
        var keySecret = config["Razorpay:KeySecret"];
        
        var client = new RazorpayClient(keyId, keySecret);
        
        // Create Order
        var options = new Dictionary<string, object>
        {
            { "amount", (int)(amount * 100) }, // Amount in paise
            { "currency", config["Razorpay:Currency"] ?? "INR" },
            { "receipt", Guid.NewGuid().ToString() }
        };
        
        Order order = client.Order.Create(options);
        string orderId = order["id"].ToString();
        
        int? studentId = null;
        if (User.IsInRole("Student"))
        {
            var student = await repository.GetStudentByAdmissionNumberAsync(User.Identity!.Name!);
            studentId = student?.Id;
        }

        var pt = new PaymentTransaction
        {
            StudentId = studentId,
            Amount = amount,
            PaymentPurpose = purpose,
            RazorpayOrderId = orderId,
            ReferenceId = referenceId
        };
        
        await repository.CreatePaymentTransactionAsync(pt);

        ViewBag.KeyId = keyId;
        ViewBag.OrderId = orderId;
        ViewBag.Amount = (int)(amount * 100);
        ViewBag.Currency = config["Razorpay:Currency"] ?? "INR";
        ViewBag.Purpose = purpose;

        return View();
    }

    [HttpPost("Verify")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(string razorpay_payment_id, string razorpay_order_id, string razorpay_signature)
    {
        var keySecret = config["Razorpay:KeySecret"];
        var attributes = new Dictionary<string, string>
        {
            { "razorpay_payment_id", razorpay_payment_id },
            { "razorpay_order_id", razorpay_order_id },
            { "razorpay_signature", razorpay_signature }
        };

        try
        {
            Utils.verifyPaymentSignature(attributes);
        }
        catch
        {
            return BadRequest("Signature verification failed.");
        }

        var pt = await repository.GetPaymentByOrderIdAsync(razorpay_order_id);
        if (pt == null) return NotFound();

        await repository.UpdatePaymentSuccessAsync(pt.Id, razorpay_payment_id, razorpay_signature);

        // Execute specific business logic here based on pt.PaymentPurpose

        return RedirectToAction(nameof(Receipt), new { id = pt.Id });
    }

    [HttpGet("Receipt/{id}")]
    public async Task<IActionResult> Receipt(int id)
    {
        // For security, ideally verify this user owns this payment
        return View(id); // Simplified for demonstration
    }
}
