var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<SchoolManagement.Data.MySqlConnectionFactory>();
builder.Services.AddScoped<SchoolManagement.Data.SchoolRepository>();

builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/Auth/AccessDenied";
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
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
    await using var conn = connFactory.CreateConnection();
    await conn.OpenAsync();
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
}

app.Run();
