var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<SchoolManagement.Data.MySqlConnectionFactory>();
builder.Services.AddScoped<SchoolManagement.Data.SchoolRepository>();

builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Student/Login";
        options.LogoutPath = "/Student/Logout";
        options.AccessDeniedPath = "/Auth/AccessDenied";
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var repo = scope.ServiceProvider.GetRequiredService<SchoolManagement.Data.SchoolRepository>();
    var connFactory = scope.ServiceProvider.GetRequiredService<SchoolManagement.Data.MySqlConnectionFactory>();
    await repo.InitializeMarkSheetDatabaseAsync();
    await using var conn = connFactory.CreateConnection();
    await conn.OpenAsync();

    var createBankTable = new MySqlConnector.MySqlCommand(@"
        CREATE TABLE IF NOT EXISTS employee_bank_accounts (
            id INT AUTO_INCREMENT PRIMARY KEY,
            employee_type VARCHAR(20) NOT NULL,
            employee_id INT NOT NULL,
            account_holder_name VARCHAR(150) NOT NULL,
            account_number VARCHAR(50) NOT NULL,
            ifsc_code VARCHAR(20) NOT NULL,
            bank_name VARCHAR(150) NOT NULL,
            account_type VARCHAR(50) NOT NULL DEFAULT 'Savings',
            is_verified TINYINT(1) NOT NULL DEFAULT 1,
            is_active TINYINT(1) NOT NULL DEFAULT 1,
            created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
            UNIQUE KEY uq_emp_bank (employee_type, employee_id),
            INDEX idx_emp_bank_lookup (employee_type, employee_id)
        );", conn);
    await createBankTable.ExecuteNonQueryAsync();

    var hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("112233")));
    var checkCmd = new MySqlConnector.MySqlCommand("SELECT COUNT(*) FROM users WHERE username='admin'", conn);
    if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
    {
        var insertCmd = new MySqlConnector.MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES ('admin', @p, 'Admin')", conn);
        insertCmd.Parameters.AddWithValue("@p", hash);
        await insertCmd.ExecuteNonQueryAsync();
    }
    else
    {
        var updateCmd = new MySqlConnector.MySqlCommand("UPDATE users SET password_hash=@p, role='Admin' WHERE username='admin'", conn);
        updateCmd.Parameters.AddWithValue("@p", hash);
        await updateCmd.ExecuteNonQueryAsync();
    }
    // Seed default accounts for Student, Teacher and Staff if they don't exist
    var seeds = new[]
    {
        new { Username = "student", Password = "student123", Role = "Student" },
        new { Username = "teacher", Password = "teacher123", Role = "Teacher" },
        new { Username = "staff",   Password = "staff123",   Role = "Staff" }
    };

    foreach (var s in seeds)
    {
        var pwdHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(s.Password)));
        var chk = new MySqlConnector.MySqlCommand("SELECT COUNT(*) FROM users WHERE username=@u", conn);
        chk.Parameters.AddWithValue("@u", s.Username);
        if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
        {
            var ins = new MySqlConnector.MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES (@u, @p, @r)", conn);
            ins.Parameters.AddWithValue("@u", s.Username);
            ins.Parameters.AddWithValue("@p", pwdHash);
            ins.Parameters.AddWithValue("@r", s.Role);
            await ins.ExecuteNonQueryAsync();
        }
        else
        {
            var upd = new MySqlConnector.MySqlCommand("UPDATE users SET password_hash=@p, role=@r WHERE username=@u", conn);
            upd.Parameters.AddWithValue("@p", pwdHash);
            upd.Parameters.AddWithValue("@r", s.Role);
            upd.Parameters.AddWithValue("@u", s.Username);
            await upd.ExecuteNonQueryAsync();
        }
    }
}

app.Run();
