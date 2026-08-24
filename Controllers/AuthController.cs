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

    [HttpGet("{expectedRole}/Login")]
    public IActionResult RoleLogin(string expectedRole, string? returnUrl)
    {
        ViewBag.ExpectedRole = expectedRole;
        ViewData["ReturnUrl"] = returnUrl;
        return View("RoleLogin");
    }

    [HttpPost("{expectedRole}/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RoleLogin(string expectedRole, string username, string password, string? returnUrl)
    {
        ViewBag.ExpectedRole = expectedRole;
        var hashed = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        var role = await repository.AuthenticateUserAsync(username, hashed);
        
        if (role == null || !role.Equals(expectedRole, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("", $"Invalid {expectedRole} credentials");
            return View("RoleLogin");
        }
        
        return await SignInAndRedirect(username, role, returnUrl);
    }

    [HttpGet("Student/Register")]
    public IActionResult StudentRegister()
    {
        // Redirecting to existing admission process which creates the student user account
        return RedirectToAction("Admissions", "Home");
    }

    private async Task<IActionResult> SignInAndRedirect(string username, string role, string? returnUrl)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        
        if (role == "Student") return RedirectToAction("Index", "StudentPortal");
        if (role == "Teacher") return RedirectToAction("Index", "Teacher");
        if (role == "Staff") return RedirectToAction("Index", "Admin"); // Defaulting staff to Admin panel if no dedicated Staff panel exists
        
        return RedirectToAction("Index", "Admin");
    }

    [HttpPost("Auth/Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("Auth/AccessDenied")]
    public IActionResult AccessDenied() => Content("Access Denied");
}
