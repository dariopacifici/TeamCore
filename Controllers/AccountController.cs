using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamCore.Data;
using TeamCore.Models;
using TeamCore.Services;

namespace TeamCore.Controllers;

public class AccountController : Controller
{
    private readonly TeamCoreDbContext _db;
    private readonly IAuditService _audit;
    private readonly IWebHostEnvironment _env;

    public AccountController(TeamCoreDbContext db, IAuditService audit, IWebHostEnvironment env)
    {
        _db = db;
        _audit = audit;
        _env = env;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError("", "Inserisci email e password.");
            return View();
        }

        var normalizedEmail = email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Credenziali non valide.");
            return View();
        }

        if (!user.Active)
        {
            ModelState.AddModelError("", "Account disattivato. Contattare la segreteria.");
            return View();
        }

        await SignInUserAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("LOGIN", "User", user.Id.ToString(), "Accesso effettuato", user.Id, HttpContext.Connection.RemoteIpAddress?.ToString());

        var allowedPrefixes = new[] { "/Dashboard", "/Athletes", "/Teams", "/Calendar", "/Payments", "/Shop", "/Orders", "/Attendance", "/Posts", "/Settings", "/Users", "/Audit", "/Notifications" };
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && allowedPrefixes.Any(p => returnUrl.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickLogin(string email)
    {
        // Accesso senza password ai profili demo: solo in sviluppo, mai in produzione
        if (!_env.IsDevelopment()) return NotFound();
        var normalizedEmail = email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

        if (user == null)
        {
            TempData["ErrorMessage"] = "Profilo demo non trovato.";
            return RedirectToAction(nameof(Login));
        }

        await SignInUserAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("QUICK_LOGIN", "User", user.Id.ToString(), $"Accesso demo rapido come {user.Role}", user.Id, HttpContext.Connection.RemoteIpAddress?.ToString());

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string firstName, string lastName, string email, string password, MemberType memberType, DateTime? birthDate, string? fiscalCode, string? phone)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            ModelState.AddModelError("", "Compilare tutti i campi obbligatori.");
            return View("Login");
        }

        var normalizedEmail = email.Trim().ToLower();
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
        {
            ModelState.AddModelError("", "Email già registrata.");
            return View("Login");
        }

        var user = new User
        {
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = UserRole.Member,
            MemberType = memberType,
            Phone = phone,
            Active = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Se atleta maggiorenne crea automaticamente l'atleta associato IsSelf = true
        if (memberType == MemberType.AdultAthlete)
        {
            var athlete = new Athlete
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                BirthDate = birthDate ?? DateTime.Today.AddYears(-18),
                FiscalCode = fiscalCode,
                AccountId = user.Id,
                IsSelf = true
            };
            _db.Athletes.Add(athlete);
            await _db.SaveChangesAsync();
        }

        await SignInUserAsync(user);
        await _audit.LogAsync("REGISTER", "User", user.Id.ToString(), $"Nuova registrazione utente ({memberType})", user.Id, HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["SuccessMessage"] = "Registrazione completata con successo! Benvenuto in TeamCore.";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task SignInUserAsync(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("FullName", user.FullName),
            new Claim("MemberType", user.MemberType?.ToString() ?? "")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}

