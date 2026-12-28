using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Task5.DTO;
using Task5.Servises;

namespace Task5.comtrollrers
{
    [AllowAnonymous]
    public sealed class AccountController(
        IAuthService authService,
        IPasswordResetService passwordResetService) : Controller
    {
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Users");

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginUserDto(string.Empty, string.Empty, false));
        }
    
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
        LoginUserDto dto,
        string? returnUrl = null,
        CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password))
            {
                ModelState.AddModelError(string.Empty, "Укажите e-mail и пароль.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(dto);
            }

            var result = await authService.AuthenticateAsync(dto, ct);
            if (!result.Success || result.User is null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Неверный e-mail или пароль.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(dto);
            }

            var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.User.Id.ToString()),
            new(ClaimTypes.Name, result.User.Name),
            new(ClaimTypes.Email, result.User.Email)
        };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = dto.RememberMe,
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authProperties);

            TempData["Success"] = $"С возвращением, {result.User.Name}!";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Users");
        }
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Users");

            return View(new RegisterUserDto(string.Empty, string.Empty, string.Empty));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUserDto dto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrEmpty(dto.Password))
            {
                ModelState.AddModelError(string.Empty, "Заполните имя, e-mail и пароль.");
                return View(dto);
            }

            var result = await authService.RegisterAsync(dto, ct);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Не удалось зарегистрировать аккаунт.");
                return View(dto);
            }

            TempData["Success"] = "Аккаунт создан (статус: unverified). Проверьте почту для подтверждения e-mail.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(CancellationToken ct = default)
        {
            var userId = GetCurrentUserId();
            if (userId.HasValue)
                await authService.RecordLogoutAsync(userId.Value, ct);

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Info"] = "Вы вышли из системы.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Blocked() => View();

        private long? GetCurrentUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(raw, out var id) ? id : null;
        }

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return View(model);

            var template = Url.Action(
                "ResetPassword",
                "Account",
                new { email = "{email}", token = "{token}" },
                Request.Scheme) ?? "/Account/ResetPassword";

            await passwordResetService.RequestPasswordResetAsync(model, template, ct);
            TempData["Info"] = "Если указанный e-mail зарегистрирован, мы отправили инструкцию по восстановлению пароля.";
            return RedirectToAction(nameof(Login));
        }
    }
}
