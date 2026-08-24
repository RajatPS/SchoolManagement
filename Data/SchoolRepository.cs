using MySqlConnector;
using SchoolManagement.Models;

namespace SchoolManagement.Data;

public sealed class SchoolRepository(MySqlConnectionFactory connectionFactory)
{
    public async Task<string?> AuthenticateUserAsync(string username, string passwordHash)
    {
        const string sql = "SELECT role FROM users WHERE username=@u AND password_hash=@p LIMIT 1";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@u", username);
        command.Parameters.AddWithValue("@p", passwordHash);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync()) return reader.GetString(0);
        return null;
    }

    public async Task RecordContactMessageAsync(string name, string email, string message)
    {
        const string sql = "INSERT INTO contact_messages (name, email, message) VALUES (@name, @email, @msg)";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@msg", message);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<AdminDashboard> GetDashboardAsync()
    {
        const string sql = """
            SELECT
              (SELECT COUNT(*) FROM students WHERE status = 'Active'),
              (SELECT COUNT(*) FROM teachers WHERE status = 'Active'),
              (SELECT COUNT(DISTINCT student_id) FROM student_fees WHERE fee_amount > paid_amount),
              (SELECT IFNULL(SUM(fee_amount - paid_amount),0) FROM student_fees WHERE fee_amount > paid_amount),
              (SELECT IFNULL(SUM(amount),0) FROM fee_payments WHERE YEAR(payment_date)=YEAR(CURDATE()) AND MONTH(payment_date)=MONTH(CURDATE())),
              (SELECT setting_value = 'true' FROM school_settings WHERE setting_key = 'AdmissionsOpen' LIMIT 1);
            """;
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new AdminDashboard { TotalStudents = reader.GetInt32(0), TotalTeachers = reader.GetInt32(1), StudentsWithDue = reader.GetInt32(2), TotalDueAmount = reader.GetDecimal(3), ThisMonthCollection = reader.GetDecimal(4), AdmissionsOpen = !reader.IsDBNull(5) && reader.GetBoolean(5) };
    }

    public async Task<StudentDetails?> GetStudentByAdmissionNumberAsync(string admissionNumber)
    {
        const string sql = "SELECT * FROM students WHERE admission_number=@adm AND status='Active'";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@adm", admissionNumber);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new StudentDetails
            {
                Id = reader.GetInt32(0),
                AdmissionNumber = reader.GetString(1),
                FullName = reader.GetString(2),
                ClassName = reader.GetString(3),
                Section = reader.GetString(4),
                RollNumber = reader.GetString(5),
                ParentName = reader.GetString(6),
                ParentPhone = reader.GetString(7),
                ParentEmail = reader.IsDBNull(8) ? null : reader.GetString(8),
                DateOfBirth = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                Status = reader.GetString(10)
            };
        }
        return null;
    }

    public async Task<string> SubmitAdmissionAsync(string fullName, DateTime dateOfBirth, string className)
    {
        string admNumber = "ADM" + DateTime.Now.ToString("yyyyMMdd") + new Random().Next(1000, 9999);
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try 
        {
            const string sqlStudent = @"INSERT INTO students (admission_number, full_name, class_name, section, roll_number, parent_name, parent_phone, date_of_birth, status) 
                                        VALUES (@adm, @name, @cls, 'A', 'TBD', 'TBD', 'TBD', @dob, 'Active')";
            await using var cmdStudent = new MySqlCommand(sqlStudent, connection, transaction);
            cmdStudent.Parameters.AddWithValue("@adm", admNumber);
            cmdStudent.Parameters.AddWithValue("@name", fullName);
            cmdStudent.Parameters.AddWithValue("@cls", className);
            cmdStudent.Parameters.AddWithValue("@dob", dateOfBirth);
            await cmdStudent.ExecuteNonQueryAsync();

            string defaultPasswordHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("student123")));
            const string sqlUser = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Student')";
            await using var cmdUser = new MySqlCommand(sqlUser, connection, transaction);
            cmdUser.Parameters.AddWithValue("@u", admNumber);
            cmdUser.Parameters.AddWithValue("@p", defaultPasswordHash);
            await cmdUser.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return admNumber;
        }
        catch 
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<StudentListItem>> GetStudentsAsync(string? search, string? className, string? section, string? dueFilter)
    {
        var having = dueFilter switch { "no-due" => "HAVING due_amount = 0", "due-1" => "HAVING due_months = 1", "due-2" => "HAVING due_months = 2", "due-3" => "HAVING due_months >= 3", "high" => "HAVING due_amount >= 5000", _ => "" };
        var sql = $"""
            SELECT s.id,s.admission_number,s.full_name,s.class_name,s.section,s.roll_number,s.parent_phone,s.status,
              IFNULL(SUM(GREATEST(sf.fee_amount-sf.paid_amount,0)),0) AS due_amount,
              SUM(CASE WHEN sf.fee_amount > sf.paid_amount THEN 1 ELSE 0 END) AS due_months
            FROM students s LEFT JOIN student_fees sf ON sf.student_id=s.id
            WHERE (@search='' OR s.full_name LIKE CONCAT('%',@search,'%') OR s.admission_number LIKE CONCAT('%',@search,'%') OR s.roll_number LIKE CONCAT('%',@search,'%'))
              AND (@className='' OR s.class_name=@className) AND (@section='' OR s.section=@section)
            GROUP BY s.id {having} ORDER BY s.full_name;
            """;
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@search", search?.Trim() ?? ""); command.Parameters.AddWithValue("@className", className ?? ""); command.Parameters.AddWithValue("@section", section ?? "");
        await using var reader = await command.ExecuteReaderAsync(); var students = new List<StudentListItem>();
        while (await reader.ReadAsync()) students.Add(MapStudent(reader));
        return students;
    }

    public async Task<StudentDetails?> GetStudentAsync(int id)
    {
        const string sql = "SELECT id,admission_number,full_name,class_name,section,roll_number,parent_phone,status,parent_name,parent_email,date_of_birth FROM students WHERE id=@id";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection); command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(); if (!await reader.ReadAsync()) return null;
        var student = new StudentDetails { Id=reader.GetInt32(0), AdmissionNumber=reader.GetString(1), FullName=reader.GetString(2), ClassName=reader.GetString(3), Section=reader.GetString(4), RollNumber=reader.GetString(5), ParentPhone=reader.GetString(6), Status=reader.GetString(7), ParentName=reader.GetString(8), ParentEmail=reader.IsDBNull(9)?"":reader.GetString(9), DateOfBirth=reader.IsDBNull(10)?null:reader.GetDateTime(10) };
        return student;
    }

    public async Task<List<StudentFeeItem>> GetStudentFeesAsync(int studentId)
    {
        const string sql = "SELECT id,fee_month,fee_amount,paid_amount,payment_date,status FROM student_fees WHERE student_id=@studentId ORDER BY fee_month DESC";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection); command.Parameters.AddWithValue("@studentId", studentId);
        await using var reader = await command.ExecuteReaderAsync(); var fees = new List<StudentFeeItem>();
        while (await reader.ReadAsync()) fees.Add(new StudentFeeItem { Id=reader.GetInt32(0), FeeMonth=reader.GetDateTime(1), FeeAmount=reader.GetDecimal(2), PaidAmount=reader.GetDecimal(3), PaymentDate=reader.IsDBNull(4)?null:reader.GetDateTime(4), Status=reader.GetString(5) }); return fees;
    }

    public async Task CreateStudentAsync(StudentDetails student)
    {
        const string sql = "INSERT INTO students (admission_number,full_name,class_name,section,roll_number,parent_name,parent_phone,parent_email,date_of_birth,status) VALUES (@admission,@name,@class,@section,@roll,@parent,@phone,@email,@dob,@status)";
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection);
        command.Parameters.AddWithValue("@admission",student.AdmissionNumber); command.Parameters.AddWithValue("@name",student.FullName); command.Parameters.AddWithValue("@class",student.ClassName); command.Parameters.AddWithValue("@section",student.Section); command.Parameters.AddWithValue("@roll",student.RollNumber); command.Parameters.AddWithValue("@parent",student.ParentName); command.Parameters.AddWithValue("@phone",student.ParentPhone); command.Parameters.AddWithValue("@email",student.ParentEmail); command.Parameters.AddWithValue("@dob",student.DateOfBirth); command.Parameters.AddWithValue("@status",student.Status); await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateStudentAsync(StudentDetails student)
    {
        const string sql = "UPDATE students SET full_name=@name,class_name=@class,section=@section,roll_number=@roll,parent_name=@parent,parent_phone=@phone,parent_email=@email,date_of_birth=@dob,status=@status WHERE id=@id";
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection);
        command.Parameters.AddWithValue("@id",student.Id); command.Parameters.AddWithValue("@name",student.FullName); command.Parameters.AddWithValue("@class",student.ClassName); command.Parameters.AddWithValue("@section",student.Section); command.Parameters.AddWithValue("@roll",student.RollNumber); command.Parameters.AddWithValue("@parent",student.ParentName); command.Parameters.AddWithValue("@phone",student.ParentPhone); command.Parameters.AddWithValue("@email",student.ParentEmail); command.Parameters.AddWithValue("@dob",student.DateOfBirth); command.Parameters.AddWithValue("@status",student.Status); await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteStudentAsync(int id) => await ExecuteAsync("DELETE FROM students WHERE id=@id", id);

    public async Task<List<Teacher>> GetTeachersAsync(string? search)
    {
        const string sql = "SELECT id,employee_id,full_name,phone,email,subject,joining_date,status,qualifications FROM teachers WHERE @search='' OR full_name LIKE CONCAT('%',@search,'%') OR employee_id LIKE CONCAT('%',@search,'%') OR subject LIKE CONCAT('%',@search,'%') ORDER BY full_name";
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection); command.Parameters.AddWithValue("@search",search?.Trim()??""); await using var reader=await command.ExecuteReaderAsync(); var teachers=new List<Teacher>(); while(await reader.ReadAsync()) teachers.Add(MapTeacher(reader)); return teachers;
    }

    public async Task<Teacher?> GetTeacherAsync(int id)
    {
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand("SELECT id,employee_id,full_name,phone,email,subject,joining_date,status,qualifications FROM teachers WHERE id=@id",connection); command.Parameters.AddWithValue("@id",id); await using var reader=await command.ExecuteReaderAsync(); return await reader.ReadAsync()?MapTeacher(reader):null;
    }

    public async Task CreateTeacherAsync(Teacher teacher)
    {
        await using var connection = connectionFactory.CreateConnection(); 
        await connection.OpenAsync(); 
        using var transaction = await connection.BeginTransactionAsync();
        
        try
        {
            const string sql = "INSERT INTO teachers (employee_id,full_name,phone,email,subject,joining_date,status,qualifications) VALUES (@emp,@name,@phone,@email,@subject,@joining,@status,@qualifications)";
            await using var command=new MySqlCommand(sql,connection,transaction);
            command.Parameters.AddWithValue("@emp",teacher.EmployeeId); 
            command.Parameters.AddWithValue("@name",teacher.FullName); 
            command.Parameters.AddWithValue("@phone",teacher.Phone); 
            command.Parameters.AddWithValue("@email",teacher.Email); 
            command.Parameters.AddWithValue("@subject",teacher.Subject); 
            command.Parameters.AddWithValue("@joining",teacher.JoiningDate); 
            command.Parameters.AddWithValue("@status",teacher.Status); 
            command.Parameters.AddWithValue("@qualifications",teacher.Qualifications); 
            await command.ExecuteNonQueryAsync();

            string defaultPasswordHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("teacher123")));
            const string sqlUser = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Teacher')";
            await using var cmdUser = new MySqlCommand(sqlUser, connection, transaction);
            cmdUser.Parameters.AddWithValue("@u", teacher.EmployeeId);
            cmdUser.Parameters.AddWithValue("@p", defaultPasswordHash);
            await cmdUser.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateTeacherAsync(Teacher teacher)
    {
        const string sql="UPDATE teachers SET full_name=@name,phone=@phone,email=@email,subject=@subject,joining_date=@joining,status=@status,qualifications=@qualifications WHERE id=@id";
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection); command.Parameters.AddWithValue("@id",teacher.Id); command.Parameters.AddWithValue("@name",teacher.FullName); command.Parameters.AddWithValue("@phone",teacher.Phone); command.Parameters.AddWithValue("@email",teacher.Email); command.Parameters.AddWithValue("@subject",teacher.Subject); command.Parameters.AddWithValue("@joining",teacher.JoiningDate); command.Parameters.AddWithValue("@status",teacher.Status); command.Parameters.AddWithValue("@qualifications",teacher.Qualifications); await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteTeacherAsync(int id) => await ExecuteAsync("DELETE FROM teachers WHERE id=@id", id);
    public async Task SetAdmissionsOpenAsync(bool isOpen)
    {
        const string sql="INSERT INTO school_settings(setting_key,setting_value) VALUES('AdmissionsOpen',@value) ON DUPLICATE KEY UPDATE setting_value=@value";
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection); command.Parameters.AddWithValue("@value",isOpen?"true":"false"); await command.ExecuteNonQueryAsync();
    }

    public async Task RecordFeePaymentAsync(int studentFeeId, decimal amount, string? method, string? notes)
    {
        await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync();
        const string insertSql = "INSERT INTO fee_payments (student_fee_id, amount, payment_method, notes) VALUES (@feeId, @amount, @method, @notes)";
        await using var insertCmd = new MySqlCommand(insertSql, connection);
        insertCmd.Parameters.AddWithValue("@feeId", studentFeeId); insertCmd.Parameters.AddWithValue("@amount", amount); insertCmd.Parameters.AddWithValue("@method", method ?? ""); insertCmd.Parameters.AddWithValue("@notes", notes ?? "");
        await insertCmd.ExecuteNonQueryAsync();

        const string updateSql = "UPDATE student_fees SET paid_amount = paid_amount + @amount, status = CASE WHEN paid_amount + @amount >= fee_amount THEN 'Paid' WHEN paid_amount + @amount > 0 THEN 'Partially Paid' ELSE status END, payment_date = CURRENT_DATE WHERE id = @feeId";
        await using var updateCmd = new MySqlCommand(updateSql, connection);
        updateCmd.Parameters.AddWithValue("@feeId", studentFeeId); updateCmd.Parameters.AddWithValue("@amount", amount);
        await updateCmd.ExecuteNonQueryAsync();
    }

    private async Task ExecuteAsync(string sql,int id) { await using var connection=connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command=new MySqlCommand(sql,connection); command.Parameters.AddWithValue("@id",id); await command.ExecuteNonQueryAsync(); }
    private static StudentListItem MapStudent(MySqlDataReader r) { var due=r.GetDecimal(8); return new StudentListItem { Id=r.GetInt32(0),AdmissionNumber=r.GetString(1),FullName=r.GetString(2),ClassName=r.GetString(3),Section=r.GetString(4),RollNumber=r.GetString(5),ParentPhone=r.GetString(6),Status=r.GetString(7),DueAmount=due,FeeStatus=due==0?"No dues":"Due" }; }
    private static Teacher MapTeacher(MySqlDataReader r) => new() { Id=r.GetInt32(0),EmployeeId=r.GetString(1),FullName=r.GetString(2),Phone=r.GetString(3),Email=r.IsDBNull(4)?"":r.GetString(4),Subject=r.GetString(5),JoiningDate=r.IsDBNull(6)?null:r.GetDateTime(6),Status=r.GetString(7),Qualifications=r.IsDBNull(8)?"":r.GetString(8) };

    // --- EXAM MANAGEMENT & RESULT ENGINE ---

    public async Task<List<AdmissionExam>> GetExamsAsync()
    {
        var list = new List<AdmissionExam>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM admission_exams", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new AdmissionExam
            {
                Id = reader.GetInt32("id"),
                Name = reader.GetString("name"),
                AcademicYear = reader.GetString("academic_year"),
                ClassName = reader.GetString("class_name"),
                ExamDate = reader.GetDateTime("exam_date"),
                StartTime = reader.GetTimeSpan("start_time"),
                EndTime = reader.GetTimeSpan("end_time"),
                DurationMinutes = reader.GetInt32("duration_minutes"),
                TotalMarks = reader.GetDecimal("total_marks"),
                PassingMethod = reader.GetString("passing_method"),
                PassingValue = reader.GetDecimal("passing_value"),
                AvailableSeats = reader.GetInt32("available_seats"),
                RegistrationStart = reader.GetDateTime("registration_start"),
                RegistrationEnd = reader.GetDateTime("registration_end"),
                ResultDeclarationDatetime = reader.IsDBNull(reader.GetOrdinal("result_declaration_datetime")) ? null : reader.GetDateTime("result_declaration_datetime"),
                AllowLateEntry = reader.GetBoolean("allow_late_entry"),
                LateEntryWindowMinutes = reader.GetInt32("late_entry_window_minutes"),
                AnswerKeyReleaseDatetime = reader.IsDBNull(reader.GetOrdinal("answer_key_release_datetime")) ? null : reader.GetDateTime("answer_key_release_datetime"),
                Status = reader.GetString("status")
            });
        }
        return list;
    }

    public async Task CreateExamAsync(AdmissionExam exam)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"INSERT INTO admission_exams (name, academic_year, class_name, exam_date, start_time, end_time, duration_minutes, total_marks, passing_method, passing_value, available_seats, registration_start, registration_end, result_declaration_datetime, allow_late_entry, late_entry_window_minutes, answer_key_release_datetime, status)
                             VALUES (@nm, @ay, @cn, @ed, @st, @et, @dm, @tm, @pm, @pv, @as, @rs, @re, @rd, @ale, @lew, @akr, @stat)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@nm", exam.Name);
        cmd.Parameters.AddWithValue("@ay", exam.AcademicYear);
        cmd.Parameters.AddWithValue("@cn", exam.ClassName);
        cmd.Parameters.AddWithValue("@ed", exam.ExamDate);
        cmd.Parameters.AddWithValue("@st", exam.StartTime);
        cmd.Parameters.AddWithValue("@et", exam.EndTime);
        cmd.Parameters.AddWithValue("@dm", exam.DurationMinutes);
        cmd.Parameters.AddWithValue("@tm", exam.TotalMarks);
        cmd.Parameters.AddWithValue("@pm", exam.PassingMethod);
        cmd.Parameters.AddWithValue("@pv", exam.PassingValue);
        cmd.Parameters.AddWithValue("@as", exam.AvailableSeats);
        cmd.Parameters.AddWithValue("@rs", exam.RegistrationStart);
        cmd.Parameters.AddWithValue("@re", exam.RegistrationEnd);
        cmd.Parameters.AddWithValue("@rd", exam.ResultDeclarationDatetime);
        cmd.Parameters.AddWithValue("@ale", exam.AllowLateEntry);
        cmd.Parameters.AddWithValue("@lew", exam.LateEntryWindowMinutes);
        cmd.Parameters.AddWithValue("@akr", exam.AnswerKeyReleaseDatetime);
        cmd.Parameters.AddWithValue("@stat", exam.Status);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<AdmissionExam?> GetExamByIdAsync(int examId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT * FROM admission_exams WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@id", examId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new AdmissionExam
            {
                Id = reader.GetInt32("id"),
                Name = reader.GetString("name"),
                AcademicYear = reader.GetString("academic_year"),
                ClassName = reader.GetString("class_name"),
                ExamDate = reader.GetDateTime("exam_date"),
                StartTime = reader.GetTimeSpan("start_time"),
                EndTime = reader.GetTimeSpan("end_time"),
                DurationMinutes = reader.GetInt32("duration_minutes"),
                TotalMarks = reader.GetDecimal("total_marks"),
                PassingMethod = reader.GetString("passing_method"),
                PassingValue = reader.GetDecimal("passing_value"),
                AvailableSeats = reader.GetInt32("available_seats"),
                RegistrationStart = reader.GetDateTime("registration_start"),
                RegistrationEnd = reader.GetDateTime("registration_end"),
                ResultDeclarationDatetime = reader.IsDBNull(reader.GetOrdinal("result_declaration_datetime")) ? null : reader.GetDateTime("result_declaration_datetime"),
                AllowLateEntry = reader.GetBoolean("allow_late_entry"),
                LateEntryWindowMinutes = reader.GetInt32("late_entry_window_minutes"),
                AnswerKeyReleaseDatetime = reader.IsDBNull(reader.GetOrdinal("answer_key_release_datetime")) ? null : reader.GetDateTime("answer_key_release_datetime"),
                Status = reader.GetString("status")
            };
        }
        return null;
    }

    public async Task EvaluateExamResultsAsync(int examId)
    {
        var exam = await GetExamByIdAsync(examId);
        if (exam == null) return;

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        // 1. Fetch all attempts that have marks submitted
        var attemptsSql = @"SELECT a.id, ea.marks_obtained 
                            FROM exam_applications a
                            JOIN exam_attempts ea ON a.id = ea.application_id
                            WHERE a.exam_id = @id AND ea.marks_obtained IS NOT NULL";
        
        await using var cmd = new MySqlCommand(attemptsSql, conn);
        cmd.Parameters.AddWithValue("@id", examId);
        
        var attempts = new List<(int AppId, decimal Marks)>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            attempts.Add((reader.GetInt32("id"), reader.GetDecimal("marks_obtained")));
        }
        await reader.CloseAsync();

        // 2. Rank them by marks descending
        var ranked = attempts.OrderByDescending(a => a.Marks).ToList();
        
        // 3. Evaluate Qualification
        using var transaction = await conn.BeginTransactionAsync();
        try 
        {
            int currentRank = 1;
            for (int i = 0; i < ranked.Count; i++)
            {
                if (i > 0 && ranked[i].Marks < ranked[i - 1].Marks) currentRank = i + 1;
                
                var percentage = (ranked[i].Marks / exam.TotalMarks) * 100m;
                bool qualified = false;

                if (exam.PassingMethod == "MinimumPercentage") qualified = percentage >= exam.PassingValue;
                else if (exam.PassingMethod == "TopN") qualified = currentRank <= (int)exam.PassingValue;
                else if (exam.PassingMethod == "TopPercentage") qualified = currentRank <= (ranked.Count * (exam.PassingValue / 100m));
                else if (exam.PassingMethod == "MinimumPlusSeats") qualified = percentage >= exam.PassingValue && currentRank <= exam.AvailableSeats;

                string status = qualified ? "Qualified" : "NotQualified";

                const string updateAttempt = "UPDATE exam_attempts SET exam_rank = @rank, percentage = @pct WHERE application_id = @appId";
                await using var cmdAttempt = new MySqlCommand(updateAttempt, conn, transaction);
                cmdAttempt.Parameters.AddWithValue("@rank", currentRank);
                cmdAttempt.Parameters.AddWithValue("@pct", percentage);
                cmdAttempt.Parameters.AddWithValue("@appId", ranked[i].AppId);
                await cmdAttempt.ExecuteNonQueryAsync();

                const string updateApp = "UPDATE exam_applications SET status = @st WHERE id = @appId";
                await using var cmdApp = new MySqlCommand(updateApp, conn, transaction);
                cmdApp.Parameters.AddWithValue("@st", status);
                cmdApp.Parameters.AddWithValue("@appId", ranked[i].AppId);
                await cmdApp.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
        }
        catch 
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
    public async Task<List<ExamResultViewModel>> GetExamResultsAsync(int examId)
    {
        var list = new List<ExamResultViewModel>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"SELECT 
                                COALESCE(ea.exam_rank, 0) as rank,
                                s.full_name,
                                a.application_number,
                                e.class_name,
                                ea.marks_obtained,
                                e.total_marks,
                                ea.percentage,
                                a.status as app_status,
                                COALESCE(ao.status, '') as offer_status
                             FROM exam_applications a
                             JOIN students s ON a.student_id = s.id
                             JOIN admission_exams e ON a.exam_id = e.id
                             LEFT JOIN exam_attempts ea ON a.id = ea.application_id
                             LEFT JOIN admission_offers ao ON a.id = ao.application_id
                             WHERE a.exam_id = @id
                             ORDER BY ea.exam_rank ASC, ea.marks_obtained DESC";
                             
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", examId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new ExamResultViewModel
            {
                Rank = reader.GetInt32("rank"),
                StudentName = reader.GetString("full_name"),
                ApplicationNumber = reader.GetString("application_number"),
                ClassName = reader.GetString("class_name"),
                MarksObtained = reader.IsDBNull(reader.GetOrdinal("marks_obtained")) ? null : reader.GetDecimal("marks_obtained"),
                TotalMarks = reader.GetDecimal("total_marks"),
                Percentage = reader.IsDBNull(reader.GetOrdinal("percentage")) ? null : reader.GetDecimal("percentage"),
                ResultStatus = reader.GetString("app_status"),
                AdmissionStatus = reader.GetString("offer_status")
            });
        }
        return list;
    }

    public async Task<List<StudentExamResultViewModel>> GetStudentExamResultsAsync(int studentId)
    {
        var list = new List<StudentExamResultViewModel>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"SELECT 
                                e.id as exam_id,
                                a.id as application_id,
                                e.name as exam_name,
                                a.application_number,
                                e.exam_date,
                                e.result_declaration_datetime,
                                ea.marks_obtained,
                                e.total_marks,
                                ea.percentage,
                                COALESCE(ea.exam_rank, 0) as rank,
                                a.status as app_status,
                                COALESCE(ao.status, '') as offer_status
                             FROM exam_applications a
                             JOIN admission_exams e ON a.exam_id = e.id
                             LEFT JOIN exam_attempts ea ON a.id = ea.application_id
                             LEFT JOIN admission_offers ao ON a.id = ao.application_id
                             WHERE a.student_id = @id";
                             
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", studentId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new StudentExamResultViewModel
            {
                ExamId = reader.GetInt32("exam_id"),
                ApplicationId = reader.GetInt32("application_id"),
                ExamName = reader.GetString("exam_name"),
                ApplicationNumber = reader.GetString("application_number"),
                ExamDate = reader.GetDateTime("exam_date"),
                ResultDeclarationDatetime = reader.IsDBNull(reader.GetOrdinal("result_declaration_datetime")) ? null : reader.GetDateTime("result_declaration_datetime"),
                MarksObtained = reader.IsDBNull(reader.GetOrdinal("marks_obtained")) ? null : reader.GetDecimal("marks_obtained"),
                TotalMarks = reader.GetDecimal("total_marks"),
                Percentage = reader.IsDBNull(reader.GetOrdinal("percentage")) ? null : reader.GetDecimal("percentage"),
                Rank = reader.GetInt32("rank"),
                ResultStatus = reader.GetString("app_status"),
                AdmissionStatus = reader.GetString("offer_status")
            });
        }
        return list;
    }

    public async Task<string> RegisterForExamAsync(int examId, string fullName, DateTime dateOfBirth, string className)
    {
        string appNumber = "APP" + DateTime.Now.ToString("yyyyMMdd") + new Random().Next(1000, 9999);
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try 
        {
            const string sqlStudent = @"INSERT INTO students (admission_number, full_name, class_name, section, roll_number, parent_name, parent_phone, date_of_birth, status) 
                                        VALUES (@adm, @name, @cls, 'A', 'TBD', 'TBD', 'TBD', @dob, 'Inactive')";
            await using var cmdStudent = new MySqlCommand(sqlStudent, connection, transaction);
            cmdStudent.Parameters.AddWithValue("@adm", appNumber);
            cmdStudent.Parameters.AddWithValue("@name", fullName);
            cmdStudent.Parameters.AddWithValue("@cls", className);
            cmdStudent.Parameters.AddWithValue("@dob", dateOfBirth);
            await cmdStudent.ExecuteNonQueryAsync();
            long newStudentId = cmdStudent.LastInsertedId;

            const string sqlApp = "INSERT INTO exam_applications (student_id, exam_id, application_number, status) VALUES (@sid, @eid, @appNum, 'Registered')";
            await using var cmdApp = new MySqlCommand(sqlApp, connection, transaction);
            cmdApp.Parameters.AddWithValue("@sid", newStudentId);
            cmdApp.Parameters.AddWithValue("@eid", examId);
            cmdApp.Parameters.AddWithValue("@appNum", appNumber);
            await cmdApp.ExecuteNonQueryAsync();
            long newAppId = cmdApp.LastInsertedId;

            const string sqlAttempt = "INSERT INTO exam_attempts (application_id, attempt_status) VALUES (@aid, 'Pending')";
            await using var cmdAttempt = new MySqlCommand(sqlAttempt, connection, transaction);
            cmdAttempt.Parameters.AddWithValue("@aid", newAppId);
            await cmdAttempt.ExecuteNonQueryAsync();

            string defaultPasswordHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("student123")));
            const string sqlUser = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Student')";
            await using var cmdUser = new MySqlCommand(sqlUser, connection, transaction);
            cmdUser.Parameters.AddWithValue("@u", appNumber);
            cmdUser.Parameters.AddWithValue("@p", defaultPasswordHash);
            await cmdUser.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return appNumber;
        }
        catch 
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<ExamQuestion>> GetExamQuestionsAsync(int examId)
    {
        var list = new List<ExamQuestion>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM exam_questions WHERE exam_id = @id ORDER BY order_index ASC";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", examId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new ExamQuestion
            {
                Id = reader.GetInt32("id"),
                ExamId = reader.GetInt32("exam_id"),
                QuestionText = reader.GetString("question_text"),
                QuestionType = reader.GetString("question_type"),
                OptionA = reader.GetString("option_a"),
                OptionB = reader.GetString("option_b"),
                OptionC = reader.GetString("option_c"),
                OptionD = reader.GetString("option_d"),
                CorrectOption = reader.GetString("correct_option"),
                Marks = reader.GetDecimal("marks"),
                Difficulty = reader.IsDBNull(reader.GetOrdinal("difficulty")) ? null : reader.GetString("difficulty"),
                OrderIndex = reader.GetInt32("order_index")
            });
        }
        return list;
    }

    public async Task SaveExamQuestionsAsync(int examId, List<ExamQuestion> questions)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        using var transaction = await conn.BeginTransactionAsync();
        try 
        {
            // First delete existing questions for this exam to completely replace them
            const string deleteSql = "DELETE FROM exam_questions WHERE exam_id = @id";
            await using var cmdDel = new MySqlCommand(deleteSql, conn, transaction);
            cmdDel.Parameters.AddWithValue("@id", examId);
            await cmdDel.ExecuteNonQueryAsync();

            const string insertSql = @"INSERT INTO exam_questions 
                                     (exam_id, question_text, question_type, option_a, option_b, option_c, option_d, correct_option, marks, difficulty, order_index)
                                     VALUES (@e, @qt, @type, @oa, @ob, @oc, @od, @co, @m, @d, @oi)";

            for (int i = 0; i < questions.Count; i++)
            {
                var q = questions[i];
                await using var cmdIns = new MySqlCommand(insertSql, conn, transaction);
                cmdIns.Parameters.AddWithValue("@e", examId);
                cmdIns.Parameters.AddWithValue("@qt", q.QuestionText);
                cmdIns.Parameters.AddWithValue("@type", q.QuestionType);
                cmdIns.Parameters.AddWithValue("@oa", q.OptionA);
                cmdIns.Parameters.AddWithValue("@ob", q.OptionB);
                cmdIns.Parameters.AddWithValue("@oc", q.OptionC);
                cmdIns.Parameters.AddWithValue("@od", q.OptionD);
                cmdIns.Parameters.AddWithValue("@co", q.CorrectOption);
                cmdIns.Parameters.AddWithValue("@m", q.Marks);
                cmdIns.Parameters.AddWithValue("@d", (object?)q.Difficulty ?? DBNull.Value);
                cmdIns.Parameters.AddWithValue("@oi", i);
                await cmdIns.ExecuteNonQueryAsync();
            }

            // Update exam total marks based on new questions sum
            const string updateTotal = "UPDATE admission_exams SET total_marks = (SELECT COALESCE(SUM(marks), 0) FROM exam_questions WHERE exam_id = @id) WHERE id = @id";
            await using var cmdTotal = new MySqlCommand(updateTotal, conn, transaction);
            cmdTotal.Parameters.AddWithValue("@id", examId);
            await cmdTotal.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task StartExamAttemptAsync(int applicationId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE exam_attempts SET attempt_status = 'InProgress', start_time = NOW() WHERE application_id = @aid AND attempt_status = 'Pending'";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@aid", applicationId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SubmitExamAttemptAsync(int attemptId, List<ExamStudentAnswer> answers)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        using var transaction = await conn.BeginTransactionAsync();
        
        try 
        {
            // First lock the attempt to prevent further submissions
            const string sqlLock = "UPDATE exam_attempts SET attempt_status = 'Completed', submission_time = NOW() WHERE id = @id AND attempt_status = 'InProgress'";
            await using var cmdLock = new MySqlCommand(sqlLock, conn, transaction);
            cmdLock.Parameters.AddWithValue("@id", attemptId);
            var rows = await cmdLock.ExecuteNonQueryAsync();
            
            if (rows == 0) throw new InvalidOperationException("Attempt is not InProgress or does not exist.");

            const string sqlInsert = @"INSERT INTO exam_student_answers (attempt_id, question_id, selected_option, is_correct, marks_awarded) 
                                       VALUES (@aid, @qid, @sel, @isc, @ma)";
            
            foreach(var ans in answers)
            {
                await using var cmdIns = new MySqlCommand(sqlInsert, conn, transaction);
                cmdIns.Parameters.AddWithValue("@aid", attemptId);
                cmdIns.Parameters.AddWithValue("@qid", ans.QuestionId);
                cmdIns.Parameters.AddWithValue("@sel", ans.SelectedOption);
                cmdIns.Parameters.AddWithValue("@isc", ans.IsCorrect);
                cmdIns.Parameters.AddWithValue("@ma", ans.MarksAwarded);
                await cmdIns.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch 
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<int> CreatePaymentTransactionAsync(PaymentTransaction pt)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"INSERT INTO payment_transactions 
                            (student_id, application_id, razorpay_order_id, amount, currency, payment_purpose, status, reference_id) 
                            VALUES (@sid, @aid, @rzpOrder, @amt, @cur, @purp, 'Pending', @ref);
                            SELECT LAST_INSERT_ID();";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sid", pt.StudentId.HasValue ? (object)pt.StudentId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@aid", pt.ApplicationId.HasValue ? (object)pt.ApplicationId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@rzpOrder", pt.RazorpayOrderId);
        cmd.Parameters.AddWithValue("@amt", pt.Amount);
        cmd.Parameters.AddWithValue("@cur", pt.Currency);
        cmd.Parameters.AddWithValue("@purp", pt.PaymentPurpose);
        cmd.Parameters.AddWithValue("@ref", pt.ReferenceId ?? (object)DBNull.Value);
        
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<PaymentTransaction?> GetPaymentByOrderIdAsync(string orderId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM payment_transactions WHERE razorpay_order_id = @oid";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@oid", orderId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new PaymentTransaction
            {
                Id = reader.GetInt32("id"),
                StudentId = reader.IsDBNull(reader.GetOrdinal("student_id")) ? null : reader.GetInt32("student_id"),
                ApplicationId = reader.IsDBNull(reader.GetOrdinal("application_id")) ? null : reader.GetInt32("application_id"),
                RazorpayOrderId = reader.GetString("razorpay_order_id"),
                RazorpayPaymentId = reader.IsDBNull(reader.GetOrdinal("razorpay_payment_id")) ? null : reader.GetString("razorpay_payment_id"),
                Amount = reader.GetDecimal("amount"),
                Currency = reader.GetString("currency"),
                PaymentPurpose = reader.GetString("payment_purpose"),
                Status = reader.GetString("status"),
                ReferenceId = reader.IsDBNull(reader.GetOrdinal("reference_id")) ? null : reader.GetString("reference_id")
            };
        }
        return null;
    }

    public async Task UpdatePaymentSuccessAsync(int id, string paymentId, string signature)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE payment_transactions SET status = 'Paid', razorpay_payment_id = @pid, signature = @sig, paid_at = NOW() WHERE id = @id AND status = 'Pending'";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@pid", paymentId);
        cmd.Parameters.AddWithValue("@sig", signature);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<SchoolManagement.Models.StaffUser>> GetStaffListAsync() { var res = new List<SchoolManagement.Models.StaffUser>(); await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("SELECT id, username, role FROM users WHERE role IN ('Staff', 'Admin')", conn); using var reader = await cmd.ExecuteReaderAsync(); while(await reader.ReadAsync()) { res.Add(new SchoolManagement.Models.StaffUser { Id = reader.GetInt32(0), Username = reader.GetString(1), Role = reader.GetString(2) }); } return res; }

    public async Task CreateStaffAsync(string username, string password, string fullName, string email) { await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Staff')", conn); var p = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password))); cmd.Parameters.AddWithValue("@u", username); cmd.Parameters.AddWithValue("@p", p); await cmd.ExecuteNonQueryAsync(); }

    public async Task DeleteStaffAsync(int id) { await ExecuteAsync("DELETE FROM users WHERE id=@id AND role='Staff'", id); }
}
