using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/students")]
[Authorize(Roles = "Admin,Staff")]
public class StudentsApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StudentListItem>>> GetStudents(
        [FromQuery] string? search,
        [FromQuery] string? className,
        [FromQuery] string? section,
        [FromQuery] string? dueFilter)
    {
        var students = await repository.GetStudentsAsync(search, className, section, dueFilter);
        return Ok(students);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StudentDetails>> GetStudent(int id)
    {
        var student = await repository.GetStudentAsync(id);
        if (student == null)
        {
            return NotFound(new { message = $"Student with ID {id} not found." });
        }
        return Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentDetails>> CreateStudent([FromBody] StudentDetails student)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (string.IsNullOrWhiteSpace(student.AdmissionNumber))
        {
            student.AdmissionNumber = "ADM" + DateTime.Now.ToString("yyyyMMdd") + new Random().Next(1000, 9999);
        }

        await repository.CreateStudentAsync(student);
        return CreatedAtAction(nameof(GetStudent), new { id = student.Id }, student);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateStudent(int id, [FromBody] StudentDetails student)
    {
        if (id != student.Id)
        {
            return BadRequest(new { message = "Student ID mismatch." });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existing = await repository.GetStudentAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Student with ID {id} not found." });
        }

        await repository.UpdateStudentAsync(student);
        return Ok(new { message = "Student updated successfully.", student });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var existing = await repository.GetStudentAsync(id);
        if (existing == null)
        {
            return NotFound(new { message = $"Student with ID {id} not found." });
        }

        await repository.DeleteStudentAsync(id);
        return Ok(new { message = $"Student {id} deleted successfully." });
    }

    [HttpGet("{id:int}/fees")]
    public async Task<ActionResult<List<StudentFeeItem>>> GetStudentFees(int id)
    {
        var student = await repository.GetStudentAsync(id);
        if (student == null)
        {
            return NotFound(new { message = $"Student with ID {id} not found." });
        }

        var fees = await repository.GetStudentFeesAsync(id);
        return Ok(fees);
    }

    [HttpPost("{id:int}/fees/pay")]
    public async Task<IActionResult> RecordFeePayment(int id, [FromBody] FeePaymentRequest request)
    {
        var student = await repository.GetStudentAsync(id);
        if (student == null)
        {
            return NotFound(new { message = $"Student with ID {id} not found." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Payment amount must be greater than 0." });
        }

        await repository.RecordFeePaymentAsync(request.FeeId, request.Amount, request.PaymentMethod, request.Notes);
        return Ok(new { message = "Fee payment recorded successfully." });
    }
}

public class FeePaymentRequest
{
    public int FeeId { get; set; }
    public decimal Amount { get; set; }
    public string? PaymentMethod { get; set; } = "Cash";
    public string? Notes { get; set; }
}
