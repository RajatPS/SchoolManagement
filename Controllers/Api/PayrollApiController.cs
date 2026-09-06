using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/admin/payroll")]
[Route("api/payroll")]
public class PayrollApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<PayrollSummary>> GetSummary()
    {
        var summary = await repository.GetPayrollSummaryAsync();
        return Ok(summary);
    }

    [HttpGet("due")]
    public async Task<ActionResult<List<EmployeePayrollItem>>> GetDueSalaries()
    {
        var list = await repository.GetDueSalariesAsync();
        return Ok(list);
    }

    [HttpGet("employees")]
    public async Task<ActionResult<List<EmployeePayrollItem>>> GetEmployees(
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] string? search)
    {
        var list = await repository.GetEmployeePayrollListAsync(type, status, search);
        return Ok(list);
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<SalaryPaymentRecord>>> GetPaymentHistory(
        [FromQuery] string? search,
        [FromQuery] int limit = 100)
    {
        var history = await repository.GetSalaryPaymentHistoryAsync(search, limit);
        return Ok(history);
    }

    [HttpGet("employee/{type}/{id:int}/history")]
    public async Task<ActionResult<List<SalaryCycle>>> GetEmployeeHistory(string type, int id)
    {
        if (!type.Equals("Teacher", StringComparison.OrdinalIgnoreCase) &&
            !type.Equals("Staff", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Employee type must be 'Teacher' or 'Staff'." });
        }

        var history = await repository.GetEmployeeSalaryHistoryAsync(type, id);
        return Ok(history);
    }

    [HttpGet("employee/{type}/{id:int}/bank-account")]
    [HttpGet("bank-account/{type}/{id:int}")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> GetBankAccount(string type, int id)
    {
        var bank = await repository.GetEmployeeBankAccountAsync(type, id);
        if (bank == null)
        {
            return Ok(new { hasBankAccount = false, bankAccount = (object?)null });
        }

        return Ok(new
        {
            hasBankAccount = true,
            bankAccount = new
            {
                bank.Id,
                bank.EmployeeType,
                bank.EmployeeId,
                bank.AccountHolderName,
                bank.MaskedAccountNumber,
                bank.IfscCode,
                bank.BankName,
                bank.AccountType,
                bank.IsVerified
            },
            accountHolderName = bank.AccountHolderName,
            maskedAccountNumber = bank.MaskedAccountNumber,
            ifscCode = bank.IfscCode,
            bankName = bank.BankName,
            accountType = bank.AccountType
        });
    }

    [HttpPost("employee/{type}/{id:int}/bank-account")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveBankAccount(string type, int id, [FromBody] SaveBankAccountRequest request)
    {
        request.EmployeeType = type;
        request.EmployeeId = id;

        try
        {
            string adminUser = User.Identity?.Name ?? "Admin";
            var saved = await repository.SaveEmployeeBankAccountAsync(request, adminUser);
            return Ok(new
            {
                success = true,
                message = "Bank account details saved successfully.",
                bankAccount = new
                {
                    saved.Id,
                    saved.EmployeeType,
                    saved.EmployeeId,
                    saved.AccountHolderName,
                    saved.MaskedAccountNumber,
                    saved.IfscCode,
                    saved.BankName,
                    saved.AccountType,
                    saved.IsVerified
                }
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = $"Error saving bank account: {ex.Message}" });
        }
    }

    [HttpPost("bank-account")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveBankAccountDirect([FromBody] SaveBankAccountRequest request)
    {
        return await SaveBankAccount(request.EmployeeType, request.EmployeeId, request);
    }

    [HttpPost("pay")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PaySalary([FromBody] PaySalaryRequest request)
    {
        if (request.SalaryCycleId <= 0)
        {
            return BadRequest(new { success = false, message = "Valid salaryCycleId is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { success = false, message = "Payment amount must be greater than zero." });
        }

        try
        {
            string adminUser = User.Identity?.Name ?? "Admin";
            var record = await repository.RecordSalaryPaymentAsync(request, adminUser);
            return Ok(new
            {
                success = true,
                status = "Paid",
                message = $"Salary payment of {record.Amount:C} successfully processed (Ref: {record.TransactionReference}).",
                transactionReference = record.TransactionReference,
                payment = record
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { success = false, message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("pay-bulk")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PayBulkSalaries([FromBody] BulkPaySalaryRequest request)
    {
        if (request.CycleIds == null || request.CycleIds.Count == 0)
        {
            return BadRequest(new { success = false, message = "No salary cycles provided for bulk payment." });
        }

        try
        {
            string adminUser = User.Identity?.Name ?? "Admin";
            var result = await repository.ProcessBulkSalaryPayoutAsync(request.CycleIds, adminUser);
            return Ok(new
            {
                success = result.TotalSuccess > 0,
                result
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = ex.Message });
        }
    }
}

[ApiController]
[Authorize(Roles = "Teacher")]
[Route("api/teacher-portal")]
public class TeacherSalaryApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet("salary")]
    public async Task<IActionResult> GetMySalary()
    {
        string username = User.Identity?.Name ?? "";
        if (string.IsNullOrEmpty(username))
        {
            return Unauthorized(new { message = "Teacher identity not found." });
        }

        var teachers = await repository.GetTeachersAsync(null);
        var teacher = teachers.FirstOrDefault(t =>
            t.EmployeeId.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.Email.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.FullName.Equals(username, StringComparison.OrdinalIgnoreCase) ||
            t.FullName.StartsWith(username, StringComparison.OrdinalIgnoreCase) ||
            username.StartsWith(t.FullName.Split(' ')[0], StringComparison.OrdinalIgnoreCase));

        if (teacher == null)
        {
            teacher = teachers.FirstOrDefault();
        }

        if (teacher == null)
        {
            return NotFound(new { message = "Teacher profile not found." });
        }

        var history = await repository.GetEmployeeSalaryHistoryAsync("Teacher", teacher.Id);
        var allList = await repository.GetEmployeePayrollListAsync("Teacher", null, teacher.FullName);
        var current = allList.FirstOrDefault(i => i.EmployeeId == teacher.Id);

        return Ok(new
        {
            teacher = new
            {
                teacher.Id,
                teacher.EmployeeId,
                teacher.FullName,
                teacher.Subject,
                teacher.JoiningDate,
                teacher.Salary,
                teacher.Status
            },
            currentCycle = current,
            history
        });
    }
}
