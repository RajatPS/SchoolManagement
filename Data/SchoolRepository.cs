using MySqlConnector;
using SchoolManagement.Models;
using System.Security.Cryptography;
using System.Text;

namespace SchoolManagement.Data;

public sealed class SchoolRepository(MySqlConnectionFactory connectionFactory)
{
    private async Task<int> ExecuteAsync(string sql, params object[] values)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        for (int i = 0; i < values.Length; i++)
        {
            cmd.Parameters.AddWithValue($"@p{i}", values[i]);
            if (sql.Contains("@id") && values.Length == 1)
            {
                cmd.Parameters.AddWithValue("@id", values[0]);
            }
        }
        return await cmd.ExecuteNonQueryAsync();
    }

    private static StudentListItem MapStudent(MySqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        AdmissionNumber = reader.GetString(1),
        FullName = reader.GetString(2),
        ClassName = reader.GetString(3),
        Section = reader.GetString(4),
        RollNumber = reader.GetString(5),
        ParentPhone = reader.GetString(6),
        Status = reader.GetString(7),
        DueAmount = reader.GetDecimal(8),
        DueMonths = reader.GetInt32(9)
    };

    private static Teacher MapTeacher(MySqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        EmployeeId = reader.GetString(1),
        FullName = reader.GetString(2),
        Phone = reader.GetString(3),
        Email = reader.GetString(4),
        Subject = reader.GetString(5),
        JoiningDate = reader.GetDateTime(6),
        Status = reader.GetString(7),
        Qualifications = reader.IsDBNull(8) ? "" : reader.GetString(8)
    };

    // ==========================================
    // 1. AUTHENTICATION & USERS
    // ==========================================
    public async Task<string?> AuthenticateUserAsync(string username, string passwordHash)
    {
        const string sql = "SELECT role FROM users WHERE (username=@u OR email=@u) AND password_hash=@p LIMIT 1";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@u", username);
        command.Parameters.AddWithValue("@p", passwordHash);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync()) return reader.GetString(0);
        return null;
    }

    public async Task<(string Role, string Username, string? Email)?> AuthenticateUserFullAsync(string usernameOrEmail, string passwordHash)
    {
        const string sql = "SELECT role, username, email FROM users WHERE (username=@u OR email=@u) AND password_hash=@p LIMIT 1";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@u", usernameOrEmail);
        command.Parameters.AddWithValue("@p", passwordHash);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return (reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2));
        }
        return null;
    }

    public async Task<bool> UserExistsAsync(string username)
    {
        const string sql = "SELECT COUNT(1) FROM users WHERE username=@u";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@u", username);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        const string sql = "SELECT COUNT(1) FROM users WHERE email=@e";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@e", email);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }

    public async Task CreateUserAsync(string username, string passwordHash, string role)
    {
        const string sql = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, @r)";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@u", username);
        command.Parameters.AddWithValue("@p", passwordHash);
        command.Parameters.AddWithValue("@r", role);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<string> RegisterNewStudentAsync(string fullName, string email, string passwordHash)
    {
        string admNumber = "ADM" + DateTime.Now.ToString("yyyyMMdd") + Random.Shared.Next(1000, 9999);
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            const string sqlStudent = @"INSERT INTO students (admission_number, full_name, class_name, section, roll_number, parent_name, parent_phone, parent_email, status) 
                                        VALUES (@adm, @name, 'Class 1', 'A', 'TBD', 'TBD', 'TBD', @email, 'Active')";
            await using var cmdStudent = new MySqlCommand(sqlStudent, connection, transaction);
            cmdStudent.Parameters.AddWithValue("@adm", admNumber);
            cmdStudent.Parameters.AddWithValue("@name", fullName);
            cmdStudent.Parameters.AddWithValue("@email", email);
            await cmdStudent.ExecuteNonQueryAsync();

            const string sqlUser = "INSERT INTO users (username, email, password_hash, role) VALUES (@u, @e, @p, 'Student')";
            await using var cmdUser = new MySqlCommand(sqlUser, connection, transaction);
            cmdUser.Parameters.AddWithValue("@u", admNumber);
            cmdUser.Parameters.AddWithValue("@e", email);
            cmdUser.Parameters.AddWithValue("@p", passwordHash);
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

    // ==========================================
    // 2. DASHBOARD & CONTACT
    // ==========================================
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
              (SELECT setting_value = 'true' FROM school_settings WHERE setting_key = 'AdmissionsOpen' LIMIT 1),
              (SELECT setting_value FROM school_settings WHERE setting_key = 'AdmissionDeadline' LIMIT 1),
              (SELECT COUNT(*) FROM admission_applications);
            """;
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        bool admissionsOpen = !reader.IsDBNull(5) && reader.GetBoolean(5);
        DateTime? deadline = null;
        if (!reader.IsDBNull(6))
        {
            var dlStr = reader.GetString(6);
            if (!string.IsNullOrWhiteSpace(dlStr) && DateTime.TryParse(dlStr, out var parsedDl))
            {
                deadline = parsedDl;
                if (DateTime.Now > parsedDl)
                {
                    admissionsOpen = false;
                }
            }
        }

        int totalApplications = reader.IsDBNull(7) ? 0 : reader.GetInt32(7);

        return new AdminDashboard
        {
            TotalStudents = reader.GetInt32(0),
            TotalTeachers = reader.GetInt32(1),
            StudentsWithDue = reader.GetInt32(2),
            TotalDueAmount = reader.GetDecimal(3),
            ThisMonthCollection = reader.GetDecimal(4),
            AdmissionsOpen = admissionsOpen,
            AdmissionDeadline = deadline,
            TotalAdmissionApplications = totalApplications
        };
    }

    public async Task SetAdmissionsOpenAsync(bool isOpen, DateTime? deadline = null)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            INSERT INTO school_settings (setting_key, setting_value) VALUES ('AdmissionsOpen', @val)
            ON DUPLICATE KEY UPDATE setting_value = @val;
            INSERT INTO school_settings (setting_key, setting_value) VALUES ('AdmissionDeadline', @dl)
            ON DUPLICATE KEY UPDATE setting_value = @dl;";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@val", isOpen ? "true" : "false");
        cmd.Parameters.AddWithValue("@dl", deadline.HasValue ? deadline.Value.ToString("yyyy-MM-dd HH:mm:ss") : "");
        await cmd.ExecuteNonQueryAsync();
    }

    // ==========================================
    // 3. STUDENTS MANAGEMENT
    // ==========================================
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
        const string sql = "SELECT id,admission_number,full_name,class_name,section,roll_number,parent_phone,status,parent_name,parent_email,date_of_birth,uses_bus,bus_fee,uses_boarding,boarding_fee,other_fee FROM students WHERE id=@id";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection); command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(); if (!await reader.ReadAsync()) return null;
        return MapStudentDetails(reader);
    }

    public async Task<StudentDetails?> GetStudentByAdmissionNumberAsync(string identifier)
    {
        const string sql = "SELECT id,admission_number,full_name,class_name,section,roll_number,parent_phone,status,parent_name,parent_email,date_of_birth,uses_bus,bus_fee,uses_boarding,boarding_fee,other_fee FROM students WHERE (admission_number=@adm OR parent_email=@adm) AND status='Active' LIMIT 1";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using (var command = new MySqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("@adm", identifier);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapStudentDetails(reader);
            }
        }

        if (identifier.Equals("student", StringComparison.OrdinalIgnoreCase))
        {
            const string fallbackSql = "SELECT id,admission_number,full_name,class_name,section,roll_number,parent_phone,status,parent_name,parent_email,date_of_birth,uses_bus,bus_fee,uses_boarding,boarding_fee,other_fee FROM students WHERE status='Active' ORDER BY id ASC LIMIT 1";
            await using var fallbackCmd = new MySqlCommand(fallbackSql, connection);
            await using var rdr = await fallbackCmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
            {
                return MapStudentDetails(rdr);
            }
        }

        return null;
    }

    public async Task<StudentDetails?> VerifyStudentForSignupAsync(string rollNumber, string className, string phone)
    {
        const string sql = "SELECT id,admission_number,full_name,class_name,section,roll_number,parent_phone,status,parent_name,parent_email,date_of_birth,uses_bus,bus_fee,uses_boarding,boarding_fee,other_fee FROM students WHERE roll_number=@roll AND class_name=@class AND parent_phone=@phone AND status='Active'";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@roll", rollNumber);
        command.Parameters.AddWithValue("@class", className);
        command.Parameters.AddWithValue("@phone", phone);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapStudentDetails(reader);
        }
        return null;
    }

    private static StudentDetails MapStudentDetails(MySqlDataReader reader)
    {
        return new StudentDetails
        {
            Id = reader.GetInt32(0),
            AdmissionNumber = reader.GetString(1),
            FullName = reader.GetString(2),
            ClassName = reader.GetString(3),
            Section = reader.GetString(4),
            RollNumber = reader.GetString(5),
            ParentPhone = reader.GetString(6),
            Status = reader.GetString(7),
            ParentName = reader.GetString(8),
            ParentEmail = reader.IsDBNull(9) ? "" : reader.GetString(9),
            DateOfBirth = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            UsesBus = !reader.IsDBNull(11) && reader.GetBoolean(11),
            BusFee = reader.IsDBNull(12) ? 0m : reader.GetDecimal(12),
            UsesBoarding = !reader.IsDBNull(13) && reader.GetBoolean(13),
            BoardingFee = reader.IsDBNull(14) ? 0m : reader.GetDecimal(14),
            OtherFee = reader.IsDBNull(15) ? 0m : reader.GetDecimal(15)
        };
    }

    public async Task CreateStudentAsync(StudentDetails student)
    {
        const string sql = "INSERT INTO students (admission_number,full_name,class_name,section,roll_number,parent_name,parent_phone,parent_email,date_of_birth,status) VALUES (@admission,@name,@class,@section,@roll,@parent,@phone,@email,@dob,@status)";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@admission", student.AdmissionNumber); command.Parameters.AddWithValue("@name", student.FullName); command.Parameters.AddWithValue("@class", student.ClassName); command.Parameters.AddWithValue("@section", student.Section); command.Parameters.AddWithValue("@roll", student.RollNumber); command.Parameters.AddWithValue("@parent", student.ParentName); command.Parameters.AddWithValue("@phone", student.ParentPhone); command.Parameters.AddWithValue("@email", student.ParentEmail); command.Parameters.AddWithValue("@dob", student.DateOfBirth); command.Parameters.AddWithValue("@status", student.Status); await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateStudentAsync(StudentDetails student)
    {
        const string sql = "UPDATE students SET full_name=@name,class_name=@class,section=@section,roll_number=@roll,parent_name=@parent,parent_phone=@phone,parent_email=@email,date_of_birth=@dob,status=@status WHERE id=@id";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", student.Id); command.Parameters.AddWithValue("@name", student.FullName); command.Parameters.AddWithValue("@class", student.ClassName); command.Parameters.AddWithValue("@section", student.Section); command.Parameters.AddWithValue("@roll", student.RollNumber); command.Parameters.AddWithValue("@parent", student.ParentName); command.Parameters.AddWithValue("@phone", student.ParentPhone); command.Parameters.AddWithValue("@email", student.ParentEmail); command.Parameters.AddWithValue("@dob", student.DateOfBirth); command.Parameters.AddWithValue("@status", student.Status); await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteStudentAsync(int id) => await ExecuteAsync("DELETE FROM students WHERE id=@id", id);

    // ==========================================
    // 4. TEACHERS & STAFF
    // ==========================================
    public async Task<List<Teacher>> GetTeachersAsync(string? search)
    {
        const string sql = "SELECT id,employee_id,full_name,phone,email,subject,joining_date,status,qualifications FROM teachers WHERE @search='' OR full_name LIKE CONCAT('%',@search,'%') OR employee_id LIKE CONCAT('%',@search,'%') OR subject LIKE CONCAT('%',@search,'%') ORDER BY full_name";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection); command.Parameters.AddWithValue("@search", search?.Trim() ?? ""); await using var reader = await command.ExecuteReaderAsync(); var teachers = new List<Teacher>(); while (await reader.ReadAsync()) teachers.Add(MapTeacher(reader)); return teachers;
    }

    public async Task<Teacher?> GetTeacherAsync(int id)
    {
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand("SELECT id,employee_id,full_name,phone,email,subject,joining_date,status,qualifications FROM teachers WHERE id=@id", connection); command.Parameters.AddWithValue("@id", id); await using var reader = await command.ExecuteReaderAsync(); return await reader.ReadAsync() ? MapTeacher(reader) : null;
    }

    public async Task CreateTeacherAsync(Teacher teacher)
    {
        await using var connection = connectionFactory.CreateConnection(); 
        await connection.OpenAsync(); 
        
        try {
            using var cmdAlter = new MySqlCommand("ALTER TABLE users MODIFY COLUMN role VARCHAR(50) NOT NULL DEFAULT 'Staff'", connection);
            await cmdAlter.ExecuteNonQueryAsync();
        } catch { }

        using var transaction = await connection.BeginTransactionAsync();
        try 
        {
            const string sql = "INSERT INTO teachers (employee_id,full_name,phone,email,subject,joining_date,status,qualifications) VALUES (@employee_id,@full_name,@phone,@email,@subject,@joining_date,@status,@qualifications)";
            await using (var command = new MySqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@employee_id", teacher.EmployeeId);
                command.Parameters.AddWithValue("@full_name", teacher.FullName);
                command.Parameters.AddWithValue("@phone", teacher.Phone);
                command.Parameters.AddWithValue("@email", teacher.Email);
                command.Parameters.AddWithValue("@subject", teacher.Subject);
                command.Parameters.AddWithValue("@joining_date", teacher.JoiningDate);
                command.Parameters.AddWithValue("@status", teacher.Status);
                command.Parameters.AddWithValue("@qualifications", teacher.Qualifications);
                await command.ExecuteNonQueryAsync();
            }

            string defaultPassword = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("teacher123")));
            const string userSql = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Teacher') ON DUPLICATE KEY UPDATE password_hash=VALUES(password_hash), role='Teacher'";
            await using (var userCmd = new MySqlCommand(userSql, connection, transaction))
            {
                userCmd.Parameters.AddWithValue("@u", teacher.EmployeeId);
                userCmd.Parameters.AddWithValue("@p", defaultPassword);
                await userCmd.ExecuteNonQueryAsync();
            }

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
        const string sql = "UPDATE teachers SET employee_id=@employee_id,full_name=@full_name,phone=@phone,email=@email,subject=@subject,joining_date=@joining_date,status=@status,qualifications=@qualifications WHERE id=@id";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", teacher.Id); command.Parameters.AddWithValue("@employee_id", teacher.EmployeeId); command.Parameters.AddWithValue("@full_name", teacher.FullName); command.Parameters.AddWithValue("@phone", teacher.Phone); command.Parameters.AddWithValue("@email", teacher.Email); command.Parameters.AddWithValue("@subject", teacher.Subject); command.Parameters.AddWithValue("@joining_date", teacher.JoiningDate); command.Parameters.AddWithValue("@status", teacher.Status); command.Parameters.AddWithValue("@qualifications", teacher.Qualifications); await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteTeacherAsync(int id) => await ExecuteAsync("DELETE FROM teachers WHERE id=@id", id);

    public async Task<List<SchoolManagement.Models.StaffUser>> GetStaffListAsync() { var res = new List<SchoolManagement.Models.StaffUser>(); await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("SELECT id, username, role FROM users WHERE role IN ('Staff', 'Admin')", conn); using var reader = await cmd.ExecuteReaderAsync(); while (await reader.ReadAsync()) { res.Add(new SchoolManagement.Models.StaffUser { Id = reader.GetInt32(0), Username = reader.GetString(1), Role = reader.GetString(2) }); } return res; }
    public async Task<SchoolManagement.Models.StaffUser?> GetStaffAsync(int id) { await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("SELECT id, username, role FROM users WHERE id=@id AND role IN ('Staff', 'Admin')", conn); cmd.Parameters.AddWithValue("@id", id); using var reader = await cmd.ExecuteReaderAsync(); if (await reader.ReadAsync()) { return new SchoolManagement.Models.StaffUser { Id = reader.GetInt32(0), Username = reader.GetString(1), Role = reader.GetString(2) }; } return null; }
    public async Task UpdateStaffAsync(SchoolManagement.Models.StaffUser staff) { await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("UPDATE users SET username=@u, role=@r WHERE id=@id", conn); cmd.Parameters.AddWithValue("@id", staff.Id); cmd.Parameters.AddWithValue("@u", staff.Username); cmd.Parameters.AddWithValue("@r", staff.Role); await cmd.ExecuteNonQueryAsync(); }
    public async Task CreateStaffAsync(string username, string password, string fullName, string email) { await using var conn = connectionFactory.CreateConnection(); await conn.OpenAsync(); using var cmd = new MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Staff')", conn); var p = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password))); cmd.Parameters.AddWithValue("@u", username); cmd.Parameters.AddWithValue("@p", p); await cmd.ExecuteNonQueryAsync(); }
    public async Task DeleteStaffAsync(int id) => await ExecuteAsync("DELETE FROM users WHERE id=@id", id);

    // ==========================================
    // 5. ADMISSION APPLICATIONS & SEPARATION
    // ==========================================
    public async Task<string> SubmitAdmissionAsync(SchoolManagement.Models.AdmissionApplicationModel model, string? birthCertPath, string? aadhaarPath, string? marksheetPath, string? transferCertPath)
    {
        var dashboard = await GetDashboardAsync();
        if (!dashboard.AdmissionsOpen)
        {
            throw new InvalidOperationException("ADMISSIONS_CLOSED");
        }

        string appNumber = $"APP-2026-{Random.Shared.Next(100000, 999999)}";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        // Duplicate detection: same name + DOB + class in same academic session OR same email in same academic session
        const string sqlDup = @"SELECT COUNT(1) FROM admission_applications 
                                WHERE ((full_name=@name AND date_of_birth=@dob AND class_name=@cls) 
                                       OR (email IS NOT NULL AND email <> '' AND email=@email))
                                  AND academic_session=@session 
                                  AND status <> 'Rejected'";
        await using var cmdDup = new MySqlCommand(sqlDup, connection);
        cmdDup.Parameters.AddWithValue("@name", model.FullName);
        cmdDup.Parameters.AddWithValue("@dob", model.DateOfBirth);
        cmdDup.Parameters.AddWithValue("@cls", model.Class);
        cmdDup.Parameters.AddWithValue("@email", model.Email ?? "");
        cmdDup.Parameters.AddWithValue("@session", model.AcademicSession);
        if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
        {
            throw new InvalidOperationException("DUPLICATE_APPLICATION");
        }

        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            const string sqlApp = @"INSERT INTO admission_applications 
                (application_number, full_name, email, phone, date_of_birth, gender, blood_group,
                 father_name, mother_name, relationship_with_student, address, city, state, pin_code,
                 last_school, last_class_completed, percentage, passing_year, class_name, academic_session,
                 english_understanding, birth_certificate_path, aadhaar_path, marksheet_path, transfer_cert_path,
                 status, exam_eligibility_status, user_id, student_id, admission_number)
                VALUES
                (@appNum, @name, @email, @phone, @dob, @gender, @blood,
                 @father, @mother, @rel, @address, @city, @state, @pin,
                 @lschool, @lclass, @perc, @pyear, @cls, @session,
                 @eng, @birthPath, @aadhaarPath, @markPath, @tcPath,
                 'Submitted', 'Eligible', NULL, NULL, NULL);
                SELECT LAST_INSERT_ID();";
            
            await using var cmdApp = new MySqlCommand(sqlApp, connection, transaction);
            cmdApp.Parameters.AddWithValue("@appNum", appNumber);
            cmdApp.Parameters.AddWithValue("@name", model.FullName);
            cmdApp.Parameters.AddWithValue("@email", model.Email ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@phone", model.GuardianPhone);
            cmdApp.Parameters.AddWithValue("@dob", model.DateOfBirth);
            cmdApp.Parameters.AddWithValue("@gender", model.Gender);
            cmdApp.Parameters.AddWithValue("@blood", model.BloodGroup ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@father", model.FatherName);
            cmdApp.Parameters.AddWithValue("@mother", model.MotherName);
            cmdApp.Parameters.AddWithValue("@rel", model.RelationshipWithStudent ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@address", model.Address);
            cmdApp.Parameters.AddWithValue("@city", model.City);
            cmdApp.Parameters.AddWithValue("@state", model.State);
            cmdApp.Parameters.AddWithValue("@pin", model.PinCode);
            cmdApp.Parameters.AddWithValue("@lschool", model.LastSchool ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@lclass", model.LastClassCompleted ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@perc", model.Percentage ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@pyear", model.PassingYear ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@cls", model.Class);
            cmdApp.Parameters.AddWithValue("@session", model.AcademicSession);
            cmdApp.Parameters.AddWithValue("@eng", model.EnglishUnderstanding ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@birthPath", birthCertPath ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@aadhaarPath", aadhaarPath ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@markPath", marksheetPath ?? (object)DBNull.Value);
            cmdApp.Parameters.AddWithValue("@tcPath", transferCertPath ?? (object)DBNull.Value);
            long newAppId = Convert.ToInt64(await cmdApp.ExecuteScalarAsync());

            // Link with Entrance Exam if available
            const string sqlExam = "SELECT id FROM admission_exams WHERE class_name = @cls AND status = 'Active' ORDER BY exam_date ASC LIMIT 1";
            await using var cmdExam = new MySqlCommand(sqlExam, connection, transaction);
            cmdExam.Parameters.AddWithValue("@cls", model.Class);
            var examIdObj = await cmdExam.ExecuteScalarAsync();
            if (examIdObj != null && int.TryParse(examIdObj.ToString(), out int examId))
            {
                const string sqlExamApp = "INSERT INTO exam_applications (student_id, admission_application_id, exam_id, application_number, status) VALUES (NULL, @admid, @eid, @appNum, 'Registered'); SELECT LAST_INSERT_ID();";
                await using var cmdExamApp = new MySqlCommand(sqlExamApp, connection, transaction);
                cmdExamApp.Parameters.AddWithValue("@admid", newAppId);
                cmdExamApp.Parameters.AddWithValue("@eid", examId);
                cmdExamApp.Parameters.AddWithValue("@appNum", appNumber);
                long newExamAppId = Convert.ToInt64(await cmdExamApp.ExecuteScalarAsync());

                const string sqlAttempt = "INSERT INTO exam_attempts (application_id, attempt_status) VALUES (@aid, 'Pending')";
                await using var cmdAttempt = new MySqlCommand(sqlAttempt, connection, transaction);
                cmdAttempt.Parameters.AddWithValue("@aid", newExamAppId);
                await cmdAttempt.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return appNumber;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<AdmissionApplication>> GetAdmissionApplicationsAsync()
    {
        var list = new List<AdmissionApplication>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM admission_applications ORDER BY created_at DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapAdmissionApplication(reader));
        }
        return list;
    }

    public async Task<AdmissionApplication?> GetAdmissionApplicationByIdAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM admission_applications WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapAdmissionApplication(reader);
        }
        return null;
    }

    public async Task<AdmissionApplication?> GetAdmissionApplicationByStudentIdOrEmailAsync(int studentId, string? email, string? appNumber = null)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"SELECT * FROM admission_applications 
                             WHERE student_id = @sid 
                                OR (email IS NOT NULL AND email <> '' AND email = @email)
                                OR application_number = @appNum
                             ORDER BY created_at DESC LIMIT 1";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sid", studentId);
        cmd.Parameters.AddWithValue("@email", email ?? "");
        cmd.Parameters.AddWithValue("@appNum", appNumber ?? "");
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapAdmissionApplication(reader);
        }
        return null;
    }

    public async Task UpdateAdmissionApplicationStatusAsync(int id, string status, string examEligibilityStatus)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE admission_applications SET status = @st, exam_eligibility_status = @ees WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@ees", examEligibilityStatus);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string> SelectAndAdmitApplicantAsync(int admissionApplicationId)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            const string sqlGet = @"
                SELECT id, application_number, full_name, class_name, father_name, phone, email, date_of_birth, student_id, admission_number, status
                FROM admission_applications 
                WHERE id = @id FOR UPDATE";
            
            int appId = 0;
            string appNumber = "";
            string applicantName = "";
            string classApplied = "";
            string fatherName = "";
            string phone = "";
            string? email = null;
            DateTime? dob = null;
            int? existingStudentId = null;
            string? existingAdmNumber = null;

            await using (var cmdGet = new MySqlCommand(sqlGet, connection, transaction))
            {
                cmdGet.Parameters.AddWithValue("@id", admissionApplicationId);
                await using var r = await cmdGet.ExecuteReaderAsync();
                if (!await r.ReadAsync())
                {
                    throw new InvalidOperationException("Application not found.");
                }

                appId = r.GetInt32(0);
                appNumber = r.GetString(1);
                applicantName = r.GetString(2);
                classApplied = r.GetString(3);
                fatherName = r.GetString(4);
                phone = r.GetString(5);
                email = r.IsDBNull(6) ? null : r.GetString(6);
                dob = r.IsDBNull(7) ? null : r.GetDateTime(7);
                existingStudentId = r.IsDBNull(8) ? null : r.GetInt32(8);
                existingAdmNumber = r.IsDBNull(9) ? null : r.GetString(9);
            }

            // Idempotency: if already admitted, return admission number
            if (existingStudentId.HasValue && !string.IsNullOrEmpty(existingAdmNumber))
            {
                await transaction.CommitAsync();
                return existingAdmNumber;
            }

            // Generate sequential ADM-2026-XXXXX
            const string sqlSeq = "SELECT COUNT(*) FROM students WHERE admission_number LIKE 'ADM-2026-%'";
            int currentCount = 0;
            await using (var cmdCount = new MySqlCommand(sqlSeq, connection, transaction))
            {
                currentCount = Convert.ToInt32(await cmdCount.ExecuteScalarAsync());
            }
            string admissionNumber = $"ADM-2026-{(currentCount + 1):D5}";

            const string sqlRoll = "SELECT IFNULL(MAX(CAST(roll_number AS UNSIGNED)), 0) + 1 FROM students WHERE class_name = @class";
            int nextRoll = 1;
            await using (var cmdRoll = new MySqlCommand(sqlRoll, connection, transaction))
            {
                cmdRoll.Parameters.AddWithValue("@class", classApplied);
                var rollObj = await cmdRoll.ExecuteScalarAsync();
                if (rollObj != null && int.TryParse(rollObj.ToString(), out int rNum))
                {
                    nextRoll = rNum;
                }
            }

            // Insert student
            const string sqlStudent = @"
                INSERT INTO students (admission_number, full_name, class_name, section, roll_number, parent_name, parent_phone, parent_email, date_of_birth, status)
                VALUES (@adm, @name, @class, 'A', @roll, @pname, @phone, @email, @dob, 'Active');
                SELECT LAST_INSERT_ID();";
            int newStudentId = 0;
            await using (var cmdStudent = new MySqlCommand(sqlStudent, connection, transaction))
            {
                cmdStudent.Parameters.AddWithValue("@adm", admissionNumber);
                cmdStudent.Parameters.AddWithValue("@name", applicantName);
                cmdStudent.Parameters.AddWithValue("@class", classApplied);
                cmdStudent.Parameters.AddWithValue("@roll", nextRoll.ToString());
                cmdStudent.Parameters.AddWithValue("@pname", fatherName);
                cmdStudent.Parameters.AddWithValue("@phone", phone);
                cmdStudent.Parameters.AddWithValue("@email", (object?)email ?? DBNull.Value);
                cmdStudent.Parameters.AddWithValue("@dob", (object?)dob ?? DBNull.Value);
                newStudentId = Convert.ToInt32(await cmdStudent.ExecuteScalarAsync());
            }

            // Insert user login account
            string defaultPasswordHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("student123")));
            const string sqlUser = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Student') ON DUPLICATE KEY UPDATE role='Student'";
            await using (var cmdUser = new MySqlCommand(sqlUser, connection, transaction))
            {
                cmdUser.Parameters.AddWithValue("@u", admissionNumber);
                cmdUser.Parameters.AddWithValue("@p", defaultPasswordHash);
                await cmdUser.ExecuteNonQueryAsync();
            }

            // Insert default fee schedule for the student
            decimal monthlyFee = 2500m;
            for (int m = 0; m < 3; m++)
            {
                var feeMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(m);
                const string sqlFee = @"
                    INSERT INTO student_fees (student_id, fee_month, fee_amount, paid_amount, status)
                    VALUES (@sid, @fmonth, @amt, 0, 'Unpaid')
                    ON DUPLICATE KEY UPDATE fee_amount=fee_amount";
                await using var cmdFee = new MySqlCommand(sqlFee, connection, transaction);
                cmdFee.Parameters.AddWithValue("@sid", newStudentId);
                cmdFee.Parameters.AddWithValue("@fmonth", feeMonth);
                cmdFee.Parameters.AddWithValue("@amt", monthlyFee);
                await cmdFee.ExecuteNonQueryAsync();
            }

            // Update admission_applications and exam_applications
            const string sqlUpdAdm = "UPDATE admission_applications SET student_id = @sid, admission_number = @adm, status = 'Admitted' WHERE id = @id";
            await using (var cmdUpd = new MySqlCommand(sqlUpdAdm, connection, transaction))
            {
                cmdUpd.Parameters.AddWithValue("@sid", newStudentId);
                cmdUpd.Parameters.AddWithValue("@adm", admissionNumber);
                cmdUpd.Parameters.AddWithValue("@id", appId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

            const string sqlUpdExam = "UPDATE exam_applications SET student_id = @sid, status = 'Enrolled' WHERE admission_application_id = @id OR application_number = @appNum";
            await using (var cmdExam = new MySqlCommand(sqlUpdExam, connection, transaction))
            {
                cmdExam.Parameters.AddWithValue("@sid", newStudentId);
                cmdExam.Parameters.AddWithValue("@id", appId);
                cmdExam.Parameters.AddWithValue("@appNum", appNumber);
                await cmdExam.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return admissionNumber;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static AdmissionApplication MapAdmissionApplication(MySqlDataReader reader)
    {
        return new AdmissionApplication
        {
            Id = reader.GetInt32(reader.GetOrdinal("id")),
            ApplicationNumber = reader.GetString(reader.GetOrdinal("application_number")),
            FullName = reader.GetString(reader.GetOrdinal("full_name")),
            Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
            Phone = reader.GetString(reader.GetOrdinal("phone")),
            DateOfBirth = reader.GetDateTime(reader.GetOrdinal("date_of_birth")),
            Gender = reader.GetString(reader.GetOrdinal("gender")),
            BloodGroup = reader.IsDBNull(reader.GetOrdinal("blood_group")) ? null : reader.GetString(reader.GetOrdinal("blood_group")),
            FatherName = reader.GetString(reader.GetOrdinal("father_name")),
            MotherName = reader.GetString(reader.GetOrdinal("mother_name")),
            RelationshipWithStudent = reader.IsDBNull(reader.GetOrdinal("relationship_with_student")) ? null : reader.GetString(reader.GetOrdinal("relationship_with_student")),
            Address = reader.GetString(reader.GetOrdinal("address")),
            City = reader.GetString(reader.GetOrdinal("city")),
            State = reader.GetString(reader.GetOrdinal("state")),
            PinCode = reader.GetString(reader.GetOrdinal("pin_code")),
            LastSchool = reader.IsDBNull(reader.GetOrdinal("last_school")) ? null : reader.GetString(reader.GetOrdinal("last_school")),
            LastClassCompleted = reader.IsDBNull(reader.GetOrdinal("last_class_completed")) ? null : reader.GetString(reader.GetOrdinal("last_class_completed")),
            Percentage = reader.IsDBNull(reader.GetOrdinal("percentage")) ? null : reader.GetDecimal(reader.GetOrdinal("percentage")),
            PassingYear = reader.IsDBNull(reader.GetOrdinal("passing_year")) ? null : reader.GetInt32(reader.GetOrdinal("passing_year")),
            ClassName = reader.GetString(reader.GetOrdinal("class_name")),
            AcademicSession = reader.GetString(reader.GetOrdinal("academic_session")),
            EnglishUnderstanding = reader.IsDBNull(reader.GetOrdinal("english_understanding")) ? null : reader.GetString(reader.GetOrdinal("english_understanding")),
            BirthCertificatePath = reader.IsDBNull(reader.GetOrdinal("birth_certificate_path")) ? null : reader.GetString(reader.GetOrdinal("birth_certificate_path")),
            AadhaarPath = reader.IsDBNull(reader.GetOrdinal("aadhaar_path")) ? null : reader.GetString(reader.GetOrdinal("aadhaar_path")),
            MarksheetPath = reader.IsDBNull(reader.GetOrdinal("marksheet_path")) ? null : reader.GetString(reader.GetOrdinal("marksheet_path")),
            TransferCertPath = reader.IsDBNull(reader.GetOrdinal("transfer_cert_path")) ? null : reader.GetString(reader.GetOrdinal("transfer_cert_path")),
            Status = reader.GetString(reader.GetOrdinal("status")),
            ExamEligibilityStatus = reader.GetString(reader.GetOrdinal("exam_eligibility_status")),
            UserId = reader.IsDBNull(reader.GetOrdinal("user_id")) ? null : reader.GetInt32(reader.GetOrdinal("user_id")),
            StudentId = reader.IsDBNull(reader.GetOrdinal("student_id")) ? null : reader.GetInt32(reader.GetOrdinal("student_id")),
            AdmissionNumber = reader.IsDBNull(reader.GetOrdinal("admission_number")) ? null : reader.GetString(reader.GetOrdinal("admission_number")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
        };
    }

    // ==========================================
    // 6. ENTRANCE EXAMS & QUESTION PAPERS
    // ==========================================
    public async Task<List<AdmissionExam>> GetExamsAsync()
    {
        var list = new List<AdmissionExam>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM admission_exams ORDER BY exam_date DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapAdmissionExam(reader));
        }
        return list;
    }

    public async Task<AdmissionExam?> GetExamByIdAsync(int examId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM admission_exams WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", examId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapAdmissionExam(reader);
        }
        return null;
    }

    public async Task CreateExamAsync(AdmissionExam exam)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"INSERT INTO admission_exams 
            (name, academic_year, class_name, exam_date, start_time, end_time, duration_minutes, total_marks, passing_method, passing_value, available_seats, registration_start, registration_end, result_declaration_datetime, allow_late_entry, late_entry_window_minutes, answer_key_release_datetime, question_paper_path, status)
            VALUES (@name, @ay, @cn, @ed, @st, @et, @dm, @tm, @pm, @pv, @as, @rs, @re, @rd, @ale, @lewm, @akrd, @qpp, @status)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", exam.Name);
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
        cmd.Parameters.AddWithValue("@rd", exam.ResultDeclarationDatetime ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@ale", exam.AllowLateEntry);
        cmd.Parameters.AddWithValue("@lewm", exam.LateEntryWindowMinutes);
        cmd.Parameters.AddWithValue("@akrd", exam.AnswerKeyReleaseDatetime ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@qpp", exam.QuestionPaperPath ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@status", exam.Status);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateExamStatusAsync(int examId, string status)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE admission_exams SET status = @st WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@st", status);
        cmd.Parameters.AddWithValue("@id", examId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateExamQuestionPaperPathAsync(int examId, string path)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE admission_exams SET question_paper_path = @p WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@p", path);
        cmd.Parameters.AddWithValue("@id", examId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Dictionary<int, int>> GetExamQuestionCountsAsync()
    {
        var dict = new Dictionary<int, int>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT exam_id, COUNT(*) FROM exam_questions GROUP BY exam_id";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            dict[reader.GetInt32(0)] = reader.GetInt32(1);
        }
        return dict;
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
            list.Add(MapExamQuestion(reader));
        }
        return list;
    }

    public async Task<ExamQuestion?> GetQuestionByIdAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM exam_questions WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapExamQuestion(reader);
        }
        return null;
    }

    public async Task CreateQuestionAsync(ExamQuestion q)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"INSERT INTO exam_questions 
            (exam_id, question_text, question_type, option_a, option_b, option_c, option_d, correct_option, marks, difficulty, order_index)
            VALUES (@eid, @qt, @qty, @oa, @ob, @oc, @od, @co, @m, @diff, @oi)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@eid", q.ExamId);
        cmd.Parameters.AddWithValue("@qt", q.QuestionText);
        cmd.Parameters.AddWithValue("@qty", q.QuestionType ?? "SingleMCQ");
        cmd.Parameters.AddWithValue("@oa", q.OptionA);
        cmd.Parameters.AddWithValue("@ob", q.OptionB);
        cmd.Parameters.AddWithValue("@oc", q.OptionC);
        cmd.Parameters.AddWithValue("@od", q.OptionD);
        cmd.Parameters.AddWithValue("@co", q.CorrectOption);
        cmd.Parameters.AddWithValue("@m", q.Marks);
        cmd.Parameters.AddWithValue("@diff", q.Difficulty ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@oi", q.OrderIndex);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateQuestionAsync(ExamQuestion q)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"UPDATE exam_questions 
            SET question_text=@qt, option_a=@oa, option_b=@ob, option_c=@oc, option_d=@od, correct_option=@co, marks=@m, order_index=@oi
            WHERE id=@id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@qt", q.QuestionText);
        cmd.Parameters.AddWithValue("@oa", q.OptionA);
        cmd.Parameters.AddWithValue("@ob", q.OptionB);
        cmd.Parameters.AddWithValue("@oc", q.OptionC);
        cmd.Parameters.AddWithValue("@od", q.OptionD);
        cmd.Parameters.AddWithValue("@co", q.CorrectOption);
        cmd.Parameters.AddWithValue("@m", q.Marks);
        cmd.Parameters.AddWithValue("@oi", q.OrderIndex);
        cmd.Parameters.AddWithValue("@id", q.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteQuestionAsync(int id) => await ExecuteAsync("DELETE FROM exam_questions WHERE id=@id", id);

    public async Task SaveExamQuestionsAsync(int examId, List<ExamQuestion> questions)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();
        try
        {
            await using (var delCmd = new MySqlCommand("DELETE FROM exam_questions WHERE exam_id=@id", conn, transaction))
            {
                delCmd.Parameters.AddWithValue("@id", examId);
                await delCmd.ExecuteNonQueryAsync();
            }

            int idx = 1;
            foreach (var q in questions)
            {
                const string sql = @"INSERT INTO exam_questions 
                    (exam_id, question_text, question_type, option_a, option_b, option_c, option_d, correct_option, marks, difficulty, order_index)
                    VALUES (@eid, @qt, @qty, @oa, @ob, @oc, @od, @co, @m, @diff, @oi)";
                await using var cmd = new MySqlCommand(sql, conn, transaction);
                cmd.Parameters.AddWithValue("@eid", examId);
                cmd.Parameters.AddWithValue("@qt", q.QuestionText);
                cmd.Parameters.AddWithValue("@qty", q.QuestionType ?? "SingleMCQ");
                cmd.Parameters.AddWithValue("@oa", q.OptionA);
                cmd.Parameters.AddWithValue("@ob", q.OptionB);
                cmd.Parameters.AddWithValue("@oc", q.OptionC);
                cmd.Parameters.AddWithValue("@od", q.OptionD);
                cmd.Parameters.AddWithValue("@co", q.CorrectOption);
                cmd.Parameters.AddWithValue("@m", q.Marks);
                cmd.Parameters.AddWithValue("@diff", q.Difficulty ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@oi", idx++);
                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<string> RegisterForExamAsync(int examId, string fullName, DateTime dateOfBirth, string className)
    {
        string appNumber = $"APP-2026-{Random.Shared.Next(100000, 999999)}";
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            const string sqlApp = @"INSERT INTO admission_applications 
                (application_number, full_name, date_of_birth, class_name, academic_session, status, exam_eligibility_status)
                VALUES (@appNum, @name, @dob, @cls, '2026-27', 'Submitted', 'Eligible');
                SELECT LAST_INSERT_ID();";
            await using var cmdApp = new MySqlCommand(sqlApp, connection, transaction);
            cmdApp.Parameters.AddWithValue("@appNum", appNumber);
            cmdApp.Parameters.AddWithValue("@name", fullName);
            cmdApp.Parameters.AddWithValue("@dob", dateOfBirth);
            cmdApp.Parameters.AddWithValue("@cls", className);
            long newAppId = Convert.ToInt64(await cmdApp.ExecuteScalarAsync());

            const string sqlExamApp = "INSERT INTO exam_applications (student_id, admission_application_id, exam_id, application_number, status) VALUES (NULL, @admid, @eid, @appNum, 'Registered'); SELECT LAST_INSERT_ID();";
            await using var cmdExamApp = new MySqlCommand(sqlExamApp, connection, transaction);
            cmdExamApp.Parameters.AddWithValue("@admid", newAppId);
            cmdExamApp.Parameters.AddWithValue("@eid", examId);
            cmdExamApp.Parameters.AddWithValue("@appNum", appNumber);
            long newExamAppId = Convert.ToInt64(await cmdExamApp.ExecuteScalarAsync());

            const string sqlAttempt = "INSERT INTO exam_attempts (application_id, attempt_status) VALUES (@aid, 'Pending')";
            await using var cmdAttempt = new MySqlCommand(sqlAttempt, connection, transaction);
            cmdAttempt.Parameters.AddWithValue("@aid", newExamAppId);
            await cmdAttempt.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return appNumber;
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
        const string sql = @"
            INSERT INTO exam_attempts (application_id, start_time, attempt_status)
            VALUES (@aid, NOW(), 'InProgress')
            ON DUPLICATE KEY UPDATE start_time = IFNULL(start_time, NOW()), attempt_status = 'InProgress'";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@aid", applicationId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SubmitExamAttemptAsync(int attemptId, List<ExamStudentAnswer> answers)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();
        try
        {
            foreach (var ans in answers)
            {
                const string sqlAns = @"
                    INSERT INTO exam_student_answers (attempt_id, question_id, selected_option, is_correct, marks_awarded)
                    VALUES (@attId, @qid, @sel, @ic, @ma)";
                await using var cmdAns = new MySqlCommand(sqlAns, conn, transaction);
                cmdAns.Parameters.AddWithValue("@attId", attemptId);
                cmdAns.Parameters.AddWithValue("@qid", ans.QuestionId);
                cmdAns.Parameters.AddWithValue("@sel", ans.SelectedOption);
                cmdAns.Parameters.AddWithValue("@ic", ans.IsCorrect);
                cmdAns.Parameters.AddWithValue("@ma", ans.MarksAwarded);
                await cmdAns.ExecuteNonQueryAsync();
            }

            const string sqlUpdAttempt = "UPDATE exam_attempts SET end_time = NOW(), submission_time = NOW(), attempt_status = 'Completed' WHERE id = @id";
            await using var cmdUpd = new MySqlCommand(sqlUpdAttempt, conn, transaction);
            cmdUpd.Parameters.AddWithValue("@id", attemptId);
            await cmdUpd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task SubmitStudentExamAnswersAsync(int applicationId, Dictionary<int, string> selectedAnswers)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();
        try
        {
            const string sqlGetAttempt = "SELECT id, exam_id FROM exam_attempts ea JOIN exam_applications a ON ea.application_id = a.id WHERE a.id = @aid";
            int attemptId = 0;
            int examId = 0;
            await using (var cmd = new MySqlCommand(sqlGetAttempt, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@aid", applicationId);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    attemptId = r.GetInt32(0);
                    examId = r.GetInt32(1);
                }
            }

            if (attemptId == 0)
            {
                const string sqlInsAtt = "INSERT INTO exam_attempts (application_id, start_time, attempt_status) VALUES (@aid, NOW(), 'InProgress'); SELECT LAST_INSERT_ID();";
                await using var cmdIns = new MySqlCommand(sqlInsAtt, conn, transaction);
                cmdIns.Parameters.AddWithValue("@aid", applicationId);
                attemptId = Convert.ToInt32(await cmdIns.ExecuteScalarAsync());

                const string sqlGetExamId = "SELECT exam_id FROM exam_applications WHERE id = @aid";
                await using var cmdE = new MySqlCommand(sqlGetExamId, conn, transaction);
                cmdE.Parameters.AddWithValue("@aid", applicationId);
                examId = Convert.ToInt32(await cmdE.ExecuteScalarAsync());
            }

            const string sqlQ = "SELECT id, correct_option, marks FROM exam_questions WHERE exam_id = @eid";
            var questions = new List<(int Id, string Correct, decimal Marks)>();
            await using (var cmdQ = new MySqlCommand(sqlQ, conn, transaction))
            {
                cmdQ.Parameters.AddWithValue("@eid", examId);
                await using var r = await cmdQ.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    questions.Add((r.GetInt32(0), r.GetString(1), r.GetDecimal(2)));
                }
            }

            decimal totalMarksObtained = 0m;
            decimal maxExamMarks = 0m;

            await using (var delAnswers = new MySqlCommand("DELETE FROM exam_student_answers WHERE attempt_id = @attId", conn, transaction))
            {
                delAnswers.Parameters.AddWithValue("@attId", attemptId);
                await delAnswers.ExecuteNonQueryAsync();
            }

            foreach (var q in questions)
            {
                maxExamMarks += q.Marks;
                selectedAnswers.TryGetValue(q.Id, out string? sel);
                sel = sel?.Trim().ToUpperInvariant() ?? "";
                bool isCorrect = !string.IsNullOrEmpty(sel) && sel == q.Correct.ToUpperInvariant();
                decimal awarded = isCorrect ? q.Marks : 0m;
                totalMarksObtained += awarded;

                const string sqlAns = @"
                    INSERT INTO exam_student_answers (attempt_id, question_id, selected_option, is_correct, marks_awarded)
                    VALUES (@attId, @qid, @sel, @ic, @ma)";
                await using var cmdAns = new MySqlCommand(sqlAns, conn, transaction);
                cmdAns.Parameters.AddWithValue("@attId", attemptId);
                cmdAns.Parameters.AddWithValue("@qid", q.Id);
                cmdAns.Parameters.AddWithValue("@sel", sel);
                cmdAns.Parameters.AddWithValue("@ic", isCorrect);
                cmdAns.Parameters.AddWithValue("@ma", awarded);
                await cmdAns.ExecuteNonQueryAsync();
            }

            decimal percentage = maxExamMarks > 0 ? Math.Round((totalMarksObtained / maxExamMarks) * 100, 2) : 0m;

            const string sqlUpdAttempt = @"
                UPDATE exam_attempts 
                SET end_time = NOW(), submission_time = NOW(), attempt_status = 'Completed', 
                    marks_obtained = @mo, percentage = @pct
                WHERE id = @id";
            await using (var cmdUpd = new MySqlCommand(sqlUpdAttempt, conn, transaction))
            {
                cmdUpd.Parameters.AddWithValue("@mo", totalMarksObtained);
                cmdUpd.Parameters.AddWithValue("@pct", percentage);
                cmdUpd.Parameters.AddWithValue("@id", attemptId);
                await cmdUpd.ExecuteNonQueryAsync();
            }

            const string sqlUpdApp = "UPDATE exam_applications SET status = 'ExamCompleted' WHERE id = @id";
            await using (var cmdUpdApp = new MySqlCommand(sqlUpdApp, conn, transaction))
            {
                cmdUpdApp.Parameters.AddWithValue("@id", applicationId);
                await cmdUpdApp.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task EvaluateExamResultsAsync(int examId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();
        try
        {
            const string sqlAttempts = @"
                SELECT ea.id, ea.marks_obtained, ea.percentage, a.id as application_id
                FROM exam_attempts ea
                JOIN exam_applications a ON ea.application_id = a.id
                WHERE a.exam_id = @eid AND ea.attempt_status = 'Completed'
                ORDER BY ea.marks_obtained DESC";
            
            var attempts = new List<(int AttemptId, decimal Marks, decimal Pct, int AppId)>();
            await using (var cmd = new MySqlCommand(sqlAttempts, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@eid", examId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    attempts.Add((
                        r.GetInt32(0),
                        r.IsDBNull(1) ? 0m : r.GetDecimal(1),
                        r.IsDBNull(2) ? 0m : r.GetDecimal(2),
                        r.GetInt32(3)
                    ));
                }
            }

            int rank = 1;
            foreach (var a in attempts)
            {
                const string sqlRank = "UPDATE exam_attempts SET exam_rank = @rank WHERE id = @id";
                await using var cmdRank = new MySqlCommand(sqlRank, conn, transaction);
                cmdRank.Parameters.AddWithValue("@rank", rank++);
                cmdRank.Parameters.AddWithValue("@id", a.AttemptId);
                await cmdRank.ExecuteNonQueryAsync();

                const string sqlApp = "UPDATE exam_applications SET status = 'Qualified' WHERE id = @id";
                await using var cmdApp = new MySqlCommand(sqlApp, conn, transaction);
                cmdApp.Parameters.AddWithValue("@id", a.AppId);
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
                                COALESCE(adm.full_name, s.full_name, 'Applicant') as student_name,
                                a.application_number,
                                e.class_name,
                                ea.marks_obtained,
                                e.total_marks,
                                ea.percentage,
                                a.status as app_status,
                                COALESCE(ao.status, a.status) as offer_status,
                                a.id as application_id,
                                COALESCE(a.admission_application_id, adm.id, 0) as admission_application_id,
                                COALESCE(adm.admission_number, s.admission_number, '') as admission_number
                             FROM exam_applications a
                             LEFT JOIN students s ON a.student_id = s.id
                             LEFT JOIN admission_applications adm ON (a.admission_application_id = adm.id OR a.application_number = adm.application_number)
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
            string admNum = reader.IsDBNull(reader.GetOrdinal("admission_number")) ? "" : reader.GetString(reader.GetOrdinal("admission_number"));
            list.Add(new ExamResultViewModel
            {
                Rank = reader.GetInt32("rank"),
                StudentName = reader.GetString("student_name"),
                ApplicationNumber = reader.GetString("application_number"),
                ClassName = reader.GetString("class_name"),
                MarksObtained = reader.IsDBNull(reader.GetOrdinal("marks_obtained")) ? null : reader.GetDecimal("marks_obtained"),
                TotalMarks = reader.GetDecimal("total_marks"),
                Percentage = reader.IsDBNull(reader.GetOrdinal("percentage")) ? null : reader.GetDecimal("percentage"),
                ResultStatus = reader.GetString("app_status"),
                AdmissionStatus = reader.GetString("offer_status"),
                ApplicationId = reader.GetInt32("application_id"),
                AdmissionApplicationId = reader.GetInt32("admission_application_id"),
                AdmissionNumber = string.IsNullOrEmpty(admNum) ? null : admNum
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

    private static AdmissionExam MapAdmissionExam(MySqlDataReader reader)
    {
        return new AdmissionExam
        {
            Id = reader.GetInt32(reader.GetOrdinal("id")),
            Name = reader.GetString(reader.GetOrdinal("name")),
            AcademicYear = reader.GetString(reader.GetOrdinal("academic_year")),
            ClassName = reader.GetString(reader.GetOrdinal("class_name")),
            ExamDate = reader.GetDateTime(reader.GetOrdinal("exam_date")),
            StartTime = reader.GetTimeSpan(reader.GetOrdinal("start_time")),
            EndTime = reader.GetTimeSpan(reader.GetOrdinal("end_time")),
            DurationMinutes = reader.GetInt32(reader.GetOrdinal("duration_minutes")),
            TotalMarks = reader.GetDecimal(reader.GetOrdinal("total_marks")),
            PassingMethod = reader.GetString(reader.GetOrdinal("passing_method")),
            PassingValue = reader.GetDecimal(reader.GetOrdinal("passing_value")),
            AvailableSeats = reader.GetInt32(reader.GetOrdinal("available_seats")),
            RegistrationStart = reader.GetDateTime(reader.GetOrdinal("registration_start")),
            RegistrationEnd = reader.GetDateTime(reader.GetOrdinal("registration_end")),
            ResultDeclarationDatetime = reader.IsDBNull(reader.GetOrdinal("result_declaration_datetime")) ? null : reader.GetDateTime(reader.GetOrdinal("result_declaration_datetime")),
            AllowLateEntry = reader.GetBoolean(reader.GetOrdinal("allow_late_entry")),
            LateEntryWindowMinutes = reader.GetInt32(reader.GetOrdinal("late_entry_window_minutes")),
            AnswerKeyReleaseDatetime = reader.IsDBNull(reader.GetOrdinal("answer_key_release_datetime")) ? null : reader.GetDateTime(reader.GetOrdinal("answer_key_release_datetime")),
            QuestionPaperPath = reader.IsDBNull(reader.GetOrdinal("question_paper_path")) ? null : reader.GetString(reader.GetOrdinal("question_paper_path")),
            Status = reader.GetString(reader.GetOrdinal("status"))
        };
    }

    private static ExamQuestion MapExamQuestion(MySqlDataReader reader)
    {
        return new ExamQuestion
        {
            Id = reader.GetInt32(reader.GetOrdinal("id")),
            ExamId = reader.GetInt32(reader.GetOrdinal("exam_id")),
            QuestionText = reader.GetString(reader.GetOrdinal("question_text")),
            QuestionType = reader.IsDBNull(reader.GetOrdinal("question_type")) ? "SingleMCQ" : reader.GetString(reader.GetOrdinal("question_type")),
            OptionA = reader.GetString(reader.GetOrdinal("option_a")),
            OptionB = reader.GetString(reader.GetOrdinal("option_b")),
            OptionC = reader.GetString(reader.GetOrdinal("option_c")),
            OptionD = reader.GetString(reader.GetOrdinal("option_d")),
            CorrectOption = reader.GetString(reader.GetOrdinal("correct_option")),
            Marks = reader.GetDecimal(reader.GetOrdinal("marks")),
            Difficulty = reader.IsDBNull(reader.GetOrdinal("difficulty")) ? null : reader.GetString(reader.GetOrdinal("difficulty")),
            OrderIndex = reader.GetInt32(reader.GetOrdinal("order_index"))
        };
    }

    // ==========================================
    // 7. NOTICES & ANNOUNCEMENTS
    // ==========================================
    public async Task<List<NoticeItem>> GetNoticesAsync(string? targetAudience = null, string? targetClass = null)
    {
        var list = new List<NoticeItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            SELECT id, title, content, target_audience, target_class, is_active, published_at, expires_at, created_by, created_at 
            FROM notices 
            WHERE is_active = 1 
              AND (@aud IS NULL OR target_audience = 'All' OR target_audience = @aud)
              AND (@cls IS NULL OR target_class IS NULL OR target_class = '' OR target_class = @cls)
              AND (expires_at IS NULL OR expires_at >= NOW())
            ORDER BY published_at DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@aud", (object?)targetAudience ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cls", (object?)targetClass ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new NoticeItem
            {
                Id = reader.GetInt32(0),
                Title = reader.GetString(1),
                Content = reader.GetString(2),
                TargetAudience = reader.GetString(3),
                TargetClass = reader.IsDBNull(4) ? null : reader.GetString(4),
                IsActive = reader.GetBoolean(5),
                PublishedAt = reader.GetDateTime(6),
                ExpiresAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                CreatedBy = reader.IsDBNull(8) ? "Administration" : reader.GetString(8),
                CreatedAt = reader.GetDateTime(9)
            });
        }
        return list;
    }

    public async Task CreateNoticeAsync(NoticeItem notice)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            INSERT INTO notices (title, content, target_audience, target_class, is_active, published_at, expires_at, created_by, created_at)
            VALUES (@title, @content, @aud, @cls, 1, @pub, @exp, @cb, NOW());
            SELECT LAST_INSERT_ID();";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@title", notice.Title);
        cmd.Parameters.AddWithValue("@content", notice.Content);
        cmd.Parameters.AddWithValue("@aud", string.IsNullOrWhiteSpace(notice.TargetAudience) ? "All" : notice.TargetAudience);
        cmd.Parameters.AddWithValue("@cls", (object?)notice.TargetClass ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@pub", notice.PublishedAt);
        cmd.Parameters.AddWithValue("@exp", (object?)notice.ExpiresAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cb", notice.CreatedBy ?? "Administration");
        notice.Id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task DeleteNoticeAsync(int id) => await ExecuteAsync("DELETE FROM notices WHERE id=@id", id);

    // ==========================================
    // 8. ATTENDANCE (MONTHLY & DAILY)
    // ==========================================
    public async Task<List<AttendanceRosterItem>> GetClassAttendanceRosterAsync(string className, string section, DateTime date)
    {
        var list = new List<AttendanceRosterItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sql = @"
            SELECT s.id, s.admission_number, s.full_name, s.class_name, s.section, s.roll_number,
                   COALESCE(sa.status, 'Present') as status, sa.remarks
            FROM students s
            LEFT JOIN student_attendance sa ON s.id = sa.student_id AND sa.attendance_date = @dt
            WHERE s.class_name = @cls AND s.section = @sec AND s.status = 'Active'
            ORDER BY CAST(s.roll_number AS UNSIGNED), s.full_name";

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@cls", className);
        cmd.Parameters.AddWithValue("@sec", section);
        cmd.Parameters.AddWithValue("@dt", date.Date);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new AttendanceRosterItem
            {
                StudentId = r.GetInt32(0),
                AdmissionNumber = r.GetString(1),
                FullName = r.GetString(2),
                ClassName = r.GetString(3),
                Section = r.GetString(4),
                RollNumber = r.GetString(5),
                Status = r.GetString(6),
                Remarks = r.IsDBNull(7) ? null : r.GetString(7)
            });
        }
        return list;
    }

    public async Task SaveClassAttendanceAsync(DateTime date, string recordedBy, List<(int StudentId, string Status, string? Remarks)> records)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            const string sql = @"
                INSERT INTO student_attendance (student_id, attendance_date, status, remarks, recorded_by, academic_session)
                VALUES (@sid, @dt, @st, @rem, @rb, '2026-27')
                ON DUPLICATE KEY UPDATE status = @st, remarks = @rem, recorded_by = @rb";

            foreach (var rec in records)
            {
                await using var cmd = new MySqlCommand(sql, conn, transaction);
                cmd.Parameters.AddWithValue("@sid", rec.StudentId);
                cmd.Parameters.AddWithValue("@dt", date.Date);
                cmd.Parameters.AddWithValue("@st", rec.Status);
                cmd.Parameters.AddWithValue("@rem", (object?)rec.Remarks ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rb", recordedBy);
                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task SaveClassAttendanceAsync(ClassAttendanceSubmission submission, string recordedBy = "System")
    {
        var list = submission.Records.Select(r => (r.StudentId, r.Status, r.Remarks)).ToList();
        await SaveClassAttendanceAsync(submission.Date.Date, recordedBy, list);
    }

    public async Task<StudentAttendanceSummary?> GetStudentAttendanceSummaryAsync(int studentId, int days = 30)
    {
        var student = await GetStudentAsync(studentId);
        if (student == null) return null;

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sql = @"
            SELECT attendance_date, status, remarks, recorded_by
            FROM student_attendance
            WHERE student_id = @sid
            ORDER BY attendance_date DESC
            LIMIT @lim";

        var records = new List<StudentDailyAttendanceRecord>();
        await using (var cmd = new MySqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("@sid", studentId);
            cmd.Parameters.AddWithValue("@lim", days);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                records.Add(new StudentDailyAttendanceRecord
                {
                    Date = r.GetDateTime(0),
                    Status = r.GetString(1),
                    Remarks = r.IsDBNull(2) ? null : r.GetString(2),
                    RecordedBy = r.IsDBNull(3) ? null : r.GetString(3)
                });
            }
        }

        return new StudentAttendanceSummary
        {
            StudentId = student.Id,
            StudentName = student.FullName,
            AdmissionNumber = student.AdmissionNumber,
            TotalDays = records.Count,
            PresentDays = records.Count(r => r.Status == "Present"),
            AbsentDays = records.Count(r => r.Status == "Absent"),
            LeaveDays = records.Count(r => r.Status == "Leave"),
            RecentHistory = records
        };
    }

    public async Task<List<StudentDailyAttendanceRecord>> GetStudentAttendanceByMonthAsync(int studentId, int year, int month)
    {
        var list = new List<StudentDailyAttendanceRecord>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        const string sql = @"
            SELECT attendance_date, status, remarks, recorded_by
            FROM student_attendance
            WHERE student_id = @sid AND attendance_date >= @st AND attendance_date <= @et
            ORDER BY attendance_date ASC";

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sid", studentId);
        cmd.Parameters.AddWithValue("@st", start);
        cmd.Parameters.AddWithValue("@et", end);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new StudentDailyAttendanceRecord
            {
                Date = r.GetDateTime(0),
                Status = r.GetString(1),
                Remarks = r.IsDBNull(2) ? null : r.GetString(2),
                RecordedBy = r.IsDBNull(3) ? null : r.GetString(3)
            });
        }
        return list;
    }

    public async Task<StudentYearlyAttendanceOverview> GetStudentYearlyAttendanceOverviewAsync(int studentId, string? session = null)
    {
        var overview = new StudentYearlyAttendanceOverview { StudentId = studentId, AcademicSession = session ?? "2026-27" };
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sqlStudent = "SELECT full_name, admission_number, class_name, section FROM students WHERE id = @id";
        await using (var cmdStudent = new MySqlCommand(sqlStudent, conn))
        {
            cmdStudent.Parameters.AddWithValue("@id", studentId);
            await using var r = await cmdStudent.ExecuteReaderAsync();
            if (await r.ReadAsync())
            {
                overview.StudentName = r.GetString(0);
                overview.AdmissionNumber = r.GetString(1);
                overview.ClassName = r.GetString(2);
                overview.Section = r.GetString(3);
            }
        }

        const string sqlAtt = @"
            SELECT attendance_date, status, remarks, recorded_by 
            FROM student_attendance 
            WHERE student_id = @id AND (@session IS NULL OR academic_session = @session)
            ORDER BY attendance_date ASC";

        var allRecords = new List<StudentDailyAttendanceRecord>();
        await using (var cmdAtt = new MySqlCommand(sqlAtt, conn))
        {
            cmdAtt.Parameters.AddWithValue("@id", studentId);
            cmdAtt.Parameters.AddWithValue("@session", (object?)session ?? DBNull.Value);
            await using var r = await cmdAtt.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                allRecords.Add(new StudentDailyAttendanceRecord
                {
                    Date = r.GetDateTime(0),
                    Status = r.GetString(1),
                    Remarks = r.IsDBNull(2) ? null : r.GetString(2),
                    RecordedBy = r.IsDBNull(3) ? null : r.GetString(3)
                });
            }
        }

        var grouped = allRecords.GroupBy(x => new { x.Date.Year, x.Date.Month }).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);
        foreach (var g in grouped)
        {
            var summary = new StudentMonthAttendanceSummary
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MonthName = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMMM yyyy"),
                TotalDays = g.Count(),
                PresentDays = g.Count(x => x.Status.Equals("Present", StringComparison.OrdinalIgnoreCase)),
                AbsentDays = g.Count(x => x.Status.Equals("Absent", StringComparison.OrdinalIgnoreCase)),
                LeaveDays = g.Count(x => x.Status.Equals("Leave", StringComparison.OrdinalIgnoreCase)),
                DailyRecords = g.OrderBy(x => x.Date).ToList()
            };
            overview.AllMonths.Add(summary);
        }

        var currentMonthSummary = overview.AllMonths.FirstOrDefault(m => m.Year == DateTime.Today.Year && m.Month == DateTime.Today.Month);
        if (currentMonthSummary != null)
        {
            overview.CurrentMonth = currentMonthSummary;
        }
        else
        {
            overview.CurrentMonth = new StudentMonthAttendanceSummary
            {
                Year = DateTime.Today.Year,
                Month = DateTime.Today.Month,
                MonthName = DateTime.Today.ToString("MMMM yyyy")
            };
        }

        return overview;
    }

    public async Task<ClassMonthlyAttendanceGrid> GetClassMonthlyAttendanceGridAsync(string className, string section, int year, int month, string session = "2026-27")
    {
        var grid = new ClassMonthlyAttendanceGrid
        {
            ClassName = className,
            Section = section,
            Year = year,
            Month = month,
            AcademicSession = session
        };

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sqlStudents = "SELECT id, admission_number, full_name, roll_number FROM students WHERE class_name = @cls AND section = @sec AND status = 'Active' ORDER BY CAST(roll_number AS UNSIGNED), full_name";
        var students = new List<StudentMonthlyGridRow>();
        await using (var cmd = new MySqlCommand(sqlStudents, conn))
        {
            cmd.Parameters.AddWithValue("@cls", className);
            cmd.Parameters.AddWithValue("@sec", section);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                students.Add(new StudentMonthlyGridRow
                {
                    StudentId = r.GetInt32(0),
                    AdmissionNumber = r.GetString(1),
                    FullName = r.GetString(2),
                    RollNumber = r.GetString(3)
                });
            }
        }

        if (students.Count == 0)
        {
            grid.Students = students;
            return grid;
        }

        var startDate = new DateTime(year, month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        const string sqlAtt = @"
            SELECT student_id, DAY(attendance_date) as att_day, status 
            FROM student_attendance 
            WHERE attendance_date >= @start AND attendance_date <= @end";

        await using (var cmdAtt = new MySqlCommand(sqlAtt, conn))
        {
            cmdAtt.Parameters.AddWithValue("@start", startDate);
            cmdAtt.Parameters.AddWithValue("@end", endDate);
            await using var r = await cmdAtt.ExecuteReaderAsync();
            
            var attMap = new Dictionary<(int StudentId, int Day), string>();
            while (await r.ReadAsync())
            {
                attMap[(r.GetInt32(0), r.GetInt32(1))] = r.GetString(2);
            }

            foreach (var student in students)
            {
                for (int d = 1; d <= grid.DaysInMonth; d++)
                {
                    if (attMap.TryGetValue((student.StudentId, d), out var status))
                    {
                        student.DailyStatuses[d] = status;
                    }
                    else
                    {
                        student.DailyStatuses[d] = "";
                    }
                }
            }
        }

        grid.Students = students;
        return grid;
    }

    public async Task SaveClassMonthlyAttendanceGridAsync(List<StudentAttendanceInput> records, DateTime date, string session = "2026-27")
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var trans = await conn.BeginTransactionAsync();

        try
        {
            const string sql = @"
                INSERT INTO student_attendance (student_id, attendance_date, status, academic_session, remarks)
                VALUES (@sid, @date, @st, @sess, @rem)
                ON DUPLICATE KEY UPDATE status = VALUES(status), remarks = VALUES(remarks)";

            foreach (var item in records)
            {
                if (string.IsNullOrEmpty(item.Status)) continue;

                string norm = item.Status.Trim();
                if (norm.Equals("P", StringComparison.OrdinalIgnoreCase) || norm.Equals("Present", StringComparison.OrdinalIgnoreCase)) norm = "Present";
                else if (norm.Equals("A", StringComparison.OrdinalIgnoreCase) || norm.Equals("Absent", StringComparison.OrdinalIgnoreCase)) norm = "Absent";
                else if (norm.Equals("L", StringComparison.OrdinalIgnoreCase) || norm.Equals("Leave", StringComparison.OrdinalIgnoreCase) || norm.Equals("E", StringComparison.OrdinalIgnoreCase) || norm.Equals("Excused", StringComparison.OrdinalIgnoreCase)) norm = "Leave";
                else norm = "Present";

                await using var cmd = new MySqlCommand(sql, conn, trans);
                cmd.Parameters.AddWithValue("@sid", item.StudentId);
                cmd.Parameters.AddWithValue("@date", date.Date);
                cmd.Parameters.AddWithValue("@st", norm);
                cmd.Parameters.AddWithValue("@sess", session);
                cmd.Parameters.AddWithValue("@rem", (object?)item.Remarks ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            await trans.CommitAsync();
        }
        catch
        {
            await trans.RollbackAsync();
            throw;
        }
    }

    public async Task<int> SaveMonthlyGridUpdatesAsync(MonthlyGridSaveRequest request)
    {
        if (request.Updates.Count == 0) return 0;
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var trans = await conn.BeginTransactionAsync();

        try
        {
            int count = 0;
            int daysInMonth = DateTime.DaysInMonth(request.Year, request.Month);
            foreach (var update in request.Updates)
            {
                if (update.Day < 1 || update.Day > daysInMonth) continue;
                var date = new DateTime(request.Year, request.Month, update.Day);

                if (string.IsNullOrWhiteSpace(update.Status) || update.Status == "None" || update.Status == "-")
                {
                    using var delCmd = new MySqlCommand("DELETE FROM student_attendance WHERE student_id = @sid AND attendance_date = @date", conn, trans);
                    delCmd.Parameters.AddWithValue("@sid", update.StudentId);
                    delCmd.Parameters.AddWithValue("@date", date.ToString("yyyy-MM-dd"));
                    count += await delCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    string norm = update.Status.Trim();
                    if (norm.Equals("P", StringComparison.OrdinalIgnoreCase) || norm.Equals("Present", StringComparison.OrdinalIgnoreCase)) norm = "Present";
                    else if (norm.Equals("A", StringComparison.OrdinalIgnoreCase) || norm.Equals("Absent", StringComparison.OrdinalIgnoreCase)) norm = "Absent";
                    else if (norm.Equals("L", StringComparison.OrdinalIgnoreCase) || norm.Equals("Leave", StringComparison.OrdinalIgnoreCase)) norm = "Leave";
                    else norm = "Present";

                    const string sql = @"
                        INSERT INTO student_attendance (student_id, attendance_date, status, academic_session, remarks)
                        VALUES (@sid, @date, @st, @sess, NULL)
                        ON DUPLICATE KEY UPDATE status = VALUES(status), academic_session = VALUES(academic_session)";

                    using var cmd = new MySqlCommand(sql, conn, trans);
                    cmd.Parameters.AddWithValue("@sid", update.StudentId);
                    cmd.Parameters.AddWithValue("@date", date.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@st", norm);
                    cmd.Parameters.AddWithValue("@sess", request.AcademicSession ?? "2026-27");
                    count += await cmd.ExecuteNonQueryAsync();
                }
            }

            await trans.CommitAsync();
            return count;
        }
        catch
        {
            await trans.RollbackAsync();
            throw;
        }
    }

    public async Task<MonthlyAttendanceImportResult> SaveMonthlyAttendanceUploadAsync(List<MonthlyAttendanceUploadRow> rows, string session = "2026-27")
    {
        var result = new MonthlyAttendanceImportResult();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sqlStudents = "SELECT id, admission_number FROM students";
        var studentMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = new MySqlCommand(sqlStudents, conn))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                studentMap[r.GetString(1)] = r.GetInt32(0);
            }
        }

        const string sqlUpsert = @"
            INSERT INTO student_attendance (student_id, attendance_date, status, academic_session, remarks)
            VALUES (@sid, @date, @st, @sess, @rem)
            ON DUPLICATE KEY UPDATE status = VALUES(status), remarks = VALUES(remarks)";

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.AdmissionNumber))
            {
                result.ErrorCount++;
                result.Errors.Add($"Row {row.LineNumber}: Admission number is required.");
                continue;
            }

            if (!studentMap.TryGetValue(row.AdmissionNumber.Trim(), out int studentId))
            {
                result.ErrorCount++;
                result.Errors.Add($"Row {row.LineNumber}: Student with Admission Number '{row.AdmissionNumber}' not found.");
                continue;
            }

            if (row.Date == default)
            {
                result.ErrorCount++;
                result.Errors.Add($"Row {row.LineNumber}: Invalid or missing date.");
                continue;
            }

            string rawStatus = row.Status?.Trim() ?? "";
            string status = "Present";
            if (rawStatus.Equals("P", StringComparison.OrdinalIgnoreCase) || rawStatus.Equals("Present", StringComparison.OrdinalIgnoreCase)) status = "Present";
            else if (rawStatus.Equals("A", StringComparison.OrdinalIgnoreCase) || rawStatus.Equals("Absent", StringComparison.OrdinalIgnoreCase)) status = "Absent";
            else if (rawStatus.Equals("L", StringComparison.OrdinalIgnoreCase) || rawStatus.Equals("Leave", StringComparison.OrdinalIgnoreCase) || rawStatus.Equals("E", StringComparison.OrdinalIgnoreCase) || rawStatus.Equals("Excused", StringComparison.OrdinalIgnoreCase)) status = "Leave";
            else
            {
                result.ErrorCount++;
                result.Errors.Add($"Row {row.LineNumber}: Invalid status '{row.Status}'. Must be Present, Absent, Leave (or P, A, L).");
                continue;
            }

            try
            {
                await using var cmd = new MySqlCommand(sqlUpsert, conn);
                cmd.Parameters.AddWithValue("@sid", studentId);
                cmd.Parameters.AddWithValue("@date", row.Date.Date);
                cmd.Parameters.AddWithValue("@st", status);
                cmd.Parameters.AddWithValue("@sess", session);
                cmd.Parameters.AddWithValue("@rem", (object?)row.Remarks ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.ErrorCount++;
                result.Errors.Add($"Row {row.LineNumber}: Database error ({ex.Message}).");
            }
        }

        return result;
    }

    // ==========================================
    // 9. ACADEMIC SESSION, FEE SETTINGS & MULTI-MONTH PAYMENTS
    // ==========================================
    public async Task<List<StudentFeeItem>> GetStudentFeesAsync(int studentId)
    {
        const string sql = "SELECT id,fee_month,fee_amount,paid_amount,payment_date,status FROM student_fees WHERE student_id=@studentId ORDER BY fee_month DESC";
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync(); await using var command = new MySqlCommand(sql, connection); command.Parameters.AddWithValue("@studentId", studentId);
        await using var reader = await command.ExecuteReaderAsync(); var fees = new List<StudentFeeItem>();
        while (await reader.ReadAsync()) fees.Add(new StudentFeeItem { Id = reader.GetInt32(0), FeeMonth = reader.GetDateTime(1), FeeAmount = reader.GetDecimal(2), PaidAmount = reader.GetDecimal(3), PaymentDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4), Status = reader.GetString(5) }); return fees;
    }

    public async Task<AcademicSessionSetting> GetAcademicSessionAsync()
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT setting_key, setting_value FROM school_settings WHERE setting_key IN ('AcademicSession_StartMonth', 'AcademicSession_EndMonth', 'AcademicSession_Year')", conn);
        var session = new AcademicSessionSetting();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var k = reader.GetString(0);
            var v = reader.GetString(1);
            if (k == "AcademicSession_StartMonth" && int.TryParse(v, out var sm)) session.StartMonth = sm;
            if (k == "AcademicSession_EndMonth" && int.TryParse(v, out var em)) session.EndMonth = em;
            if (k == "AcademicSession_Year" && int.TryParse(v, out var yr)) session.Year = yr;
        }
        return session;
    }

    public async Task SaveAcademicSessionAsync(int startMonth, int endMonth, int year)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            INSERT INTO school_settings (setting_key, setting_value) VALUES 
            ('AcademicSession_StartMonth', @sm),
            ('AcademicSession_EndMonth', @em),
            ('AcademicSession_Year', @yr)
            ON DUPLICATE KEY UPDATE setting_value=VALUES(setting_value);";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sm", startMonth.ToString());
        cmd.Parameters.AddWithValue("@em", endMonth.ToString());
        cmd.Parameters.AddWithValue("@yr", year.ToString());
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ClassFeeSetting>> GetClassFeeSettingsAsync()
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT id, class_name, tuition_fee, bus_fee, boarding_fee, other_fee FROM fee_settings ORDER BY id", conn);
        var list = new List<ClassFeeSetting>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new ClassFeeSetting
            {
                Id = reader.GetInt32(0),
                ClassName = reader.GetString(1),
                TuitionFee = reader.GetDecimal(2),
                BusFee = reader.GetDecimal(3),
                BoardingFee = reader.GetDecimal(4),
                OtherFee = reader.GetDecimal(5)
            });
        }
        return list;
    }

    public async Task<ClassFeeSetting?> GetClassFeeSettingAsync(string className)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand("SELECT id, class_name, tuition_fee, bus_fee, boarding_fee, other_fee FROM fee_settings WHERE class_name=@cn LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@cn", className);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new ClassFeeSetting
            {
                Id = reader.GetInt32(0),
                ClassName = reader.GetString(1),
                TuitionFee = reader.GetDecimal(2),
                BusFee = reader.GetDecimal(3),
                BoardingFee = reader.GetDecimal(4),
                OtherFee = reader.GetDecimal(5)
            };
        }
        return null;
    }

    public async Task SaveClassFeeSettingAsync(ClassFeeSetting fee)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            INSERT INTO fee_settings (class_name, tuition_fee, bus_fee, boarding_fee, other_fee, monthly_fee, effective_from) 
            VALUES (@cn, @tf, @bf, @bdf, @of, @tf, '2026-01-01')
            ON DUPLICATE KEY UPDATE tuition_fee=@tf, bus_fee=@bf, boarding_fee=@bdf, other_fee=@of, monthly_fee=@tf;";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@cn", fee.ClassName);
        cmd.Parameters.AddWithValue("@tf", fee.TuitionFee);
        cmd.Parameters.AddWithValue("@bf", fee.BusFee);
        cmd.Parameters.AddWithValue("@bdf", fee.BoardingFee);
        cmd.Parameters.AddWithValue("@of", fee.OtherFee);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<StudentFeeScheduleSummary?> GetStudentFeeScheduleSummaryAsync(int studentId)
    {
        var student = await GetStudentAsync(studentId);
        if (student == null) return null;

        var session = await GetAcademicSessionAsync();
        var classSetting = await GetClassFeeSettingAsync(student.ClassName) ?? new ClassFeeSetting
        {
            ClassName = student.ClassName,
            TuitionFee = 1000m,
            BusFee = 500m,
            BoardingFee = 2000m,
            OtherFee = 0m
        };

        decimal tuition = classSetting.TuitionFee;
        decimal bus = student.UsesBus ? (student.BusFee > 0 ? student.BusFee : classSetting.BusFee) : 0m;
        decimal boarding = student.UsesBoarding ? (student.BoardingFee > 0 ? student.BoardingFee : classSetting.BoardingFee) : 0m;
        decimal other = student.OtherFee > 0 ? student.OtherFee : classSetting.OtherFee;

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sqlFees = @"
            SELECT id, fee_month, fee_amount, paid_amount, status, payment_date, fee_month_name, tuition_fee, bus_fee, boarding_fee, other_fee
            FROM student_fees 
            WHERE student_id=@sid";
        await using var cmdFees = new MySqlCommand(sqlFees, conn);
        cmdFees.Parameters.AddWithValue("@sid", studentId);
        
        var recordedFees = new List<(int Id, DateTime FeeMonth, decimal FeeAmount, decimal PaidAmount, string Status, DateTime? PaymentDate, string? MonthName)>();
        await using (var r = await cmdFees.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                recordedFees.Add((
                    r.GetInt32(0),
                    r.GetDateTime(1),
                    r.GetDecimal(2),
                    r.GetDecimal(3),
                    r.GetString(4),
                    r.IsDBNull(5) ? null : r.GetDateTime(5),
                    r.IsDBNull(6) ? null : r.GetString(6)
                ));
            }
        }

        var sessionMonths = session.GetSessionMonths();
        var monthlyList = new List<MonthlyFeeBreakdownItem>();

        foreach (var m in sessionMonths)
        {
            var match = recordedFees.FirstOrDefault(rf => 
                (rf.FeeMonth.Month == m.MonthNumber && rf.FeeMonth.Year == m.Year) ||
                (rf.MonthName != null && rf.MonthName.Equals(m.MonthName, StringComparison.OrdinalIgnoreCase)));

            if (match != default)
            {
                monthlyList.Add(new MonthlyFeeBreakdownItem
                {
                    MonthIndex = m.Index,
                    MonthNumber = m.MonthNumber,
                    Year = m.Year,
                    MonthName = m.MonthName,
                    FeeMonth = match.FeeMonth,
                    TuitionFee = tuition,
                    BusFee = bus,
                    BoardingFee = boarding,
                    OtherFee = other,
                    PaidAmount = match.PaidAmount,
                    Status = match.Status == "Paid" ? "Paid" : (match.PaidAmount > 0 ? "Partially Paid" : "Due"),
                    PaymentDate = match.PaymentDate,
                    StudentFeeId = match.Id
                });
            }
            else
            {
                monthlyList.Add(new MonthlyFeeBreakdownItem
                {
                    MonthIndex = m.Index,
                    MonthNumber = m.MonthNumber,
                    Year = m.Year,
                    MonthName = m.MonthName,
                    FeeMonth = m.FirstDayOfMonth,
                    TuitionFee = tuition,
                    BusFee = bus,
                    BoardingFee = boarding,
                    OtherFee = other,
                    PaidAmount = 0m,
                    Status = "Due",
                    PaymentDate = null,
                    StudentFeeId = null
                });
            }
        }

        return new StudentFeeScheduleSummary
        {
            StudentId = student.Id,
            AdmissionNumber = student.AdmissionNumber,
            FullName = student.FullName,
            ClassName = student.ClassName,
            UsesBus = student.UsesBus,
            BusFee = bus,
            UsesBoarding = student.UsesBoarding,
            BoardingFee = boarding,
            AcademicSession = session,
            MonthlyFees = monthlyList
        };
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
            return MapPaymentTransaction(reader);
        }
        return null;
    }

    public async Task<PaymentTransaction?> GetPaymentByIdAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT * FROM payment_transactions WHERE id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapPaymentTransaction(reader);
        }
        return null;
    }

    private static PaymentTransaction MapPaymentTransaction(MySqlDataReader reader)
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

    public async Task UpdatePaymentFailureAsync(string orderId, string reason)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE payment_transactions SET status = 'Failed', error_reason = @reason WHERE razorpay_order_id = @oid";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@reason", reason);
        cmd.Parameters.AddWithValue("@oid", orderId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<PaymentTransaction?> ProcessSuccessfulPaymentAsync(string orderId, string paymentId, string signature)
    {
        return await ProcessSuccessfulMultiMonthPaymentAsync(orderId, paymentId, signature, null);
    }

    public async Task<PaymentTransaction?> ProcessSuccessfulMultiMonthPaymentAsync(string orderId, string paymentId, string signature, List<int>? selectedMonthIndices)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            const string sqlPt = "SELECT id, student_id, amount, status FROM payment_transactions WHERE razorpay_order_id = @oid FOR UPDATE";
            await using var cmdPt = new MySqlCommand(sqlPt, conn, transaction);
            cmdPt.Parameters.AddWithValue("@oid", orderId);

            int ptId = 0;
            int studentId = 0;
            decimal amount = 0;
            string currentStatus = "";

            await using (var r = await cmdPt.ExecuteReaderAsync())
            {
                if (await r.ReadAsync())
                {
                    ptId = r.GetInt32(0);
                    studentId = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                    amount = r.GetDecimal(2);
                    currentStatus = r.GetString(3);
                }
            }

            if (ptId == 0)
            {
                await transaction.RollbackAsync();
                return null;
            }

            if (currentStatus == "Success")
            {
                await transaction.CommitAsync();
                return await GetPaymentByOrderIdAsync(orderId);
            }

            const string sqlUpdPt = @"
                UPDATE payment_transactions 
                SET razorpay_payment_id = @pid, signature = @sig, status = 'Success', paid_at = NOW() 
                WHERE id = @id";
            await using var cmdUpdPt = new MySqlCommand(sqlUpdPt, conn, transaction);
            cmdUpdPt.Parameters.AddWithValue("@pid", paymentId);
            cmdUpdPt.Parameters.AddWithValue("@sig", signature);
            cmdUpdPt.Parameters.AddWithValue("@id", ptId);
            await cmdUpdPt.ExecuteNonQueryAsync();

            var summary = await GetStudentFeeScheduleSummaryAsync(studentId);
            var receiptNumber = $"RCP{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}";

            if (summary != null)
            {
                var monthsToPay = summary.MonthlyFees
                    .Where(m => selectedMonthIndices == null || selectedMonthIndices.Count == 0 || selectedMonthIndices.Contains(m.MonthIndex))
                    .Where(m => m.Status != "Paid")
                    .ToList();

                foreach (var m in monthsToPay)
                {
                    int studentFeeId = 0;
                    if (m.StudentFeeId.HasValue && m.StudentFeeId.Value > 0)
                    {
                        studentFeeId = m.StudentFeeId.Value;
                        const string sqlUpdFee = @"
                            UPDATE student_fees 
                            SET paid_amount = fee_amount, status = 'Paid', payment_date = CURDATE(), 
                                tuition_fee = @tf, bus_fee = @bf, boarding_fee = @bdf, other_fee = @of, fee_month_name = @mn
                            WHERE id = @fid";
                        await using var cmdUpdFee = new MySqlCommand(sqlUpdFee, conn, transaction);
                        cmdUpdFee.Parameters.AddWithValue("@tf", m.TuitionFee);
                        cmdUpdFee.Parameters.AddWithValue("@bf", m.BusFee);
                        cmdUpdFee.Parameters.AddWithValue("@bdf", m.BoardingFee);
                        cmdUpdFee.Parameters.AddWithValue("@of", m.OtherFee);
                        cmdUpdFee.Parameters.AddWithValue("@mn", m.MonthName);
                        cmdUpdFee.Parameters.AddWithValue("@fid", studentFeeId);
                        await cmdUpdFee.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        const string sqlInsFee = @"
                            INSERT INTO student_fees (student_id, fee_month, fee_amount, paid_amount, payment_date, status, fee_month_name, tuition_fee, bus_fee, boarding_fee, other_fee)
                            VALUES (@sid, @fm, @fa, @fa, CURDATE(), 'Paid', @mn, @tf, @bf, @bdf, @of)";
                        await using var cmdInsFee = new MySqlCommand(sqlInsFee, conn, transaction);
                        cmdInsFee.Parameters.AddWithValue("@sid", studentId);
                        cmdInsFee.Parameters.AddWithValue("@fm", m.FeeMonth);
                        cmdInsFee.Parameters.AddWithValue("@fa", m.TotalFee);
                        cmdInsFee.Parameters.AddWithValue("@mn", m.MonthName);
                        cmdInsFee.Parameters.AddWithValue("@tf", m.TuitionFee);
                        cmdInsFee.Parameters.AddWithValue("@bf", m.BusFee);
                        cmdInsFee.Parameters.AddWithValue("@bdf", m.BoardingFee);
                        cmdInsFee.Parameters.AddWithValue("@of", m.OtherFee);
                        await cmdInsFee.ExecuteNonQueryAsync();
                        studentFeeId = (int)cmdInsFee.LastInsertedId;
                    }

                    const string sqlInsPay = @"
                        INSERT INTO fee_payments (student_fee_id, amount, payment_date, payment_method, receipt_number, notes)
                        VALUES (@sfid, @amt, NOW(), 'Razorpay', @rcp, @notes)";
                    await using var cmdInsPay = new MySqlCommand(sqlInsPay, conn, transaction);
                    cmdInsPay.Parameters.AddWithValue("@sfid", studentFeeId);
                    cmdInsPay.Parameters.AddWithValue("@amt", m.TotalFee);
                    cmdInsPay.Parameters.AddWithValue("@rcp", $"{receiptNumber}-{m.MonthIndex}");
                    cmdInsPay.Parameters.AddWithValue("@notes", $"Online Fee Payment for {m.MonthName} ({summary.ClassName}) - Payment ID: {paymentId} (Order: {orderId})");
                    await cmdInsPay.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
            return await GetPaymentByOrderIdAsync(orderId);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task RecordFeePaymentAsync(int studentFeeId, decimal amount, string? method = "Cash", string? notes = null, int? studentId = null, string? studentName = null, DateTime? feeMonth = null)
    {
        await using var connection = connectionFactory.CreateConnection(); await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var receiptNumber = $"RCP{DateTime.Now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}";
            const string insertSql = "INSERT INTO fee_payments (student_fee_id,amount,payment_date,payment_method,receipt_number,notes) VALUES (@id,@amount,NOW(),@method,@receipt,@notes)";
            await using (var insertCommand = new MySqlCommand(insertSql, connection, transaction))
            {
                insertCommand.Parameters.AddWithValue("@id", studentFeeId);
                insertCommand.Parameters.AddWithValue("@amount", amount);
                insertCommand.Parameters.AddWithValue("@method", method ?? "Cash");
                insertCommand.Parameters.AddWithValue("@receipt", receiptNumber);
                insertCommand.Parameters.AddWithValue("@notes", notes ?? (object)DBNull.Value);
                await insertCommand.ExecuteNonQueryAsync();
            }

            const string updateSql = "UPDATE student_fees SET paid_amount = paid_amount + @amount, payment_date = CURDATE(), status = CASE WHEN paid_amount + @amount >= fee_amount THEN 'Paid' ELSE 'Partially Paid' END WHERE id = @id";
            await using (var updateCommand = new MySqlCommand(updateSql, connection, transaction))
            {
                updateCommand.Parameters.AddWithValue("@id", studentFeeId);
                updateCommand.Parameters.AddWithValue("@amount", amount);
                await updateCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // ==========================================
    // 10. PAYROLL, SALARY & AUDIT (FROM MERGED_PAYROLL)
    // ==========================================
    public async Task LogAuditAsync(string action, string entityType, int? entityId, string description, int? userId = null)
    {
        try
        {
            await using var conn = connectionFactory.CreateConnection();
            await conn.OpenAsync();
            const string sql = "INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description) VALUES (@u, @a, @et, @eid, @d)";
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", userId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@a", action);
            cmd.Parameters.AddWithValue("@et", entityType);
            cmd.Parameters.AddWithValue("@eid", entityId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@d", description);
            await cmd.ExecuteNonQueryAsync();
        }
        catch {}
    }

    // =========================================================================
    // --- PAYROLL & SALARY SYSTEM (TEACHER & STAFF) ---
    // =========================================================================

    public static DateTime CalculateAnniversaryDate(DateTime joiningDate, int cycleIndex)
    {
        if (cycleIndex <= 0) return joiningDate.Date;
        int joiningDay = joiningDate.Day;
        int totalMonths = (joiningDate.Year * 12 + (joiningDate.Month - 1)) + cycleIndex;
        int targetYear = totalMonths / 12;
        int targetMonth = (totalMonths % 12) + 1;
        int daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);
        int anniversaryDay = Math.Min(joiningDay, daysInMonth);
        return new DateTime(targetYear, targetMonth, anniversaryDay);
    }

    public static (DateTime PeriodStart, DateTime PeriodEnd, DateTime DueDate) GetCycleDates(DateTime joiningDate, int cycleIndex)
    {
        DateTime start = (cycleIndex == 1) ? joiningDate.Date : CalculateAnniversaryDate(joiningDate, cycleIndex - 1);
        DateTime due = CalculateAnniversaryDate(joiningDate, cycleIndex);
        DateTime end = due.AddDays(-1);
        return (start, end, due);
    }

    public async Task EnsureEmployeeCyclesAsync(MySqlConnection conn, MySqlTransaction? transaction = null)
    {
        DateTime today = DateTime.Today;

        // 1. Teachers
        const string sqlTeachers = "SELECT id, employee_id, full_name, joining_date, salary, status FROM teachers";
        var teachers = new List<(int Id, string EmpId, string Name, DateTime? Joining, decimal Salary, string Status)>();
        await using (var cmd = new MySqlCommand(sqlTeachers, conn, transaction))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                teachers.Add((
                    r.GetInt32(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetDateTime(3),
                    r.FieldCount > 4 && !r.IsDBNull(4) ? r.GetDecimal(4) : 30000m,
                    r.GetString(5)
                ));
            }
        }

        foreach (var t in teachers)
        {
            if (t.Joining.HasValue)
            {
                await SyncSingleEmployeeCycleAsync("Teacher", t.Id, t.Joining.Value, t.Salary, t.Status, conn, transaction);
            }
        }

        // 2. Staff Members
        const string sqlStaff = "SELECT id, employee_id, full_name, joining_date, salary, status FROM staff_members";
        var staffList = new List<(int Id, string EmpId, string Name, DateTime Joining, decimal Salary, string Status)>();
        await using (var cmd = new MySqlCommand(sqlStaff, conn, transaction))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                staffList.Add((
                    r.GetInt32(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.GetDateTime(3),
                    r.GetDecimal(4),
                    r.GetString(5)
                ));
            }
        }

        foreach (var s in staffList)
        {
            await SyncSingleEmployeeCycleAsync("Staff", s.Id, s.Joining, s.Salary, s.Status, conn, transaction);
        }
    }

    private async Task SyncSingleEmployeeCycleAsync(string employeeType, int employeeId, DateTime joiningDate, decimal salary, string status, MySqlConnection conn, MySqlTransaction? transaction = null)
    {
        DateTime today = DateTime.Today;

        const string sqlCycles = "SELECT id, period_start, period_end, due_date, status, gross_salary, paid_amount FROM salary_cycles WHERE employee_type=@et AND employee_id=@eid ORDER BY period_start ASC";
        var cycles = new List<(int Id, DateTime Start, DateTime End, DateTime Due, string Status, decimal Gross, decimal Paid)>();
        await using (var cmd = new MySqlCommand(sqlCycles, conn, transaction))
        {
            cmd.Parameters.AddWithValue("@et", employeeType);
            cmd.Parameters.AddWithValue("@eid", employeeId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                cycles.Add((r.GetInt32(0), r.GetDateTime(1), r.GetDateTime(2), r.GetDateTime(3), r.GetString(4), r.GetDecimal(5), r.GetDecimal(6)));
            }
        }

        int cycleIndex = 1;
        while (true)
        {
            var (start, end, due) = GetCycleDates(joiningDate, cycleIndex);

            var existing = cycles.FirstOrDefault(c => c.Start.Date == start.Date);
            if (existing.Id > 0)
            {
                if (existing.Status == "Paid")
                {
                    cycleIndex++;
                    continue;
                }
                else
                {
                    string newStatus = today >= due.Date ? "Due" : "Scheduled";
                    if (existing.Status != newStatus && (existing.Status == "Due" || existing.Status == "Scheduled"))
                    {
                        const string sqlUpd = "UPDATE salary_cycles SET status=@st, due_date=@due, period_end=@pe WHERE id=@id";
                        await using var cmdUpd = new MySqlCommand(sqlUpd, conn, transaction);
                        cmdUpd.Parameters.AddWithValue("@st", newStatus);
                        cmdUpd.Parameters.AddWithValue("@due", due);
                        cmdUpd.Parameters.AddWithValue("@pe", end);
                        cmdUpd.Parameters.AddWithValue("@id", existing.Id);
                        await cmdUpd.ExecuteNonQueryAsync();
                    }
                    break;
                }
            }
            else
            {
                if (status != "Active" && today > due.Date)
                {
                    break;
                }

                string newStatus = today >= due.Date ? "Due" : "Scheduled";
                decimal gross = salary > 0 ? salary : (employeeType == "Teacher" ? 30000m : 20000m);
                const string sqlIns = @"
                    INSERT INTO salary_cycles (employee_id, employee_type, period_start, period_end, due_date, gross_salary, deductions, adjustments, net_salary, paid_amount, status)
                    VALUES (@eid, @et, @ps, @pe, @due, @gross, 0, 0, @gross, 0, @st)";
                await using var cmdIns = new MySqlCommand(sqlIns, conn, transaction);
                cmdIns.Parameters.AddWithValue("@eid", employeeId);
                cmdIns.Parameters.AddWithValue("@et", employeeType);
                cmdIns.Parameters.AddWithValue("@ps", start);
                cmdIns.Parameters.AddWithValue("@pe", end);
                cmdIns.Parameters.AddWithValue("@due", due);
                cmdIns.Parameters.AddWithValue("@gross", gross);
                cmdIns.Parameters.AddWithValue("@st", newStatus);
                try
                {
                    await cmdIns.ExecuteNonQueryAsync();
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    // Ignore duplicate key collision gracefully
                }
                break;
            }
        }
    }

    public async Task<PayrollSummary> GetPayrollSummaryAsync()
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await EnsureEmployeeCyclesAsync(conn);

        var summary = new PayrollSummary();

        // 1. Teacher stats
        const string sqlTeacherActive = "SELECT COUNT(*) FROM teachers WHERE status='Active'";
        await using (var cmd = new MySqlCommand(sqlTeacherActive, conn))
        {
            summary.TeacherActiveCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        const string sqlTeacherPaid = "SELECT IFNULL(SUM(amount), 0) FROM salary_payments WHERE employee_type='Teacher' AND payment_status='Paid'";
        await using (var cmd = new MySqlCommand(sqlTeacherPaid, conn))
        {
            summary.TeacherSalaryPaid = Convert.ToDecimal(await cmd.ExecuteScalarAsync());
        }

        const string sqlTeacherDue = @"
            SELECT IFNULL(SUM(net_salary - paid_amount), 0), COUNT(DISTINCT employee_id) 
            FROM salary_cycles 
            WHERE employee_type='Teacher' AND status='Due'";
        await using (var cmd = new MySqlCommand(sqlTeacherDue, conn))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                summary.TeacherSalaryDue = r.GetDecimal(0);
                summary.TeachersAwaitingPayment = r.GetInt32(1);
            }
        }

        // 2. Staff stats
        const string sqlStaffActive = "SELECT COUNT(*) FROM staff_members WHERE status='Active'";
        await using (var cmd = new MySqlCommand(sqlStaffActive, conn))
        {
            summary.StaffActiveCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        const string sqlStaffPaid = "SELECT IFNULL(SUM(amount), 0) FROM salary_payments WHERE employee_type='Staff' AND payment_status='Paid'";
        await using (var cmd = new MySqlCommand(sqlStaffPaid, conn))
        {
            summary.StaffSalaryPaid = Convert.ToDecimal(await cmd.ExecuteScalarAsync());
        }

        const string sqlStaffDue = @"
            SELECT IFNULL(SUM(net_salary - paid_amount), 0), COUNT(DISTINCT employee_id) 
            FROM salary_cycles 
            WHERE employee_type='Staff' AND status='Due'";
        await using (var cmd = new MySqlCommand(sqlStaffDue, conn))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                summary.StaffSalaryDue = r.GetDecimal(0);
                summary.StaffAwaitingPayment = r.GetInt32(1);
            }
        }

        // 3. Combined stats
        summary.TotalSalaryDue = summary.TeacherSalaryDue + summary.StaffSalaryDue;
        summary.TotalSalaryPaid = summary.TeacherSalaryPaid + summary.StaffSalaryPaid;
        summary.TotalEmployeesDue = summary.TeachersAwaitingPayment + summary.StaffAwaitingPayment;

        const string sqlPaidEmployees = "SELECT COUNT(DISTINCT CONCAT(employee_type, '_', employee_id)) FROM salary_payments WHERE payment_status='Paid'";
        await using (var cmd = new MySqlCommand(sqlPaidEmployees, conn))
        {
            summary.TotalEmployeesPaid = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        return summary;
    }

    public async Task<List<EmployeePayrollItem>> GetDueSalariesAsync()
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await EnsureEmployeeCyclesAsync(conn);

        var dueList = new List<EmployeePayrollItem>();

        // Teachers due
        const string sqlTeachers = @"
            SELECT sc.id, sc.employee_id, t.employee_id, t.full_name, t.subject, t.joining_date, t.salary, t.status,
                   sc.period_start, sc.period_end, sc.due_date, sc.gross_salary, sc.deductions, sc.adjustments, sc.net_salary, sc.paid_amount, sc.status
            FROM salary_cycles sc
            INNER JOIN teachers t ON sc.employee_id = t.id
            WHERE sc.employee_type = 'Teacher' AND sc.status = 'Due' AND t.status = 'Active'
            ORDER BY sc.due_date ASC";
        await using (var cmd = new MySqlCommand(sqlTeachers, conn))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                dueList.Add(new EmployeePayrollItem
                {
                    CurrentCycleId = r.GetInt32(0),
                    EmployeeId = r.GetInt32(1),
                    EmployeeType = "Teacher",
                    EmployeeCode = r.GetString(2),
                    FullName = r.GetString(3),
                    DepartmentOrSubject = r.GetString(4),
                    JoiningDate = r.IsDBNull(5) ? DateTime.Today : r.GetDateTime(5),
                    Salary = r.GetDecimal(6),
                    EmploymentStatus = r.GetString(7),
                    CurrentCycleStart = r.GetDateTime(8),
                    CurrentCycleEnd = r.GetDateTime(9),
                    DueDate = r.GetDateTime(10),
                    GrossSalary = r.GetDecimal(11),
                    Deductions = r.GetDecimal(12),
                    Adjustments = r.GetDecimal(13),
                    NetSalary = r.GetDecimal(14),
                    PaidAmount = r.GetDecimal(15),
                    Status = r.GetString(16)
                });
            }
        }

        // Staff due
        const string sqlStaff = @"
            SELECT sc.id, sc.employee_id, s.employee_id, s.full_name, s.department, s.joining_date, s.salary, s.status,
                   sc.period_start, sc.period_end, sc.due_date, sc.gross_salary, sc.deductions, sc.adjustments, sc.net_salary, sc.paid_amount, sc.status
            FROM salary_cycles sc
            INNER JOIN staff_members s ON sc.employee_id = s.id
            WHERE sc.employee_type = 'Staff' AND sc.status = 'Due' AND s.status = 'Active'
            ORDER BY sc.due_date ASC";
        await using (var cmd = new MySqlCommand(sqlStaff, conn))
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            while (await r.ReadAsync())
            {
                dueList.Add(new EmployeePayrollItem
                {
                    CurrentCycleId = r.GetInt32(0),
                    EmployeeId = r.GetInt32(1),
                    EmployeeType = "Staff",
                    EmployeeCode = r.GetString(2),
                    FullName = r.GetString(3),
                    DepartmentOrSubject = r.GetString(4),
                    JoiningDate = r.GetDateTime(5),
                    Salary = r.GetDecimal(6),
                    EmploymentStatus = r.GetString(7),
                    CurrentCycleStart = r.GetDateTime(8),
                    CurrentCycleEnd = r.GetDateTime(9),
                    DueDate = r.GetDateTime(10),
                    GrossSalary = r.GetDecimal(11),
                    Deductions = r.GetDecimal(12),
                    Adjustments = r.GetDecimal(13),
                    NetSalary = r.GetDecimal(14),
                    PaidAmount = r.GetDecimal(15),
                    Status = r.GetString(16)
                });
            }
        }

        return dueList.OrderBy(d => d.DueDate).ToList();
    }


    public async Task<List<EmployeePayrollItem>> GetEmployeePayrollListAsync(string? typeFilter = null, string? statusFilter = null, string? search = null)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await EnsureEmployeeCyclesAsync(conn);

        var list = new List<EmployeePayrollItem>();

        // 1. Teachers
        if (string.IsNullOrEmpty(typeFilter) || typeFilter.Equals("Teacher", StringComparison.OrdinalIgnoreCase) || typeFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            const string sqlTeachers = @"
                SELECT t.id, t.employee_id, t.full_name, t.subject, t.joining_date, t.salary, t.status,
                       sc.id, sc.period_start, sc.period_end, sc.due_date, sc.gross_salary, sc.deductions, sc.adjustments, sc.net_salary, sc.paid_amount, sc.status,
                       ba.id as bank_id, ba.bank_name, ba.account_number, ba.ifsc_code, ba.account_holder_name
                FROM teachers t
                LEFT JOIN salary_cycles sc ON sc.employee_type = 'Teacher' AND sc.employee_id = t.id
                     AND sc.id = (SELECT id FROM salary_cycles WHERE employee_type='Teacher' AND employee_id=t.id ORDER BY (status != 'Paid') DESC, period_start DESC LIMIT 1)
                LEFT JOIN employee_bank_accounts ba ON ba.employee_type = 'Teacher' AND ba.employee_id = t.id AND ba.is_active = 1";
            await using var cmd = new MySqlCommand(sqlTeachers, conn);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var joining = r.IsDBNull(4) ? DateTime.Today : r.GetDateTime(4);
                var salary = r.FieldCount > 5 && !r.IsDBNull(5) ? r.GetDecimal(5) : 30000m;
                bool hasCycle = !r.IsDBNull(7);
                bool hasBank = !r.IsDBNull(17);
                string? acctNum = hasBank && !r.IsDBNull(19) ? r.GetString(19) : null;
                string? maskedAcct = string.IsNullOrEmpty(acctNum) ? null :
                    acctNum.Length > 4 ? new string('X', Math.Max(0, acctNum.Length - 4)) + acctNum[^4..] : acctNum;

                var item = new EmployeePayrollItem
                {
                    EmployeeId = r.GetInt32(0),
                    EmployeeType = "Teacher",
                    EmployeeCode = r.GetString(1),
                    FullName = r.GetString(2),
                    DepartmentOrSubject = r.GetString(3),
                    JoiningDate = joining,
                    Salary = salary,
                    EmploymentStatus = r.GetString(6),
                    CurrentCycleId = hasCycle ? r.GetInt32(7) : 0,
                    CurrentCycleStart = hasCycle ? r.GetDateTime(8) : joining,
                    CurrentCycleEnd = hasCycle ? r.GetDateTime(9) : joining.AddMonths(1).AddDays(-1),
                    DueDate = hasCycle ? r.GetDateTime(10) : joining.AddMonths(1),
                    GrossSalary = hasCycle ? r.GetDecimal(11) : salary,
                    Deductions = hasCycle ? r.GetDecimal(12) : 0m,
                    Adjustments = hasCycle ? r.GetDecimal(13) : 0m,
                    NetSalary = hasCycle ? r.GetDecimal(14) : salary,
                    PaidAmount = hasCycle ? r.GetDecimal(15) : 0m,
                    Status = hasCycle ? r.GetString(16) : (DateTime.Today >= joining.AddMonths(1) ? "Due" : "Scheduled"),
                    HasBankAccount = hasBank,
                    BankName = hasBank && !r.IsDBNull(18) ? r.GetString(18) : null,
                    MaskedBankAccount = maskedAcct,
                    IfscCode = hasBank && !r.IsDBNull(20) ? r.GetString(20) : null,
                    AccountHolderName = hasBank && !r.IsDBNull(21) ? r.GetString(21) : null
                };
                list.Add(item);
            }
        }

        // 2. Staff
        if (string.IsNullOrEmpty(typeFilter) || typeFilter.Equals("Staff", StringComparison.OrdinalIgnoreCase) || typeFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            const string sqlStaff = @"
                SELECT s.id, s.employee_id, s.full_name, s.department, s.joining_date, s.salary, s.status,
                       sc.id, sc.period_start, sc.period_end, sc.due_date, sc.gross_salary, sc.deductions, sc.adjustments, sc.net_salary, sc.paid_amount, sc.status,
                       ba.id as bank_id, ba.bank_name, ba.account_number, ba.ifsc_code, ba.account_holder_name
                FROM staff_members s
                LEFT JOIN salary_cycles sc ON sc.employee_type = 'Staff' AND sc.employee_id = s.id
                     AND sc.id = (SELECT id FROM salary_cycles WHERE employee_type='Staff' AND employee_id=s.id ORDER BY (status != 'Paid') DESC, period_start DESC LIMIT 1)
                LEFT JOIN employee_bank_accounts ba ON ba.employee_type = 'Staff' AND ba.employee_id = s.id AND ba.is_active = 1";
            await using var cmd = new MySqlCommand(sqlStaff, conn);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var joining = r.GetDateTime(4);
                var salary = r.GetDecimal(5);
                bool hasCycle = !r.IsDBNull(7);
                bool hasBank = !r.IsDBNull(17);
                string? acctNum = hasBank && !r.IsDBNull(19) ? r.GetString(19) : null;
                string? maskedAcct = string.IsNullOrEmpty(acctNum) ? null :
                    acctNum.Length > 4 ? new string('X', Math.Max(0, acctNum.Length - 4)) + acctNum[^4..] : acctNum;

                var item = new EmployeePayrollItem
                {
                    EmployeeId = r.GetInt32(0),
                    EmployeeType = "Staff",
                    EmployeeCode = r.GetString(1),
                    FullName = r.GetString(2),
                    DepartmentOrSubject = r.GetString(3),
                    JoiningDate = joining,
                    Salary = salary,
                    EmploymentStatus = r.GetString(6),
                    CurrentCycleId = hasCycle ? r.GetInt32(7) : 0,
                    CurrentCycleStart = hasCycle ? r.GetDateTime(8) : joining,
                    CurrentCycleEnd = hasCycle ? r.GetDateTime(9) : joining.AddMonths(1).AddDays(-1),
                    DueDate = hasCycle ? r.GetDateTime(10) : joining.AddMonths(1),
                    GrossSalary = hasCycle ? r.GetDecimal(11) : salary,
                    Deductions = hasCycle ? r.GetDecimal(12) : 0m,
                    Adjustments = hasCycle ? r.GetDecimal(13) : 0m,
                    NetSalary = hasCycle ? r.GetDecimal(14) : salary,
                    PaidAmount = hasCycle ? r.GetDecimal(15) : 0m,
                    Status = hasCycle ? r.GetString(16) : (DateTime.Today >= joining.AddMonths(1) ? "Due" : "Scheduled"),
                    HasBankAccount = hasBank,
                    BankName = hasBank && !r.IsDBNull(18) ? r.GetString(18) : null,
                    MaskedBankAccount = maskedAcct,
                    IfscCode = hasBank && !r.IsDBNull(20) ? r.GetString(20) : null,
                    AccountHolderName = hasBank && !r.IsDBNull(21) ? r.GetString(21) : null
                };
                list.Add(item);
            }
        }

        var result = list.AsEnumerable();
        if (!string.IsNullOrEmpty(statusFilter) && !statusFilter.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            result = result.Where(x => x.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrEmpty(search))
        {
            var q = search.Trim();
            result = result.Where(x => x.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)
                                    || x.EmployeeCode.Contains(q, StringComparison.OrdinalIgnoreCase)
                                    || x.DepartmentOrSubject.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return result.OrderBy(x => x.EmployeeType).ThenBy(x => x.FullName).ToList();
    }

    public async Task<List<SalaryPaymentRecord>> GetSalaryPaymentHistoryAsync(string? search = null, int limit = 100)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sql = @"
            SELECT sp.id, sp.salary_cycle_id, sp.employee_id, sp.employee_type, sp.amount, sp.payment_method,
                   sp.transaction_reference, sp.payment_status, sp.payment_date, sp.notes, sp.created_by,
                   sc.period_start, sc.period_end,
                   CASE WHEN sp.employee_type='Teacher' THEN (SELECT full_name FROM teachers WHERE id=sp.employee_id)
                        ELSE (SELECT full_name FROM staff_members WHERE id=sp.employee_id) END as emp_name,
                   CASE WHEN sp.employee_type='Teacher' THEN (SELECT employee_id FROM teachers WHERE id=sp.employee_id)
                        ELSE (SELECT employee_id FROM staff_members WHERE id=sp.employee_id) END as emp_code
            FROM salary_payments sp
            INNER JOIN salary_cycles sc ON sp.salary_cycle_id = sc.id
            ORDER BY sp.payment_date DESC
            LIMIT @lim";

        var payments = new List<SalaryPaymentRecord>();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@lim", limit);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            payments.Add(new SalaryPaymentRecord
            {
                Id = r.GetInt32(0),
                SalaryCycleId = r.GetInt32(1),
                EmployeeId = r.GetInt32(2),
                EmployeeType = r.GetString(3),
                Amount = r.GetDecimal(4),
                PaymentMethod = r.GetString(5),
                TransactionReference = r.IsDBNull(6) ? null : r.GetString(6),
                PaymentStatus = r.GetString(7),
                PaymentDate = r.GetDateTime(8),
                Notes = r.IsDBNull(9) ? null : r.GetString(9),
                CreatedBy = r.IsDBNull(10) ? null : r.GetString(10),
                PeriodStart = r.GetDateTime(11),
                PeriodEnd = r.GetDateTime(12),
                EmployeeName = r.IsDBNull(13) ? "Unknown" : r.GetString(13),
                EmployeeCode = r.IsDBNull(14) ? "" : r.GetString(14)
            });
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.Trim();
            return payments.Where(p => p.EmployeeName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                                       p.EmployeeCode.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                                       (p.TransactionReference != null && p.TransactionReference.Contains(s, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        return payments;
    }

    public async Task<List<SalaryCycle>> GetEmployeeSalaryHistoryAsync(string employeeType, int employeeId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        string nameQuery = employeeType == "Teacher"
            ? "SELECT full_name, employee_id FROM teachers WHERE id=@id"
            : "SELECT full_name, employee_id FROM staff_members WHERE id=@id";
        string empName = "";
        string empCode = "";
        await using (var cmdName = new MySqlCommand(nameQuery, conn))
        {
            cmdName.Parameters.AddWithValue("@id", employeeId);
            await using var rName = await cmdName.ExecuteReaderAsync();
            if (await rName.ReadAsync())
            {
                empName = rName.GetString(0);
                empCode = rName.GetString(1);
            }
        }

        const string sql = @"
            SELECT id, employee_id, employee_type, period_start, period_end, due_date, gross_salary,
                   deductions, adjustments, net_salary, paid_amount, status, notes, created_at, updated_at
            FROM salary_cycles
            WHERE employee_type=@et AND employee_id=@eid
            ORDER BY period_start DESC";

        var cycles = new List<SalaryCycle>();
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@et", employeeType);
        cmd.Parameters.AddWithValue("@eid", employeeId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            cycles.Add(new SalaryCycle
            {
                Id = r.GetInt32(0),
                EmployeeId = r.GetInt32(1),
                EmployeeType = r.GetString(2),
                PeriodStart = r.GetDateTime(3),
                PeriodEnd = r.GetDateTime(4),
                DueDate = r.GetDateTime(5),
                GrossSalary = r.GetDecimal(6),
                Deductions = r.GetDecimal(7),
                Adjustments = r.GetDecimal(8),
                NetSalary = r.GetDecimal(9),
                PaidAmount = r.GetDecimal(10),
                Status = r.GetString(11),
                Notes = r.IsDBNull(12) ? null : r.GetString(12),
                CreatedAt = r.GetDateTime(13),
                UpdatedAt = r.GetDateTime(14),
                EmployeeName = empName,
                EmployeeCode = empCode
            });
        }

        return cycles;
    }

    

    public async Task<EmployeeBankAccount?> GetEmployeeBankAccountAsync(string employeeType, int employeeId)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            SELECT id, employee_type, employee_id, account_holder_name, account_number, ifsc_code, bank_name, account_type, is_verified, is_active, created_at, updated_at
            FROM employee_bank_accounts
            WHERE employee_type=@et AND employee_id=@eid AND is_active=1
            LIMIT 1";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@et", employeeType);
        cmd.Parameters.AddWithValue("@eid", employeeId);
        await using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
        {
            return new EmployeeBankAccount
            {
                Id = r.GetInt32(0),
                EmployeeType = r.GetString(1),
                EmployeeId = r.GetInt32(2),
                AccountHolderName = r.GetString(3),
                AccountNumber = r.GetString(4),
                IfscCode = r.GetString(5),
                BankName = r.GetString(6),
                AccountType = r.GetString(7),
                IsVerified = r.GetBoolean(8),
                IsActive = r.GetBoolean(9),
                CreatedAt = r.GetDateTime(10),
                UpdatedAt = r.GetDateTime(11)
            };
        }
        return null;
    }

    public async Task<EmployeeBankAccount> SaveEmployeeBankAccountAsync(SaveBankAccountRequest req, string adminUser)
    {
        if (string.IsNullOrWhiteSpace(req.AccountHolderName))
            throw new ArgumentException("Account holder name is required.");
        if (string.IsNullOrWhiteSpace(req.AccountNumber) || req.AccountNumber.Length < 6)
            throw new ArgumentException("Valid bank account number is required (min 6 digits).");
        if (!string.IsNullOrWhiteSpace(req.ConfirmAccountNumber) && req.AccountNumber != req.ConfirmAccountNumber)
            throw new ArgumentException("Bank account numbers do not match.");
        if (string.IsNullOrWhiteSpace(req.IfscCode) || req.IfscCode.Length < 4)
            throw new ArgumentException("Valid IFSC code is required.");
        if (string.IsNullOrWhiteSpace(req.BankName))
            throw new ArgumentException("Bank name is required.");

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sql = @"
            INSERT INTO employee_bank_accounts (employee_type, employee_id, account_holder_name, account_number, ifsc_code, bank_name, account_type, is_verified, is_active)
            VALUES (@et, @eid, @name, @num, @ifsc, @bank, @type, 1, 1)
            ON DUPLICATE KEY UPDATE 
                account_holder_name=@name, account_number=@num, ifsc_code=@ifsc, bank_name=@bank, account_type=@type, is_verified=1, is_active=1, updated_at=NOW();";

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@et", req.EmployeeType);
        cmd.Parameters.AddWithValue("@eid", req.EmployeeId);
        cmd.Parameters.AddWithValue("@name", req.AccountHolderName.Trim());
        cmd.Parameters.AddWithValue("@num", req.AccountNumber.Trim());
        cmd.Parameters.AddWithValue("@ifsc", req.IfscCode.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@bank", req.BankName.Trim());
        cmd.Parameters.AddWithValue("@type", string.IsNullOrWhiteSpace(req.AccountType) ? "Savings" : req.AccountType.Trim());
        await cmd.ExecuteNonQueryAsync();

        await LogAuditAsync("SAVE_BANK_ACCOUNT", "EmployeeBankAccount", req.EmployeeId, $"Saved bank details for {req.EmployeeType} #{req.EmployeeId} ({req.BankName} ending {req.AccountNumber[^4..]}) by {adminUser}");

        var saved = await GetEmployeeBankAccountAsync(req.EmployeeType, req.EmployeeId);
        return saved!;
    }

    public async Task<SalaryPaymentRecord> RecordSalaryPaymentAsync(PaySalaryRequest req, string adminUser)
    {
        if (req.Amount <= 0)
        {
            throw new ArgumentException("Salary payment amount must be greater than zero.");
        }

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        using var transaction = await conn.BeginTransactionAsync();

        try
        {
            // 1. Fetch & lock the cycle row
            const string sqlLock = "SELECT id, employee_id, employee_type, gross_salary, deductions, adjustments, net_salary, paid_amount, status, period_start, period_end FROM salary_cycles WHERE id=@id FOR UPDATE";
            await using var cmdLock = new MySqlCommand(sqlLock, conn, transaction);
            cmdLock.Parameters.AddWithValue("@id", req.SalaryCycleId);
            int cycleId = 0, empId = 0;
            string empType = "", cycleStatus = "";
            decimal gross = 0m, deductions = 0m, adjustments = 0m, net = 0m, paid = 0m;
            DateTime pStart = DateTime.Today, pEnd = DateTime.Today;

            await using (var r = await cmdLock.ExecuteReaderAsync())
            {
                if (!await r.ReadAsync())
                {
                    throw new KeyNotFoundException($"Salary cycle #{req.SalaryCycleId} not found.");
                }
                cycleId = r.GetInt32(0);
                empId = r.GetInt32(1);
                empType = r.GetString(2);
                gross = r.GetDecimal(3);
                deductions = r.GetDecimal(4);
                adjustments = r.GetDecimal(5);
                net = r.GetDecimal(6);
                paid = r.GetDecimal(7);
                cycleStatus = r.GetString(8);
                pStart = r.GetDateTime(9);
                pEnd = r.GetDateTime(10);
            }

            // Duplicate payment protection
            if (cycleStatus == "Paid" || paid >= net)
            {
                throw new InvalidOperationException($"Salary cycle #{cycleId} ({pStart:dd MMM yyyy} - {pEnd:dd MMM yyyy}) is already marked as Paid.");
            }

            // Check employee bank account
            const string sqlCheckBank = "SELECT account_holder_name, account_number, ifsc_code, bank_name FROM employee_bank_accounts WHERE employee_type=@et AND employee_id=@eid AND is_active=1 LIMIT 1";
            await using var cmdBank = new MySqlCommand(sqlCheckBank, conn, transaction);
            cmdBank.Parameters.AddWithValue("@et", empType);
            cmdBank.Parameters.AddWithValue("@eid", empId);
            string? bankName = null, acctNum = null;
            await using (var rBank = await cmdBank.ExecuteReaderAsync())
            {
                if (await rBank.ReadAsync())
                {
                    bankName = rBank.GetString(3);
                    acctNum = rBank.GetString(1);
                }
            }

            // 2. Compute final figures
            decimal newDeductions = req.Deductions > 0 ? req.Deductions : deductions;
            decimal newAdjustments = req.Adjustments != 0 ? req.Adjustments : adjustments;
            decimal calculatedNet = Math.Max(0, gross - newDeductions + newAdjustments);
            decimal newPaidAmount = paid + req.Amount;
            string newStatus = newPaidAmount >= calculatedNet ? "Paid" : "Partially Paid";

            // 3. Generate receipt / transaction reference
            string reference = req.TransactionReference;
            if (string.IsNullOrWhiteSpace(reference))
            {
                string prefix = req.PaymentMethod.Contains("UPI", StringComparison.OrdinalIgnoreCase) ? "UPI" :
                                req.PaymentMethod.Contains("Cash", StringComparison.OrdinalIgnoreCase) ? "CSH" :
                                req.PaymentMethod.Contains("Cheque", StringComparison.OrdinalIgnoreCase) ? "CHQ" : "PAY";
                reference = $"{prefix}-{DateTime.Now:yyyyMMdd}-{new Random().Next(10000, 99999)}";
            }

            string payoutNotes = req.Notes ?? "Salary payment confirmation";
            if (!string.IsNullOrEmpty(bankName) && !string.IsNullOrEmpty(acctNum) && acctNum.Length >= 4)
            {
                payoutNotes += $" [Payout to {bankName} ending in {acctNum[^4..]}]";
            }

            // 4. Insert payment record
            const string sqlInsPay = @"
                INSERT INTO salary_payments (salary_cycle_id, employee_id, employee_type, amount, payment_method, transaction_reference, payment_status, payment_date, notes, created_by)
                VALUES (@cid, @eid, @et, @amt, @pm, @ref, 'Paid', NOW(), @notes, @by);
                SELECT LAST_INSERT_ID();";
            await using var cmdInsPay = new MySqlCommand(sqlInsPay, conn, transaction);
            cmdInsPay.Parameters.AddWithValue("@cid", cycleId);
            cmdInsPay.Parameters.AddWithValue("@eid", empId);
            cmdInsPay.Parameters.AddWithValue("@et", empType);
            cmdInsPay.Parameters.AddWithValue("@amt", req.Amount);
            cmdInsPay.Parameters.AddWithValue("@pm", string.IsNullOrWhiteSpace(req.PaymentMethod) ? "Bank Transfer" : req.PaymentMethod);
            cmdInsPay.Parameters.AddWithValue("@ref", reference);
            cmdInsPay.Parameters.AddWithValue("@notes", payoutNotes);
            cmdInsPay.Parameters.AddWithValue("@by", adminUser);
            int paymentId = Convert.ToInt32(await cmdInsPay.ExecuteScalarAsync());

            // 5. Update cycle status
            const string sqlUpdCycle = @"
                UPDATE salary_cycles 
                SET deductions=@ded, adjustments=@adj, net_salary=@net, paid_amount=@paid, status=@st, notes=@notes
                WHERE id=@id";
            await using var cmdUpdCycle = new MySqlCommand(sqlUpdCycle, conn, transaction);
            cmdUpdCycle.Parameters.AddWithValue("@ded", newDeductions);
            cmdUpdCycle.Parameters.AddWithValue("@adj", newAdjustments);
            cmdUpdCycle.Parameters.AddWithValue("@net", calculatedNet);
            cmdUpdCycle.Parameters.AddWithValue("@paid", newPaidAmount);
            cmdUpdCycle.Parameters.AddWithValue("@st", newStatus);
            cmdUpdCycle.Parameters.AddWithValue("@notes", payoutNotes);
            cmdUpdCycle.Parameters.AddWithValue("@id", cycleId);
            await cmdUpdCycle.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            await LogAuditAsync("SALARY_PAYMENT", "SalaryCycle", cycleId, $"Paid {req.Amount:C} to {empType} #{empId} via {req.PaymentMethod} (Ref: {reference})");

            return new SalaryPaymentRecord
            {
                Id = paymentId,
                SalaryCycleId = cycleId,
                EmployeeId = empId,
                EmployeeType = empType,
                Amount = req.Amount,
                PaymentMethod = req.PaymentMethod,
                TransactionReference = reference,
                PaymentStatus = "Paid",
                PaymentDate = DateTime.Now,
                Notes = payoutNotes,
                CreatedBy = adminUser,
                PeriodStart = pStart,
                PeriodEnd = pEnd
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<BulkPayrollResult> ProcessBulkSalaryPayoutAsync(List<int> cycleIds, string adminUser)
    {
        var result = new BulkPayrollResult();
        if (cycleIds == null || cycleIds.Count == 0)
        {
            result.ErrorMessages.Add("No salary cycles selected for payment.");
            return result;
        }

        foreach (var cycleId in cycleIds)
        {
            result.TotalProcessed++;
            try
            {
                await using var conn = connectionFactory.CreateConnection();
                await conn.OpenAsync();
                const string sqlLookup = @"
                    SELECT sc.id, sc.employee_id, sc.employee_type, sc.net_salary, sc.paid_amount, sc.status,
                           ba.id as bank_id,
                           CASE WHEN sc.employee_type='Teacher' THEN (SELECT full_name FROM teachers WHERE id=sc.employee_id)
                                ELSE (SELECT full_name FROM staff_members WHERE id=sc.employee_id) END as emp_name
                    FROM salary_cycles sc
                    LEFT JOIN employee_bank_accounts ba ON ba.employee_type = sc.employee_type AND ba.employee_id = sc.employee_id AND ba.is_active = 1
                    WHERE sc.id = @id";
                await using var cmd = new MySqlCommand(sqlLookup, conn);
                cmd.Parameters.AddWithValue("@id", cycleId);

                int empId = 0;
                string empType = "", status = "", empName = "";
                decimal net = 0m, paid = 0m;
                bool hasBank = false;

                await using (var r = await cmd.ExecuteReaderAsync())
                {
                    if (!await r.ReadAsync())
                    {
                        result.TotalFailed++;
                        result.ErrorMessages.Add($"Cycle #{cycleId} not found.");
                        continue;
                    }
                    empId = r.GetInt32(1);
                    empType = r.GetString(2);
                    net = r.GetDecimal(3);
                    paid = r.GetDecimal(4);
                    status = r.GetString(5);
                    hasBank = !r.IsDBNull(6);
                    empName = r.IsDBNull(7) ? $"{empType} #{empId}" : r.GetString(7);
                }

                if (status == "Paid" || paid >= net)
                {
                    result.ErrorMessages.Add($"{empName} is already paid for this cycle.");
                    continue;
                }

                if (!hasBank)
                {
                    result.TotalFailed++;
                    result.MissingBankEmployees.Add(empName);
                    result.ErrorMessages.Add($"{empName} is missing bank/payout details.");
                    continue;
                }

                decimal payable = Math.Max(0, net - paid);
                var payReq = new PaySalaryRequest
                {
                    SalaryCycleId = cycleId,
                    EmployeeId = empId,
                    EmployeeType = empType,
                    Amount = payable,
                    PaymentMethod = "Bank Transfer",
                    Notes = "Bulk automated payroll disbursement"
                };

                var payment = await RecordSalaryPaymentAsync(payReq, adminUser);
                result.TotalSuccess++;
                result.TotalAmountPaid += payment.Amount;
                result.SuccessMessages.Add($"Paid {payment.Amount:C} to {empName} (Ref: {payment.TransactionReference})");
            }
            catch (Exception ex)
            {
                result.TotalFailed++;
                result.ErrorMessages.Add($"Cycle #{cycleId} error: {ex.Message}");
            }
        }

        return result;
    }

public async Task<List<StaffMember>> GetStaffMembersAsync(string? search = null)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT id, employee_id, full_name, phone, email, department, designation, joining_date, salary, status FROM staff_members WHERE @s='' OR full_name LIKE CONCAT('%',@s,'%') OR employee_id LIKE CONCAT('%',@s,'%') OR department LIKE CONCAT('%',@s,'%') ORDER BY full_name";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@s", search?.Trim() ?? "");
        var list = new List<StaffMember>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new StaffMember
            {
                Id = r.GetInt32(0),
                EmployeeId = r.GetString(1),
                FullName = r.GetString(2),
                Phone = r.GetString(3),
                Email = r.IsDBNull(4) ? "" : r.GetString(4),
                Department = r.GetString(5),
                Designation = r.GetString(6),
                JoiningDate = r.GetDateTime(7),
                Salary = r.GetDecimal(8),
                Status = r.GetString(9)
            });
        }
        return list;
    }

    public async Task<StaffMember?> GetStaffMemberAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT id, employee_id, full_name, phone, email, department, designation, joining_date, salary, status FROM staff_members WHERE id=@id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (await r.ReadAsync())
        {
            return new StaffMember
            {
                Id = r.GetInt32(0),
                EmployeeId = r.GetString(1),
                FullName = r.GetString(2),
                Phone = r.GetString(3),
                Email = r.IsDBNull(4) ? "" : r.GetString(4),
                Department = r.GetString(5),
                Designation = r.GetString(6),
                JoiningDate = r.GetDateTime(7),
                Salary = r.GetDecimal(8),
                Status = r.GetString(9)
            };
        }
        return null;
    }

    public async Task CreateStaffMemberAsync(StaffMember staff)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        using var trans = await conn.BeginTransactionAsync();

        try
        {
            const string sqlIns = "INSERT INTO staff_members (employee_id, full_name, phone, email, department, designation, joining_date, salary, status) VALUES (@emp, @name, @phone, @email, @dept, @desig, @joining, @salary, @status)";
            await using var cmdIns = new MySqlCommand(sqlIns, conn, trans);
            cmdIns.Parameters.AddWithValue("@emp", $"TMP-{Guid.NewGuid():N}"[..20]);
            cmdIns.Parameters.AddWithValue("@name", staff.FullName);
            cmdIns.Parameters.AddWithValue("@phone", staff.Phone ?? "");
            cmdIns.Parameters.AddWithValue("@email", staff.Email ?? "");
            cmdIns.Parameters.AddWithValue("@dept", staff.Department ?? "Administration");
            cmdIns.Parameters.AddWithValue("@desig", staff.Designation ?? "Staff Member");
            cmdIns.Parameters.AddWithValue("@joining", staff.JoiningDate);
            cmdIns.Parameters.AddWithValue("@salary", staff.Salary > 0 ? staff.Salary : 20000m);
            cmdIns.Parameters.AddWithValue("@status", staff.Status ?? "Active");
            await cmdIns.ExecuteNonQueryAsync();

            long newId = cmdIns.LastInsertedId;
            staff.Id = (int)newId;

            string namePart = staff.FullName.Trim().Split(' ')[0].ToUpperInvariant();
            namePart = new string(namePart.Where(char.IsLetter).ToArray());
            if (string.IsNullOrEmpty(namePart)) namePart = "STAFF";

            string empId = $"{namePart}-{newId}-{staff.JoiningDate:MMyyyy}";
            staff.EmployeeId = empId;

            const string sqlUpd = "UPDATE staff_members SET employee_id=@emp WHERE id=@id";
            await using var cmdUpd = new MySqlCommand(sqlUpd, conn, trans);
            cmdUpd.Parameters.AddWithValue("@emp", empId);
            cmdUpd.Parameters.AddWithValue("@id", newId);
            await cmdUpd.ExecuteNonQueryAsync();

            string defaultPasswordHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("staff123")));
            const string sqlUser = "INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'Staff') ON DUPLICATE KEY UPDATE username=username";
            await using var cmdUser = new MySqlCommand(sqlUser, conn, trans);
            cmdUser.Parameters.AddWithValue("@u", empId);
            cmdUser.Parameters.AddWithValue("@p", defaultPasswordHash);
            await cmdUser.ExecuteNonQueryAsync();

            await trans.CommitAsync();
        }
        catch
        {
            await trans.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateStaffMemberAsync(StaffMember staff)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "UPDATE staff_members SET full_name=@name, phone=@phone, email=@email, department=@dept, designation=@desig, joining_date=@joining, salary=@salary, status=@status WHERE id=@id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", staff.FullName);
        cmd.Parameters.AddWithValue("@phone", staff.Phone ?? "");
        cmd.Parameters.AddWithValue("@email", staff.Email ?? "");
        cmd.Parameters.AddWithValue("@dept", staff.Department ?? "Administration");
        cmd.Parameters.AddWithValue("@desig", staff.Designation ?? "Staff Member");
        cmd.Parameters.AddWithValue("@joining", staff.JoiningDate);
        cmd.Parameters.AddWithValue("@salary", staff.Salary);
        cmd.Parameters.AddWithValue("@status", staff.Status ?? "Active");
        cmd.Parameters.AddWithValue("@id", staff.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteStaffMemberAsync(int id) => await ExecuteAsync("DELETE FROM staff_members WHERE id=@id", id);

    // ==========================================
    // MARK SHEET MANAGEMENT MODULE
    // ==========================================

    public async Task InitializeMarkSheetDatabaseAsync()
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        string ddl = @"
        CREATE TABLE IF NOT EXISTS academic_sessions (
            id INT AUTO_INCREMENT PRIMARY KEY,
            session_name VARCHAR(50) NOT NULL UNIQUE,
            start_date DATE NULL,
            end_date DATE NULL,
            is_current TINYINT(1) NOT NULL DEFAULT 0,
            is_active TINYINT(1) NOT NULL DEFAULT 1,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
        );

        CREATE TABLE IF NOT EXISTS examinations (
            id INT AUTO_INCREMENT PRIMARY KEY,
            academic_session VARCHAR(50) NOT NULL,
            name VARCHAR(100) NOT NULL,
            code VARCHAR(50) NOT NULL,
            exam_type VARCHAR(50) NOT NULL DEFAULT 'Term',
            display_order INT NOT NULL DEFAULT 0,
            start_date DATE NULL,
            end_date DATE NULL,
            is_active TINYINT(1) NOT NULL DEFAULT 1,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
            UNIQUE KEY uq_exam_session_code (academic_session, code)
        );

        CREATE TABLE IF NOT EXISTS subjects (
            id INT AUTO_INCREMENT PRIMARY KEY,
            name VARCHAR(100) NOT NULL UNIQUE,
            code VARCHAR(50) NOT NULL UNIQUE,
            description TEXT NULL,
            is_active TINYINT(1) NOT NULL DEFAULT 1,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
        );

        CREATE TABLE IF NOT EXISTS class_subjects (
            id INT AUTO_INCREMENT PRIMARY KEY,
            class_name VARCHAR(50) NOT NULL,
            subject_id INT NOT NULL,
            full_marks DECIMAL(5,2) NOT NULL DEFAULT 100.00,
            pass_marks DECIMAL(5,2) NOT NULL DEFAULT 33.00,
            is_compulsory TINYINT(1) NOT NULL DEFAULT 1,
            display_order INT NOT NULL DEFAULT 0,
            is_active TINYINT(1) NOT NULL DEFAULT 1,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
            UNIQUE KEY uq_class_subject (class_name, subject_id)
        );

        CREATE TABLE IF NOT EXISTS grade_scales (
            id INT AUTO_INCREMENT PRIMARY KEY,
            grade VARCHAR(10) NOT NULL UNIQUE,
            min_percentage DECIMAL(5,2) NOT NULL,
            max_percentage DECIMAL(5,2) NOT NULL,
            grade_point DECIMAL(4,2) NOT NULL DEFAULT 0.00,
            description VARCHAR(100) NULL,
            display_order INT NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS mark_sheets (
            id INT AUTO_INCREMENT PRIMARY KEY,
            student_id INT NOT NULL,
            academic_session VARCHAR(50) NOT NULL,
            examination_id INT NOT NULL,
            class_name VARCHAR(50) NOT NULL,
            section VARCHAR(10) NOT NULL,
            roll_number VARCHAR(50) NOT NULL,
            total_full_marks DECIMAL(7,2) NOT NULL DEFAULT 0.00,
            total_obtained_marks DECIMAL(7,2) NOT NULL DEFAULT 0.00,
            percentage DECIMAL(5,2) NOT NULL DEFAULT 0.00,
            grade VARCHAR(10) NOT NULL DEFAULT 'F',
            result_status VARCHAR(20) NOT NULL DEFAULT 'Passed',
            status VARCHAR(20) NOT NULL DEFAULT 'Draft',
            remarks VARCHAR(500) NULL,
            published_at DATETIME NULL,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
            UNIQUE KEY uq_student_session_exam (student_id, academic_session, examination_id),
            INDEX idx_ms_lookup (academic_session, examination_id, class_name, section)
        );

        CREATE TABLE IF NOT EXISTS mark_sheet_details (
            id INT AUTO_INCREMENT PRIMARY KEY,
            mark_sheet_id INT NOT NULL,
            subject_id INT NOT NULL,
            full_marks DECIMAL(5,2) NOT NULL DEFAULT 100.00,
            pass_marks DECIMAL(5,2) NOT NULL DEFAULT 33.00,
            obtained_marks DECIMAL(5,2) NOT NULL DEFAULT 0.00,
            grade VARCHAR(10) NOT NULL DEFAULT 'F',
            grade_point DECIMAL(4,2) NOT NULL DEFAULT 0.00,
            is_passed TINYINT(1) NOT NULL DEFAULT 1,
            remarks VARCHAR(255) NULL,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
            UNIQUE KEY uq_sheet_subject (mark_sheet_id, subject_id),
            INDEX idx_msd_sheet (mark_sheet_id)
        );";

        await using (var cmd = new MySqlCommand(ddl, conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        // Seed academic_sessions
        string seedSessions = @"
        INSERT IGNORE INTO academic_sessions (session_name, start_date, end_date, is_current, is_active) VALUES
        ('2026-27', '2026-04-01', '2027-03-31', 1, 1),
        ('2025-26', '2025-04-01', '2026-03-31', 0, 1),
        ('2024-25', '2024-04-01', '2025-03-31', 0, 1);";
        await using (var cmd = new MySqlCommand(seedSessions, conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        // Seed examinations
        string seedExams = @"
        INSERT IGNORE INTO examinations (academic_session, name, code, exam_type, display_order, is_active) VALUES
        ('2026-27', 'First Unit Test', 'UT1', 'Unit Test', 1, 1),
        ('2026-27', 'Half-Yearly Examination', 'HYE', 'Half-Yearly', 2, 1),
        ('2026-27', 'Second Unit Test', 'UT2', 'Unit Test', 3, 1),
        ('2026-27', 'Final Examination', 'FINAL', 'Annual', 4, 1),
        ('2025-26', 'First Unit Test', 'UT1', 'Unit Test', 1, 1),
        ('2025-26', 'Half-Yearly Examination', 'HYE', 'Half-Yearly', 2, 1),
        ('2025-26', 'Second Unit Test', 'UT2', 'Unit Test', 3, 1),
        ('2025-26', 'Final Examination', 'FINAL', 'Annual', 4, 1);";
        await using (var cmd = new MySqlCommand(seedExams, conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        // Seed subjects
        string seedSubjects = @"
        INSERT IGNORE INTO subjects (name, code, description, is_active) VALUES
        ('English', 'ENG', 'Language and Literature', 1),
        ('Mathematics', 'MATH', 'Mathematics and Geometry', 1),
        ('Science', 'SCI', 'General Science & Experiments', 1),
        ('Social Science', 'SST', 'History, Civics & Geography', 1),
        ('Hindi', 'HIN', 'Second Language', 1),
        ('Computer Science', 'CS', 'Information Technology & Computers', 1),
        ('General Knowledge', 'GK', 'General Awareness & Aptitude', 1);";
        await using (var cmd = new MySqlCommand(seedSubjects, conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        // Seed class_subjects for Class 1 through Class 12
        var subIds = new List<int>();
        await using (var cmdSub = new MySqlCommand("SELECT id FROM subjects WHERE is_active=1 ORDER BY id", conn))
        await using (var rdr = await cmdSub.ExecuteReaderAsync())
        {
            while (await rdr.ReadAsync())
            {
                subIds.Add(rdr.GetInt32(0));
            }
        }

        if (subIds.Count > 0)
        {
            for (int c = 1; c <= 12; c++)
            {
                string cName = $"Class {c}";
                int order = 1;
                foreach (var sId in subIds)
                {
                    string insertClassSub = @"
                    INSERT IGNORE INTO class_subjects (class_name, subject_id, full_marks, pass_marks, is_compulsory, display_order, is_active)
                    VALUES (@c, @s, 100.00, 33.00, 1, @o, 1);";
                    await using var cmdCS = new MySqlCommand(insertClassSub, conn);
                    cmdCS.Parameters.AddWithValue("@c", cName);
                    cmdCS.Parameters.AddWithValue("@s", sId);
                    cmdCS.Parameters.AddWithValue("@o", order++);
                    await cmdCS.ExecuteNonQueryAsync();
                }
            }
        }

        // Seed grade_scales
        string seedGradeScales = @"
        INSERT IGNORE INTO grade_scales (grade, min_percentage, max_percentage, grade_point, description, display_order) VALUES
        ('A+', 90.00, 100.00, 10.00, 'Outstanding', 1),
        ('A',  80.00, 89.99,  9.00,  'Excellent',   2),
        ('B+', 70.00, 79.99,  8.00,  'Very Good',   3),
        ('B',  60.00, 69.99,  7.00,  'Good',        4),
        ('C+', 50.00, 59.99,  6.00,  'Above Average', 5),
        ('C',  40.00, 49.99,  5.00,  'Average',     6),
        ('D',  33.00, 39.99,  4.00,  'Pass',        7),
        ('F',  0.00,  32.99,  0.00,  'Fail',        8);";
        await using (var cmd = new MySqlCommand(seedGradeScales, conn))
        {
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public async Task<List<AcademicSessionItem>> GetAcademicSessionsAsync()
    {
        var list = new List<AcademicSessionItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT id, session_name, start_date, end_date, is_current, is_active FROM academic_sessions WHERE is_active=1 ORDER BY is_current DESC, session_name DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new AcademicSessionItem
            {
                Id = rdr.GetInt32(0),
                SessionName = rdr.GetString(1),
                StartDate = rdr.IsDBNull(2) ? null : rdr.GetDateTime(2),
                EndDate = rdr.IsDBNull(3) ? null : rdr.GetDateTime(3),
                IsCurrent = rdr.GetBoolean(4),
                IsActive = rdr.GetBoolean(5)
            });
        }
        return list;
    }

    public async Task<List<ExaminationItem>> GetExaminationsAsync(string? session = null)
    {
        var list = new List<ExaminationItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        string sql = "SELECT id, academic_session, name, code, exam_type, display_order, start_date, end_date, is_active FROM examinations WHERE is_active=1";
        if (!string.IsNullOrWhiteSpace(session))
        {
            sql += " AND academic_session=@s";
        }
        sql += " ORDER BY academic_session DESC, display_order ASC, name ASC";

        await using var cmd = new MySqlCommand(sql, conn);
        if (!string.IsNullOrWhiteSpace(session))
        {
            cmd.Parameters.AddWithValue("@s", session);
        }
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new ExaminationItem
            {
                Id = rdr.GetInt32(0),
                AcademicSession = rdr.GetString(1),
                Name = rdr.GetString(2),
                Code = rdr.GetString(3),
                ExamType = rdr.GetString(4),
                DisplayOrder = rdr.GetInt32(5),
                StartDate = rdr.IsDBNull(6) ? null : rdr.GetDateTime(6),
                EndDate = rdr.IsDBNull(7) ? null : rdr.GetDateTime(7),
                IsActive = rdr.GetBoolean(8)
            });
        }
        return list;
    }

    public async Task<List<SubjectItem>> GetSubjectsAsync()
    {
        var list = new List<SubjectItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT id, name, code, description, is_active FROM subjects WHERE is_active=1 ORDER BY name ASC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new SubjectItem
            {
                Id = rdr.GetInt32(0),
                Name = rdr.GetString(1),
                Code = rdr.GetString(2),
                Description = rdr.IsDBNull(3) ? null : rdr.GetString(3),
                IsActive = rdr.GetBoolean(4)
            });
        }
        return list;
    }

    public async Task<List<ClassSubjectItem>> GetClassSubjectsAsync(string className)
    {
        var list = new List<ClassSubjectItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = @"
            SELECT cs.id, cs.class_name, cs.subject_id, s.name, s.code, cs.full_marks, cs.pass_marks, cs.is_compulsory, cs.display_order, cs.is_active
            FROM class_subjects cs
            JOIN subjects s ON cs.subject_id = s.id
            WHERE cs.class_name = @c AND cs.is_active = 1 AND s.is_active = 1
            ORDER BY cs.display_order ASC, s.name ASC";
        await using (var cmd = new MySqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("@c", className);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                list.Add(new ClassSubjectItem
                {
                    Id = rdr.GetInt32(0),
                    ClassName = rdr.GetString(1),
                    SubjectId = rdr.GetInt32(2),
                    SubjectName = rdr.GetString(3),
                    SubjectCode = rdr.GetString(4),
                    FullMarks = rdr.GetDecimal(5),
                    PassMarks = rdr.GetDecimal(6),
                    IsCompulsory = rdr.GetBoolean(7),
                    DisplayOrder = rdr.GetInt32(8),
                    IsActive = rdr.GetBoolean(9)
                });
            }
        }

        if (list.Count == 0)
        {
            var subjects = await GetSubjectsAsync();
            int ord = 1;
            foreach (var sub in subjects)
            {
                const string insSql = @"
                    INSERT INTO class_subjects (class_name, subject_id, full_marks, pass_marks, is_compulsory, display_order, is_active)
                    VALUES (@c, @s, 100.00, 33.00, 1, @o, 1)
                    ON DUPLICATE KEY UPDATE is_active=1;";
                await using var insCmd = new MySqlCommand(insSql, conn);
                insCmd.Parameters.AddWithValue("@c", className);
                insCmd.Parameters.AddWithValue("@s", sub.Id);
                insCmd.Parameters.AddWithValue("@o", ord);
                await insCmd.ExecuteNonQueryAsync();

                list.Add(new ClassSubjectItem
                {
                    ClassName = className,
                    SubjectId = sub.Id,
                    SubjectName = sub.Name,
                    SubjectCode = sub.Code,
                    FullMarks = 100m,
                    PassMarks = 33m,
                    IsCompulsory = true,
                    DisplayOrder = ord++,
                    IsActive = true
                });
            }
        }

        return list;
    }

    public async Task<List<GradeScaleItem>> GetGradeScalesAsync()
    {
        var list = new List<GradeScaleItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        const string sql = "SELECT id, grade, min_percentage, max_percentage, grade_point, description, display_order FROM grade_scales ORDER BY display_order ASC, min_percentage DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new GradeScaleItem
            {
                Id = rdr.GetInt32(0),
                Grade = rdr.GetString(1),
                MinPercentage = rdr.GetDecimal(2),
                MaxPercentage = rdr.GetDecimal(3),
                GradePoint = rdr.GetDecimal(4),
                Description = rdr.IsDBNull(5) ? null : rdr.GetString(5),
                DisplayOrder = rdr.GetInt32(6)
            });
        }
        return list;
    }

    private static (string Grade, decimal GradePoint) EvaluateGradeFromScales(decimal percentage, List<GradeScaleItem> scales)
    {
        foreach (var s in scales.OrderByDescending(x => x.MinPercentage))
        {
            if (percentage >= s.MinPercentage && percentage <= (s.MaxPercentage + 0.05m))
            {
                return (s.Grade, s.GradePoint);
            }
        }
        return ("F", 0m);
    }

    public async Task<List<MarkSheetListItem>> GetMarkSheetsAsync(string? session, int? examId, string? className, string? section, string? status, string? search)
    {
        var list = new List<MarkSheetListItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        var sb = new StringBuilder(@"
            SELECT ms.id, ms.student_id, s.admission_number, s.roll_number, s.full_name,
                   ms.academic_session, ms.examination_id, e.name AS exam_name, e.code AS exam_code,
                   ms.class_name, ms.section, ms.total_full_marks, ms.total_obtained_marks,
                   ms.percentage, ms.grade, ms.result_status, ms.status, ms.remarks,
                   ms.published_at, ms.created_at, ms.updated_at
            FROM mark_sheets ms
            JOIN students s ON ms.student_id = s.id
            JOIN examinations e ON ms.examination_id = e.id
            WHERE 1=1 ");

        using var cmd = new MySqlCommand();
        cmd.Connection = conn;

        if (!string.IsNullOrWhiteSpace(session))
        {
            sb.Append(" AND ms.academic_session = @session");
            cmd.Parameters.AddWithValue("@session", session);
        }
        if (examId.HasValue && examId.Value > 0)
        {
            sb.Append(" AND ms.examination_id = @examId");
            cmd.Parameters.AddWithValue("@examId", examId.Value);
        }
        if (!string.IsNullOrWhiteSpace(className))
        {
            sb.Append(" AND ms.class_name = @className");
            cmd.Parameters.AddWithValue("@className", className);
        }
        if (!string.IsNullOrWhiteSpace(section))
        {
            sb.Append(" AND ms.section = @section");
            cmd.Parameters.AddWithValue("@section", section);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            sb.Append(" AND ms.status = @status");
            cmd.Parameters.AddWithValue("@status", status);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            sb.Append(" AND (s.full_name LIKE @search OR s.admission_number LIKE @search OR s.roll_number LIKE @search)");
            cmd.Parameters.AddWithValue("@search", $"%{search}%");
        }

        sb.Append(" ORDER BY ms.class_name ASC, ms.section ASC, s.roll_number ASC, s.full_name ASC");
        cmd.CommandText = sb.ToString();

        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new MarkSheetListItem
            {
                Id = rdr.GetInt32(0),
                StudentId = rdr.GetInt32(1),
                AdmissionNumber = rdr.GetString(2),
                RollNumber = rdr.GetString(3),
                StudentName = rdr.GetString(4),
                AcademicSession = rdr.GetString(5),
                ExaminationId = rdr.GetInt32(6),
                ExamName = rdr.GetString(7),
                ExamCode = rdr.GetString(8),
                ClassName = rdr.GetString(9),
                Section = rdr.GetString(10),
                TotalFullMarks = rdr.GetDecimal(11),
                TotalObtainedMarks = rdr.GetDecimal(12),
                Percentage = rdr.GetDecimal(13),
                Grade = rdr.GetString(14),
                ResultStatus = rdr.GetString(15),
                Status = rdr.GetString(16),
                Remarks = rdr.IsDBNull(17) ? null : rdr.GetString(17),
                PublishedAt = rdr.IsDBNull(18) ? null : rdr.GetDateTime(18),
                CreatedAt = rdr.GetDateTime(19),
                UpdatedAt = rdr.GetDateTime(20)
            });
        }
        return list;
    }

    public async Task<MarkSheetFullViewModel?> GetMarkSheetByIdAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string headerSql = @"
            SELECT ms.id, ms.student_id, s.admission_number, s.roll_number, s.full_name,
                   ms.academic_session, ms.examination_id, e.name AS exam_name, e.code AS exam_code,
                   ms.class_name, ms.section, ms.total_full_marks, ms.total_obtained_marks,
                   ms.percentage, ms.grade, ms.result_status, ms.status, ms.remarks,
                   ms.published_at, ms.created_at, ms.updated_at
            FROM mark_sheets ms
            JOIN students s ON ms.student_id = s.id
            JOIN examinations e ON ms.examination_id = e.id
            WHERE ms.id = @id LIMIT 1";

        MarkSheetListItem? header = null;
        await using (var cmd = new MySqlCommand(headerSql, conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            await using var rdr = await cmd.ExecuteReaderAsync();
            if (await rdr.ReadAsync())
            {
                header = new MarkSheetListItem
                {
                    Id = rdr.GetInt32(0),
                    StudentId = rdr.GetInt32(1),
                    AdmissionNumber = rdr.GetString(2),
                    RollNumber = rdr.GetString(3),
                    StudentName = rdr.GetString(4),
                    AcademicSession = rdr.GetString(5),
                    ExaminationId = rdr.GetInt32(6),
                    ExamName = rdr.GetString(7),
                    ExamCode = rdr.GetString(8),
                    ClassName = rdr.GetString(9),
                    Section = rdr.GetString(10),
                    TotalFullMarks = rdr.GetDecimal(11),
                    TotalObtainedMarks = rdr.GetDecimal(12),
                    Percentage = rdr.GetDecimal(13),
                    Grade = rdr.GetString(14),
                    ResultStatus = rdr.GetString(15),
                    Status = rdr.GetString(16),
                    Remarks = rdr.IsDBNull(17) ? null : rdr.GetString(17),
                    PublishedAt = rdr.IsDBNull(18) ? null : rdr.GetDateTime(18),
                    CreatedAt = rdr.GetDateTime(19),
                    UpdatedAt = rdr.GetDateTime(20)
                };
            }
        }

        if (header == null) return null;

        var details = new List<MarkSheetDetailItem>();
        const string detailSql = @"
            SELECT msd.id, msd.mark_sheet_id, msd.subject_id, s.name, s.code,
                   msd.full_marks, msd.pass_marks, msd.obtained_marks, msd.grade,
                   msd.grade_point, msd.is_passed, msd.remarks
            FROM mark_sheet_details msd
            JOIN subjects s ON msd.subject_id = s.id
            WHERE msd.mark_sheet_id = @id
            ORDER BY s.name ASC";

        await using (var cmd = new MySqlCommand(detailSql, conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                details.Add(new MarkSheetDetailItem
                {
                    Id = rdr.GetInt32(0),
                    MarkSheetId = rdr.GetInt32(1),
                    SubjectId = rdr.GetInt32(2),
                    SubjectName = rdr.GetString(3),
                    SubjectCode = rdr.GetString(4),
                    FullMarks = rdr.GetDecimal(5),
                    PassMarks = rdr.GetDecimal(6),
                    ObtainedMarks = rdr.GetDecimal(7),
                    Grade = rdr.GetString(8),
                    GradePoint = rdr.GetDecimal(9),
                    IsPassed = rdr.GetBoolean(10),
                    Remarks = rdr.IsDBNull(11) ? null : rdr.GetString(11)
                });
            }
        }

        var student = await GetStudentAsync(header.StudentId);
        var gradeScales = await GetGradeScalesAsync();

        return new MarkSheetFullViewModel
        {
            Header = header,
            Details = details,
            Student = student,
            GradeScales = gradeScales
        };
    }

    public async Task<List<MarkSheetListItem>> GetMarkSheetsByStudentIdAsync(int studentId, bool publishedOnly = false)
    {
        var list = new List<MarkSheetListItem>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        string sql = @"
            SELECT ms.id, ms.student_id, s.admission_number, s.roll_number, s.full_name,
                   ms.academic_session, ms.examination_id, e.name AS exam_name, e.code AS exam_code,
                   ms.class_name, ms.section, ms.total_full_marks, ms.total_obtained_marks,
                   ms.percentage, ms.grade, ms.result_status, ms.status, ms.remarks,
                   ms.published_at, ms.created_at, ms.updated_at
            FROM mark_sheets ms
            JOIN students s ON ms.student_id = s.id
            JOIN examinations e ON ms.examination_id = e.id
            WHERE ms.student_id = @sid ";

        if (publishedOnly)
        {
            sql += " AND ms.status = 'Published' ";
        }
        sql += " ORDER BY ms.academic_session DESC, e.display_order DESC, ms.id DESC";

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@sid", studentId);
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            list.Add(new MarkSheetListItem
            {
                Id = rdr.GetInt32(0),
                StudentId = rdr.GetInt32(1),
                AdmissionNumber = rdr.GetString(2),
                RollNumber = rdr.GetString(3),
                StudentName = rdr.GetString(4),
                AcademicSession = rdr.GetString(5),
                ExaminationId = rdr.GetInt32(6),
                ExamName = rdr.GetString(7),
                ExamCode = rdr.GetString(8),
                ClassName = rdr.GetString(9),
                Section = rdr.GetString(10),
                TotalFullMarks = rdr.GetDecimal(11),
                TotalObtainedMarks = rdr.GetDecimal(12),
                Percentage = rdr.GetDecimal(13),
                Grade = rdr.GetString(14),
                ResultStatus = rdr.GetString(15),
                Status = rdr.GetString(16),
                Remarks = rdr.IsDBNull(17) ? null : rdr.GetString(17),
                PublishedAt = rdr.IsDBNull(18) ? null : rdr.GetDateTime(18),
                CreatedAt = rdr.GetDateTime(19),
                UpdatedAt = rdr.GetDateTime(20)
            });
        }
        return list;
    }

    public async Task<List<MarkEntryRosterStudent>> GetMarkEntryRosterAsync(string session, int examId, string className, string section)
    {
        var roster = new List<MarkEntryRosterStudent>();
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        // 1. Get all students in class and section
        const string studentSql = @"
            SELECT id, admission_number, roll_number, full_name
            FROM students
            WHERE class_name = @c AND section = @s AND status = 'Active'
            ORDER BY CAST(roll_number AS UNSIGNED) ASC, roll_number ASC, full_name ASC";

        await using (var cmd = new MySqlCommand(studentSql, conn))
        {
            cmd.Parameters.AddWithValue("@c", className);
            cmd.Parameters.AddWithValue("@s", section);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                roster.Add(new MarkEntryRosterStudent
                {
                    StudentId = rdr.GetInt32(0),
                    AdmissionNumber = rdr.GetString(1),
                    RollNumber = rdr.GetString(2),
                    FullName = rdr.GetString(3)
                });
            }
        }

        if (roster.Count == 0) return roster;

        // 2. Fetch existing mark_sheets for this session, exam, class, section
        var studentIds = roster.Select(r => r.StudentId).ToList();
        var msDict = new Dictionary<int, (int MsId, string Status, string? Remarks, decimal TotalObtained, decimal Percentage, string Grade, string ResultStatus)>();

        const string msSql = @"
            SELECT id, student_id, status, remarks, total_obtained_marks, percentage, grade, result_status
            FROM mark_sheets
            WHERE academic_session = @sess AND examination_id = @eid AND class_name = @c AND section = @s";

        await using (var cmd = new MySqlCommand(msSql, conn))
        {
            cmd.Parameters.AddWithValue("@sess", session);
            cmd.Parameters.AddWithValue("@eid", examId);
            cmd.Parameters.AddWithValue("@c", className);
            cmd.Parameters.AddWithValue("@s", section);
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                int msId = rdr.GetInt32(0);
                int sId = rdr.GetInt32(1);
                string st = rdr.GetString(2);
                string? rem = rdr.IsDBNull(3) ? null : rdr.GetString(3);
                decimal tot = rdr.GetDecimal(4);
                decimal pct = rdr.GetDecimal(5);
                string grd = rdr.GetString(6);
                string resSt = rdr.GetString(7);
                msDict[sId] = (msId, st, rem, tot, pct, grd, resSt);
            }
        }

        // 3. For each mark sheet, fetch detail marks
        var detailsDict = new Dictionary<int, Dictionary<int, decimal?>>(); // msId -> (subjectId -> obtainedMarks)
        if (msDict.Count > 0)
        {
            var msIds = msDict.Values.Select(v => v.MsId).ToList();
            string idsStr = string.Join(",", msIds);
            string detSql = $"SELECT mark_sheet_id, subject_id, obtained_marks FROM mark_sheet_details WHERE mark_sheet_id IN ({idsStr})";
            await using var cmdDet = new MySqlCommand(detSql, conn);
            await using var rdrDet = await cmdDet.ExecuteReaderAsync();
            while (await rdrDet.ReadAsync())
            {
                int msId = rdrDet.GetInt32(0);
                int subId = rdrDet.GetInt32(1);
                decimal obt = rdrDet.GetDecimal(2);
                if (!detailsDict.ContainsKey(msId))
                {
                    detailsDict[msId] = new Dictionary<int, decimal?>();
                }
                detailsDict[msId][subId] = obt;
            }
        }

        // 4. Merge into roster
        foreach (var r in roster)
        {
            if (msDict.TryGetValue(r.StudentId, out var msInfo))
            {
                r.ExistingMarkSheetId = msInfo.MsId;
                r.ExistingStatus = msInfo.Status;
                r.ExistingRemarks = msInfo.Remarks;
                r.TotalObtained = msInfo.TotalObtained;
                r.Percentage = msInfo.Percentage;
                r.Grade = msInfo.Grade;
                r.ResultStatus = msInfo.ResultStatus;

                if (detailsDict.TryGetValue(msInfo.MsId, out var marksMap))
                {
                    r.SubjectMarks = marksMap;
                }
            }
        }

        return roster;
    }

    public async Task SaveMarkSheetsBatchAsync(SaveMarksSubmissionModel submission, string recordedBy)
    {
        if (submission == null || submission.Students.Count == 0) return;

        var gradeScales = await GetGradeScalesAsync();
        var classSubjects = await GetClassSubjectsAsync(submission.ClassName);
        var subMap = classSubjects.ToDictionary(cs => cs.SubjectId, cs => cs);

        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var trans = await conn.BeginTransactionAsync();

        try
        {
            foreach (var studentRow in submission.Students)
            {
                // Only process if at least one subject mark is provided or has marks
                if (studentRow.Marks == null || studentRow.Marks.Count == 0) continue;

                // Load student details for roll number
                string getStudentRollSql = "SELECT roll_number FROM students WHERE id=@sid LIMIT 1";
                string rollNumber = "";
                await using (var cmdRoll = new MySqlCommand(getStudentRollSql, conn, trans))
                {
                    cmdRoll.Parameters.AddWithValue("@sid", studentRow.StudentId);
                    var obj = await cmdRoll.ExecuteScalarAsync();
                    rollNumber = obj?.ToString() ?? "";
                }

                decimal totalFullMarks = 0m;
                decimal totalObtainedMarks = 0m;
                bool anyFailed = false;

                foreach (var m in studentRow.Marks)
                {
                    decimal fm = m.FullMarks > 0 ? m.FullMarks : 100m;
                    decimal pm = m.PassMarks > 0 ? m.PassMarks : 33m;
                    decimal obt = m.ObtainedMarks.GetValueOrDefault(0m);

                    if (obt > fm) obt = fm;
                    if (obt < 0m) obt = 0m;

                    totalFullMarks += fm;
                    totalObtainedMarks += obt;

                    if (obt < pm)
                    {
                        anyFailed = true;
                    }
                }

                decimal percentage = totalFullMarks > 0 ? Math.Round((totalObtainedMarks / totalFullMarks) * 100m, 2) : 0m;
                var (overallGrade, _) = EvaluateGradeFromScales(percentage, gradeScales);
                string resultStatus = anyFailed || percentage < 33m ? "Failed" : "Passed";
                string status = submission.PublishAll ? "Published" : (studentRow.Status ?? "Draft");
                DateTime? publishedAt = status == "Published" ? DateTime.UtcNow : null;

                // Upsert mark_sheets header
                const string upsertHeaderSql = @"
                    INSERT INTO mark_sheets (
                        student_id, academic_session, examination_id, class_name, section, roll_number,
                        total_full_marks, total_obtained_marks, percentage, grade, result_status, status, remarks, published_at, updated_at
                    ) VALUES (
                        @sid, @sess, @eid, @c, @s, @roll,
                        @tfm, @tom, @pct, @grd, @res, @st, @rem, @pub, CURRENT_TIMESTAMP
                    )
                    ON DUPLICATE KEY UPDATE
                        roll_number = VALUES(roll_number),
                        total_full_marks = VALUES(total_full_marks),
                        total_obtained_marks = VALUES(total_obtained_marks),
                        percentage = VALUES(percentage),
                        grade = VALUES(grade),
                        result_status = VALUES(result_status),
                        status = VALUES(status),
                        remarks = VALUES(remarks),
                        published_at = IF(VALUES(status)='Published' AND published_at IS NULL, CURRENT_TIMESTAMP, published_at),
                        updated_at = CURRENT_TIMESTAMP;";

                await using (var cmdHeader = new MySqlCommand(upsertHeaderSql, conn, trans))
                {
                    cmdHeader.Parameters.AddWithValue("@sid", studentRow.StudentId);
                    cmdHeader.Parameters.AddWithValue("@sess", submission.AcademicSession);
                    cmdHeader.Parameters.AddWithValue("@eid", submission.ExaminationId);
                    cmdHeader.Parameters.AddWithValue("@c", submission.ClassName);
                    cmdHeader.Parameters.AddWithValue("@s", submission.Section);
                    cmdHeader.Parameters.AddWithValue("@roll", rollNumber);
                    cmdHeader.Parameters.AddWithValue("@tfm", totalFullMarks);
                    cmdHeader.Parameters.AddWithValue("@tom", totalObtainedMarks);
                    cmdHeader.Parameters.AddWithValue("@pct", percentage);
                    cmdHeader.Parameters.AddWithValue("@grd", overallGrade);
                    cmdHeader.Parameters.AddWithValue("@res", resultStatus);
                    cmdHeader.Parameters.AddWithValue("@st", status);
                    cmdHeader.Parameters.AddWithValue("@rem", studentRow.Remarks ?? (object)DBNull.Value);
                    cmdHeader.Parameters.AddWithValue("@pub", publishedAt.HasValue ? (object)publishedAt.Value : DBNull.Value);
                    await cmdHeader.ExecuteNonQueryAsync();
                }

                // Get mark_sheet id
                int markSheetId = 0;
                const string getIdSql = "SELECT id FROM mark_sheets WHERE student_id=@sid AND academic_session=@sess AND examination_id=@eid LIMIT 1";
                await using (var cmdId = new MySqlCommand(getIdSql, conn, trans))
                {
                    cmdId.Parameters.AddWithValue("@sid", studentRow.StudentId);
                    cmdId.Parameters.AddWithValue("@sess", submission.AcademicSession);
                    cmdId.Parameters.AddWithValue("@eid", submission.ExaminationId);
                    var obj = await cmdId.ExecuteScalarAsync();
                    if (obj != null)
                    {
                        markSheetId = Convert.ToInt32(obj);
                    }
                }

                if (markSheetId <= 0) continue;

                // Upsert mark_sheet_details
                foreach (var m in studentRow.Marks)
                {
                    decimal fm = m.FullMarks > 0 ? m.FullMarks : 100m;
                    decimal pm = m.PassMarks > 0 ? m.PassMarks : 33m;
                    decimal obt = m.ObtainedMarks.GetValueOrDefault(0m);
                    if (obt > fm) obt = fm;
                    if (obt < 0m) obt = 0m;

                    decimal subPct = fm > 0 ? (obt / fm) * 100m : 0m;
                    var (subGrade, subGp) = EvaluateGradeFromScales(subPct, gradeScales);
                    bool isPassed = obt >= pm;

                    const string upsertDetailSql = @"
                        INSERT INTO mark_sheet_details (
                            mark_sheet_id, subject_id, full_marks, pass_marks, obtained_marks, grade, grade_point, is_passed, remarks, updated_at
                        ) VALUES (
                            @msid, @subid, @fm, @pm, @obt, @grd, @gp, @pass, @rem, CURRENT_TIMESTAMP
                        )
                        ON DUPLICATE KEY UPDATE
                            full_marks = VALUES(full_marks),
                            pass_marks = VALUES(pass_marks),
                            obtained_marks = VALUES(obtained_marks),
                            grade = VALUES(grade),
                            grade_point = VALUES(grade_point),
                            is_passed = VALUES(is_passed),
                            remarks = VALUES(remarks),
                            updated_at = CURRENT_TIMESTAMP;";

                    await using var cmdDet = new MySqlCommand(upsertDetailSql, conn, trans);
                    cmdDet.Parameters.AddWithValue("@msid", markSheetId);
                    cmdDet.Parameters.AddWithValue("@subid", m.SubjectId);
                    cmdDet.Parameters.AddWithValue("@fm", fm);
                    cmdDet.Parameters.AddWithValue("@pm", pm);
                    cmdDet.Parameters.AddWithValue("@obt", obt);
                    cmdDet.Parameters.AddWithValue("@grd", subGrade);
                    cmdDet.Parameters.AddWithValue("@gp", subGp);
                    cmdDet.Parameters.AddWithValue("@pass", isPassed ? 1 : 0);
                    cmdDet.Parameters.AddWithValue("@rem", m.Remarks ?? (object)DBNull.Value);
                    await cmdDet.ExecuteNonQueryAsync();
                }
            }

            await trans.CommitAsync();
        }
        catch
        {
            await trans.RollbackAsync();
            throw;
        }
    }

    public async Task ToggleMarkSheetPublishStatusAsync(int id, string updatedBy)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();

        const string sql = @"
            UPDATE mark_sheets 
            SET status = IF(status='Published', 'Draft', 'Published'),
                published_at = IF(status='Published', NULL, CURRENT_TIMESTAMP),
                updated_at = CURRENT_TIMESTAMP
            WHERE id = @id";

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteMarkSheetAsync(int id)
    {
        await using var conn = connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var trans = await conn.BeginTransactionAsync();

        try
        {
            await using (var cmdDet = new MySqlCommand("DELETE FROM mark_sheet_details WHERE mark_sheet_id=@id", conn, trans))
            {
                cmdDet.Parameters.AddWithValue("@id", id);
                await cmdDet.ExecuteNonQueryAsync();
            }

            await using (var cmdH = new MySqlCommand("DELETE FROM mark_sheets WHERE id=@id", conn, trans))
            {
                cmdH.Parameters.AddWithValue("@id", id);
                await cmdH.ExecuteNonQueryAsync();
            }

            await trans.CommitAsync();
        }
        catch
        {
            await trans.RollbackAsync();
            throw;
        }
    }
}