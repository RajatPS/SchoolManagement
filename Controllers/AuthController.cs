using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SchoolManagement.Controllers;

public class AuthController(SchoolRepository repository) : Controller
{
    [HttpGet("Auth/Selection")]
    public IActionResult Selection() => View();

    [HttpGet("Auth/Login")]
    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost("Auth/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl)
    {
        var hashed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        var role = await repository.AuthenticateUserAsync(username, hashed);

        if (role == null)
        {
            ModelState.AddModelError("", "Invalid username or password");
            return View();
        }
        return await SignInAndRedirect(username, role, returnUrl);
    }

    [HttpGet("Auth/RoleLogin")]
    [HttpGet("{expectedRole}/Login")]
    public IActionResult RoleLogin(string? expectedRole, [FromQuery] string? role, string? returnUrl)
    {
        string targetRole = expectedRole ?? role ?? "Staff";
        if (targetRole.Equals("Student", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("StudentLogin", "Auth", new { returnUrl });
        }

        ViewBag.ExpectedRole = targetRole;
        ViewData["ReturnUrl"] = returnUrl;
        return View("RoleLogin");
    }

    [HttpPost("Auth/RoleLogin")]
    [HttpPost("{expectedRole}/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoleLogin(string? expectedRole, [FromForm] string? role, string username, string password, string? returnUrl)
    {
        string targetRole = expectedRole ?? role ?? "Staff";
        if (targetRole.Equals("Student", StringComparison.OrdinalIgnoreCase))
        {
            return await StudentLogin(username, password, returnUrl);
        }

        ViewBag.ExpectedRole = targetRole;
        var hashed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        var user = await repository.AuthenticateUserFullAsync(username, hashed);

        if (user == null || !user.Value.Role.Equals(targetRole, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("", $"Invalid {targetRole} credentials");
            return View("RoleLogin");
        }

        return await SignInAndRedirect(user.Value.Username, user.Value.Role, returnUrl, user.Value.Email);
    }

    [HttpGet("Auth/StudentLogin")]
    [HttpGet("Student/Login")]
    public IActionResult StudentLogin(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost("Auth/StudentLogin")]
    [HttpPost("Student/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StudentLogin(string username, string password, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError("", "Please enter both Email/Admission Number and password.");
            return View();
        }

        var hashed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        var user = await repository.AuthenticateUserFullAsync(username, hashed);

        if (user == null || user.Value.Role != "Student")
        {
            ModelState.AddModelError("", "Invalid student credentials. Please check your Email/Admission Number and password.");
            return View();
        }

        return await SignInAndRedirect(user.Value.Username, user.Value.Role, returnUrl, user.Value.Email);
    }

    [HttpGet("Auth/StudentSignup")]
    [HttpGet("Student/Signup")]
    [HttpGet("Student/Register")]
    public IActionResult StudentSignup(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost("Auth/StudentSignup")]
    [HttpPost("Student/Signup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StudentSignup(string? fullName, string? email, string? password, string? confirmPassword, string? mode, string? rollNumber, string? className, string? phone, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;

        // Mode 1: Enrolled student portal activation via Roll/Class/Phone
        if (mode == "verify_enrollment")
        {
            ViewBag.RollNumber = rollNumber;
            ViewBag.ClassName = className;
            ViewBag.Phone = phone;

            var student = await repository.VerifyStudentForSignupAsync(rollNumber ?? "", className ?? "", phone ?? "");
            if (student == null)
            {
                ModelState.AddModelError("", "Student details could not be verified. Please check your Roll Number, Class and registered phone number.");
                return View();
            }

            var userExists = await repository.UserExistsAsync(student.AdmissionNumber);
            if (userExists)
            {
                ModelState.AddModelError("", "An account already exists for this student. Please log in.");
                return View();
            }

            if (string.IsNullOrEmpty(password) || password != confirmPassword || password.Length < 6)
            {
                ModelState.AddModelError("", "Passwords must match and be at least 6 characters long.");
                ViewBag.IsVerified = true;
                ViewBag.StudentName = student.FullName;
                return View();
            }

            var hashedPwd = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
            await repository.CreateUserAsync(student.AdmissionNumber, hashedPwd, "Student");

            return await SignInAndRedirect(student.AdmissionNumber, "Student", returnUrl, student.ParentEmail);
        }

        // Mode 2: Direct Student Self-Signup (Full Name, Email, Password)
        if (string.IsNullOrWhiteSpace(fullName))
        {
            ModelState.AddModelError("fullName", "Full Name is required.");
        }
        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
        {
            ModelState.AddModelError("email", "A valid Gmail/Email address is required.");
        }
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            ModelState.AddModelError("password", "Password must be at least 6 characters long.");
        }
        if (password != confirmPassword)
        {
            ModelState.AddModelError("confirmPassword", "Passwords do not match.");
        }

        if (!ModelState.IsValid)
        {
            return View();
        }

        // Check duplicate email / username
        if (await repository.EmailExistsAsync(email!))
        {
            ModelState.AddModelError("email", "An account with this email address already exists. Please log in instead.");
            return View();
        }

        var hashed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password!)));
        var admNumber = await repository.RegisterNewStudentAsync(fullName!, email!, hashed);

        return await SignInAndRedirect(admNumber, "Student", returnUrl, email);
    }

    private async Task<IActionResult> SignInAndRedirect(string username, string role, string? returnUrl, string? email = null)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        if (!string.IsNullOrEmpty(email))
        {
            claims.Add(new Claim(ClaimTypes.Email, email));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (role == "Student") return RedirectToAction("Index", "StudentPortal");
        if (role == "Teacher") return RedirectToAction("Index", "TeacherPortal");
        if (role == "Staff") return RedirectToAction("Index", "Admin");

        return RedirectToAction("Index", "Admin");
    }

    [HttpGet("Auth/Logout")]
    [HttpPost("Auth/Logout")]
    [HttpGet("Student/Logout")]
    [HttpPost("Student/Logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("Auth/AccessDenied")]
    public IActionResult AccessDenied(string? returnUrl)
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("StudentLogin", "Auth", new { returnUrl });
        }

        ViewBag.ReturnUrl = returnUrl;
        ViewBag.CurrentUsername = User.Identity?.Name;
        ViewBag.CurrentRole = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value ?? "User";
        return View();
    }
}

