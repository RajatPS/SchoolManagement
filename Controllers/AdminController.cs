using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SchoolManagement.Data;
using SchoolManagement.Models;
using System.Threading.Tasks;

namespace SchoolManagement.Controllers;

[Authorize(Roles = "Admin,Staff,Teacher")]
[Route("Admin")]
public class AdminController(SchoolRepository repository) : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Teacher")) return RedirectToAction("Index", "TeacherPortal");
        return View(await repository.GetDashboardAsync());
    }

    [HttpPost("admissions-status")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdmissionsStatus(bool isOpen, DateTime? deadline)
    {
        await repository.SetAdmissionsOpenAsync(isOpen, deadline);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Admissions")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Admissions()
    {
        var applications = await repository.GetAdmissionApplicationsAsync();
        return View(applications);
    }

    [HttpPost("Admissions/{id:int}/status")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAdmissionStatus(int id, string status, string examEligibilityStatus)
    {
        await repository.UpdateAdmissionApplicationStatusAsync(id, status, examEligibilityStatus);
        return RedirectToAction(nameof(Admissions));
    }

    [HttpPost("Admissions/{id:int}/Admit")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdmitApplicant(int id)
    {
        try
        {
            var admissionNumber = await repository.SelectAndAdmitApplicantAsync(id);
            TempData["SuccessMessage"] = $"Applicant successfully admitted with Admission Number: {admissionNumber}";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to admit applicant: {ex.Message}";
        }
        return RedirectToAction(nameof(Admissions));
    }

    // --- ATTENDANCE MANAGEMENT ---
    [HttpGet("Attendance")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Attendance(string? className, string? section, int? year, int? month, string? session)
    {
        string cName = string.IsNullOrWhiteSpace(className) ? "Class 1" : className;
        string sec = string.IsNullOrWhiteSpace(section) ? "A" : section;
        int y = year ?? DateTime.Today.Year;
        int m = month ?? DateTime.Today.Month;
        string sess = string.IsNullOrWhiteSpace(session) ? "2026-27" : session;

        var grid = await repository.GetClassMonthlyAttendanceGridAsync(cName, sec, y, m, sess);
        ViewBag.ActiveMenu = "Attendance";
        return View(grid);
    }

    [HttpPost("Attendance/SaveGrid")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAttendanceGrid([FromBody] MonthlyGridSaveRequest request)
    {
        if (request == null || request.Updates.Count == 0)
        {
            return Json(new { success = false, message = "No attendance updates provided." });
        }

        try
        {
            int updated = await repository.SaveMonthlyGridUpdatesAsync(request);
            return Json(new { success = true, updatedCount = updated, message = $"Successfully saved {updated} attendance record(s)." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("Attendance/Upload")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAttendanceCsv(IFormFile? file, string? session)
    {
        if (file == null || file.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a valid CSV file.";
            return RedirectToAction(nameof(Attendance));
        }

        string sess = string.IsNullOrWhiteSpace(session) ? "2026-27" : session;
        var rows = new List<MonthlyAttendanceUploadRow>();

        using var reader = new StreamReader(file.OpenReadStream());
        int lineNumber = 0;
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(',');
            if (parts.Length < 3) continue;

            var firstCol = parts[0].Trim();
            if (lineNumber == 1 && (firstCol.Equals("AdmissionNumber", StringComparison.OrdinalIgnoreCase) || firstCol.Equals("Admission No", StringComparison.OrdinalIgnoreCase) || firstCol.Equals("AdmNo", StringComparison.OrdinalIgnoreCase) || firstCol.Equals("StudentId", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            string admNo = parts[0].Trim();
            string dateStr = parts[1].Trim();
            string statusStr = parts[2].Trim();
            string? remarks = parts.Length > 3 ? parts[3].Trim() : null;

            if (!DateTime.TryParse(dateStr, out var parsedDate))
            {
                string[] formats = ["yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy", "MM/dd/yyyy", "yyyy/MM/dd"];
                DateTime.TryParseExact(dateStr, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out parsedDate);
            }

            rows.Add(new MonthlyAttendanceUploadRow
            {
                LineNumber = lineNumber,
                AdmissionNumber = admNo,
                Date = parsedDate,
                Status = statusStr,
                Remarks = remarks
            });
        }

        if (rows.Count == 0)
        {
            TempData["ErrorMessage"] = "The CSV file contained no valid data rows.";
            return RedirectToAction(nameof(Attendance));
        }

        var result = await repository.SaveMonthlyAttendanceUploadAsync(rows, sess);
        if (result.ErrorCount == 0)
        {
            TempData["SuccessMessage"] = $"Bulk attendance uploaded successfully! Processed {result.SuccessCount} records.";
        }
        else
        {
            TempData["WarningMessage"] = $"Processed {result.SuccessCount} records with {result.ErrorCount} errors. First error: {result.Errors.FirstOrDefault()}";
        }

        return RedirectToAction(nameof(Attendance));
    }

    [HttpGet("Attendance/SampleCsv")]
    [Authorize(Roles = "Admin,Staff")]
    public IActionResult DownloadSampleCsv()
    {
        var csv = "AdmissionNumber,Date,Status,Remarks\nADM-2026-00001,2026-09-01,Present,Regular\nADM-2026-00001,2026-09-02,Absent,Sick leave\nADM-2026-00001,2026-09-03,Leave,Parent notice\n";
        var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
        return File(bytes, "text/csv", "attendance_sample.csv");
    }

    [HttpGet("Teachers")]
    public async Task<IActionResult> Teachers(string? search) => View(await repository.GetTeachersAsync(search));

    [HttpGet("Teachers/search")]
    public async Task<IActionResult> SearchTeachers(string? search) => PartialView("_TeacherRows", await repository.GetTeachersAsync(search));

    [HttpGet("Teachers/{id:int}")]
    public async Task<IActionResult> TeacherDetails(int id) { var teacher=await repository.GetTeacherAsync(id); return teacher is null?NotFound():View(teacher); }

    [HttpGet("Teachers/create")]
    [Authorize(Roles = "Admin")]
    public IActionResult CreateTeacher() => View();

    [HttpPost("Teachers/create")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTeacher(Teacher teacher) { ModelState.Remove("EmployeeId"); if(!ModelState.IsValid)return View(teacher); await repository.CreateTeacherAsync(teacher); return RedirectToAction(nameof(Teachers)); }

    [HttpGet("EditTeacher/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditTeacher(int id) { var teacher=await repository.GetTeacherAsync(id); return teacher is null?NotFound():View(teacher); }

    [HttpPost("EditTeacher/{id:int}")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTeacher(int id, Teacher teacher) { if(id!=teacher.Id)return BadRequest(); if(!ModelState.IsValid)return View(teacher); await repository.UpdateTeacherAsync(teacher); return RedirectToAction(nameof(Teachers)); }

    [HttpPost("Teachers/{id:int}/delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTeacher(int id) { await repository.DeleteTeacherAsync(id); return RedirectToAction(nameof(Teachers)); }

    // --- PAYROLL MANAGEMENT ---
    [HttpGet("Payroll")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Payroll(string? type, string? status, string? search)
    {
        var summary = await repository.GetPayrollSummaryAsync();
        var employees = await repository.GetEmployeePayrollListAsync(type, status, search);
        var history = await repository.GetSalaryPaymentHistoryAsync(search, 50);

        ViewBag.Summary = summary;
        ViewBag.History = history;
        ViewBag.TypeFilter = type ?? "All";
        ViewBag.StatusFilter = status ?? "All";
        ViewBag.Search = search ?? "";

        return View(employees);
    }

    [HttpPost("Payroll/Pay")]
    [HttpPost("PaySalary")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaySalary(PaySalaryRequest request)
    {
        if (request.SalaryCycleId <= 0 || request.Amount <= 0)
        {
            TempData["ErrorMessage"] = "Invalid payment request. Amount must be greater than zero.";
            return RedirectToAction(nameof(Payroll));
        }

        try
        {
            string adminUser = User.Identity?.Name ?? "Admin";
            var payment = await repository.RecordSalaryPaymentAsync(request, adminUser);
            TempData["SuccessMessage"] = $"Salary payment of {payment.Amount:C} successfully recorded (Ref: {payment.TransactionReference}).";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Payment failed: {ex.Message}";
        }

        return RedirectToAction(nameof(Payroll));
    }

    [HttpGet("Payroll/Employee/{type}/{id:int}")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> EmployeeSalaryHistory(string type, int id)
    {
        var cycles = await repository.GetEmployeeSalaryHistoryAsync(type, id);
        ViewBag.EmployeeType = type;
        ViewBag.EmployeeId = id;
        return View(cycles);
    }

    // --- STAFF MANAGEMENT ---
    [HttpGet("Staff")]
    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Staff(string? search, string? department, string? status)
    {
        var staffList = await repository.GetStaffMembersAsync(search);
        if (!string.IsNullOrEmpty(department) && department != "All")
        {
            staffList = staffList.Where(s => string.Equals(s.Department, department, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrEmpty(status) && status != "All")
        {
            staffList = staffList.Where(s => string.Equals(s.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.Search = search ?? "";
        ViewBag.DepartmentFilter = department ?? "All";
        ViewBag.StatusFilter = status ?? "All";
        ViewBag.ActiveMenu = "Staff";

        return View(staffList);
    }

    [HttpPost("Staff/Create")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStaff(StaffMember staff)
    {
        ModelState.Remove("EmployeeId");
        try
        {
            await repository.CreateStaffMemberAsync(staff);
            TempData["SuccessMessage"] = $"Staff member '{staff.FullName}' added successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to create staff member: {ex.Message}";
        }

        return RedirectToAction(nameof(Staff));
    }

    [HttpPost("Staff/Edit")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStaff(StaffMember staff)
    {
        if (staff.Id <= 0 || string.IsNullOrWhiteSpace(staff.FullName))
        {
            TempData["ErrorMessage"] = "Invalid staff details.";
            return RedirectToAction(nameof(Staff));
        }

        try
        {
            await repository.UpdateStaffMemberAsync(staff);
            TempData["SuccessMessage"] = $"Staff member '{staff.FullName}' updated successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to update staff member: {ex.Message}";
        }

        return RedirectToAction(nameof(Staff));
    }

    [HttpPost("Staff/ToggleStatus")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStaffStatus(int id)
    {
        var staff = await repository.GetStaffMemberAsync(id);
        if (staff != null)
        {
            staff.Status = staff.Status == "Active" ? "Inactive" : "Active";
            await repository.UpdateStaffMemberAsync(staff);
            TempData["SuccessMessage"] = $"Staff member '{staff.FullName}' status changed to {staff.Status}.";
        }
        return RedirectToAction(nameof(Staff));
    }

    [HttpPost("Staff/{id:int}/delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStaff(int id)
    {
        try
        {
            await repository.DeleteStaffMemberAsync(id);
            TempData["SuccessMessage"] = "Staff member deleted successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to delete staff member: {ex.Message}";
        }
        return RedirectToAction(nameof(Staff));
    }

    // --- MARK SHEET MANAGEMENT ---
    [HttpGet("MarkSheets")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> MarkSheets(string? session, int? examId, string? className, string? section, string? status, string? search)
    {
        ViewBag.ActiveMenu = "marksheet";
        var sessions = await repository.GetAcademicSessionsAsync();
        string currentSession = string.IsNullOrWhiteSpace(session)
            ? (sessions.FirstOrDefault(s => s.IsCurrent)?.SessionName ?? "2026-27")
            : session;

        var exams = await repository.GetExaminationsAsync(currentSession);
        var markSheets = await repository.GetMarkSheetsAsync(currentSession, examId, className, section, status, search);

        var viewModel = new MarkSheetIndexViewModel
        {
            SelectedSession = currentSession,
            SelectedExamId = examId,
            SelectedClass = className ?? "",
            SelectedSection = section ?? "",
            SelectedStatus = status ?? "",
            SearchTerm = search ?? "",
            Sessions = sessions,
            Exams = exams,
            Classes = Enumerable.Range(1, 12).Select(i => $"Class {i}").ToList(),
            Sections = new List<string> { "A", "B", "C", "D" },
            MarkSheets = markSheets
        };

        return View(viewModel);
    }

    [HttpGet("MarkSheets/{id:int}")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> MarkSheetDetails(int id)
    {
        ViewBag.ActiveMenu = "marksheet";
        var markSheet = await repository.GetMarkSheetByIdAsync(id);
        if (markSheet == null) return NotFound("Mark sheet not found.");

        return View(markSheet);
    }

    [HttpGet("MarkSheets/Enter")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    public async Task<IActionResult> EnterMarks(string? session, int? examId, string? className, string? section)
    {
        ViewBag.ActiveMenu = "marksheet";
        var sessions = await repository.GetAcademicSessionsAsync();
        string currentSession = string.IsNullOrWhiteSpace(session)
            ? (sessions.FirstOrDefault(s => s.IsCurrent)?.SessionName ?? "2026-27")
            : session;

        var exams = await repository.GetExaminationsAsync(currentSession);
        int selectedExamId = examId.HasValue && examId.Value > 0
            ? examId.Value
            : (exams.FirstOrDefault()?.Id ?? 0);

        string selectedClass = string.IsNullOrWhiteSpace(className) ? "Class 1" : className;
        string selectedSection = string.IsNullOrWhiteSpace(section) ? "A" : section;

        var classSubjects = await repository.GetClassSubjectsAsync(selectedClass);
        var gradeScales = await repository.GetGradeScalesAsync();
        var roster = await repository.GetMarkEntryRosterAsync(currentSession, selectedExamId, selectedClass, selectedSection);

        var viewModel = new MarkEntryPageViewModel
        {
            SelectedSession = currentSession,
            SelectedExamId = selectedExamId,
            SelectedClass = selectedClass,
            SelectedSection = selectedSection,
            Sessions = sessions,
            Exams = exams,
            ClassSubjects = classSubjects,
            Students = roster,
            GradeScales = gradeScales
        };

        return View(viewModel);
    }

    [HttpPost("MarkSheets/Save")]
    [Authorize(Roles = "Admin,Staff,Teacher")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMarks([FromBody] SaveMarksSubmissionModel model)
    {
        if (model == null || model.Students.Count == 0)
        {
            return BadRequest(new { success = false, message = "No mark data provided." });
        }

        try
        {
            string userName = User.Identity?.Name ?? "Admin";
            await repository.SaveMarkSheetsBatchAsync(model, userName);
            return Ok(new { success = true, message = "Mark sheet(s) saved successfully." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = $"Failed to save marks: {ex.Message}" });
        }
    }

    [HttpPost("MarkSheets/{id:int}/TogglePublish")]
    [Authorize(Roles = "Admin,Staff")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublishMarkSheet(int id, string? returnUrl)
    {
        try
        {
            string userName = User.Identity?.Name ?? "Admin";
            await repository.ToggleMarkSheetPublishStatusAsync(id, userName);
            TempData["SuccessMessage"] = "Mark sheet publication status updated successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to update publication status: {ex.Message}";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(MarkSheets));
    }

    [HttpPost("MarkSheets/{id:int}/Delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMarkSheet(int id, string? returnUrl)
    {
        try
        {
            await repository.DeleteMarkSheetAsync(id);
            TempData["SuccessMessage"] = "Mark sheet deleted successfully.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Failed to delete mark sheet: {ex.Message}";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(MarkSheets));
    }
}
