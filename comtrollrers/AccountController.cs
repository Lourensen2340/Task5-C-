using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Task5.DTO;
using Task5.Servises;

namespace Task5.comtrollrers
{
    public sealed class AccountController(
        IAuthService authService,
        IPasswordResetService passwordResetService,
        IServiceScopeFactory scopeFactory,
        ILogger<AccountController> logger) : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Users");

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginUserDto(string.Empty, string.Empty, false));
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginUserDto dto,
            string? returnUrl = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Password))
            {
                ModelState.AddModelError(string.Empty, "Enter e-mail and password.");
                ViewData["ReturnUrl"] = returnUrl;
                return View(dto);
            }

            var result = await authService.AuthenticateAsync(dto, ct);
            if (!result.Success || result.User is null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Invalid e-mail or password.");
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

            TempData["Success"] = $"Welcome back, {result.User.Name}!";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Users");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Users");

            return View(new RegisterUserDto(string.Empty, string.Empty, string.Empty));
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUserDto dto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrEmpty(dto.Password))
            {
                ModelState.AddModelError(string.Empty, "Fill in name, e-mail and password.");
                return View(dto);
            }

            var result = await authService.RegisterAsync(dto, ct);
            if (!result.Success || result.User is null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not create the account.");
                return View(dto);
            }

            var confirmTemplate = $"{Request.Scheme}://{Request.Host}/Account/ConfirmEmail?userId={{userId}}&token={{token}}";
            var userId = result.User.Id;

            // important: registration finishes immediately; confirmation e-mail is sent asynchronously.
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var scopedAuth = scope.ServiceProvider.GetRequiredService<IAuthService>();
                    await scopedAuth.SendConfirmationEmailAsync(userId, confirmTemplate);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Не удалось отправить письмо подтверждения для пользователя {UserId}", userId);
                }
            });

            TempData["Success"] = "Account created. Check your e-mail to confirm the address. If SMTP is not configured, the link is written to the application log.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(long userId, string token, CancellationToken ct = default)
        {
            var result = await authService.ConfirmEmailAsync(userId, token, ct);
            ViewData["Success"] = result.Success;
            ViewData["Message"] = result.Message;
            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResendConfirmation() => View(new ResendConfirmationDto(string.Empty));

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(ResendConfirmationDto dto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                ModelState.AddModelError(string.Empty, "Enter e-mail.");
                return View(dto);
            }

            var confirmTemplate = $"{Request.Scheme}://{Request.Host}/Account/ConfirmEmail?userId={{userId}}&token={{token}}";

            await authService.ResendConfirmationAsync(dto.Email, confirmTemplate, ct);
            TempData["Info"] = "If the account exists and is still unverified, a new confirmation e-mail has been sent.";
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
            TempData["Info"] = "You have signed out.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Blocked() => View();

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword() => View(new ForgotPasswordDto(string.Empty));

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto model, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.AddModelError(string.Empty, "Enter e-mail.");
                return View(model);
            }

            var template = $"{Request.Scheme}://{Request.Host}/Account/ResetPassword?email={{email}}&token={{token}}";

            await passwordResetService.RequestPasswordResetAsync(model, template, ct);
            TempData["Info"] = "If that e-mail is registered, password reset instructions have been sent.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Warning"] = "Ссылка восстановления пароля неполная.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new ResetPasswordDto(email, token, string.Empty));
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordDto dto,
            string? confirmPassword,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Token))
            {
                ModelState.AddModelError(string.Empty, "Ссылка восстановления пароля недействительна.");
                return View(dto);
            }

            if (string.IsNullOrEmpty(dto.NewPassword))
            {
                ModelState.AddModelError(string.Empty, "Пароль не должен быть пустым.");
                return View(dto);
            }

            if (!string.Equals(dto.NewPassword, confirmPassword, StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "Пароли не совпадают.");
                return View(dto);
            }

            var success = await passwordResetService.ResetPasswordAsync(dto, ct);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Ссылка недействительна или устарела. Запросите восстановление ещё раз.");
                return View(dto);
            }

            TempData["Success"] = "Пароль обновлён. Войдите с новым паролем.";
            return RedirectToAction(nameof(Login));
        }

        private long? GetCurrentUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(raw, out var id) ? id : null;
        }
    }
}
