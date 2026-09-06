using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using SchoolManagement.Models;

namespace SchoolManagement.Controllers.Api;

[ApiController]
[Route("api/exams")]
[Authorize(Roles = "Admin,Staff")]
public class ExamsApiController(SchoolRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AdmissionExam>>> GetExams()
    {
        var exams = await repository.GetExamsAsync();
        return Ok(exams);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdmissionExam>> GetExam(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }
        return Ok(exam);
    }

    [HttpPost]
    public async Task<ActionResult<AdmissionExam>> CreateExam([FromBody] AdmissionExam exam)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await repository.CreateExamAsync(exam);
        return CreatedAtAction(nameof(GetExam), new { id = exam.Id }, exam);
    }

    [HttpGet("{id:int}/results")]
    public async Task<ActionResult<List<ExamResultViewModel>>> GetResults(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        var results = await repository.GetExamResultsAsync(id);
        return Ok(results);
    }

    [HttpPost("{id:int}/evaluate")]
    public async Task<IActionResult> Evaluate(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        await repository.EvaluateExamResultsAsync(id);
        var results = await repository.GetExamResultsAsync(id);
        return Ok(new
        {
            message = "Exam results evaluated successfully.",
            totalEvaluated = results.Count(r => r.MarksObtained.HasValue),
            qualified = results.Count(r => r.ResultStatus == "Qualified")
        });
    }

    [HttpGet("{id:int}/questions")]
    public async Task<ActionResult<List<ExamQuestion>>> GetQuestions(int id)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        var questions = await repository.GetExamQuestionsAsync(id);
        return Ok(questions);
    }

    [HttpGet("{id:int}/questions/{qid:int}")]
    public async Task<ActionResult<ExamQuestion>> GetQuestion(int id, int qid)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        var question = await repository.GetQuestionByIdAsync(qid);
        if (question == null || question.ExamId != id)
        {
            return NotFound(new { message = $"Question {qid} not found for exam {id}." });
        }

        return Ok(question);
    }

    [HttpPost("{id:int}/questions")]
    public async Task<ActionResult<ExamQuestion>> CreateQuestion(int id, [FromBody] ExamQuestion question)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        question.ExamId = id;
        ModelState.Remove("QuestionType");
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        question.QuestionType = "SingleMCQ";
        await repository.CreateQuestionAsync(question);
        return CreatedAtAction(nameof(GetQuestion), new { id, qid = question.Id }, question);
    }

    [HttpPut("{id:int}/questions/{qid:int}")]
    public async Task<IActionResult> UpdateQuestion(int id, int qid, [FromBody] ExamQuestion question)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        var existing = await repository.GetQuestionByIdAsync(qid);
        if (existing == null || existing.ExamId != id)
        {
            return NotFound(new { message = $"Question {qid} not found for exam {id}." });
        }

        question.Id = qid;
        question.ExamId = id;
        ModelState.Remove("QuestionType");
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        question.QuestionType = "SingleMCQ";
        await repository.UpdateQuestionAsync(question);
        return Ok(new { message = "Question updated successfully.", question });
    }

    [HttpDelete("{id:int}/questions/{qid:int}")]
    public async Task<IActionResult> DeleteQuestion(int id, int qid)
    {
        var exam = await repository.GetExamByIdAsync(id);
        if (exam == null)
        {
            return NotFound(new { message = $"Exam with ID {id} not found." });
        }

        var existing = await repository.GetQuestionByIdAsync(qid);
        if (existing == null || existing.ExamId != id)
        {
            return NotFound(new { message = $"Question {qid} not found for exam {id}." });
        }

        await repository.DeleteQuestionAsync(qid);
        return Ok(new { message = $"Question {qid} deleted successfully." });
    }
}
