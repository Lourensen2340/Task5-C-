using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
//using Task_5.Contracts;
using Task5.Servises;

namespace Task_5.Controllers;

[Authorize]
public sealed class UsersController(IUserManagementService userManagementService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default)
    {
        var (items, totalCount) = await userManagementService.GetPagedUsersAsync(page, pageSize, search, ct);

        ViewData["Search"] = search;
        ViewData["Page"] = Math.Max(1, page);
        ViewData["PageSize"] = Math.Clamp(pageSize, 1, 200);
        ViewData["TotalCount"] = totalCount;

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(
        long[] selectedIds,
        string? search = null,
        int page = 1,
        CancellationToken ct = default)
    {
        if (selectedIds.Length == 0)
        {
            TempData["Warning"] = "Выберите хотя бы одного пользователя.";
            return RedirectToAction(nameof(Index), new { page, search });
        }

        var actorId = GetCurrentUserId();
        var affected = await userManagementService.BlockUsersAsync(selectedIds, actorId, ct);

        if (actorId.HasValue && selectedIds.Contains(actorId.Value))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Warning"] = "Ваш аккаунт был заблокирован.";
            return RedirectToAction("Login", "Account");
        }

        TempData["Success"] = $"Заблокировано пользователей: {affected}.";
        return RedirectToAction(nameof(Index), new { page, search });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(
        long[] selectedIds,
        string? search = null,
        int page = 1,
        CancellationToken ct = default)
    {
        if (selectedIds.Length == 0)
        {
            TempData["Warning"] = "Выберите хотя бы одного пользователя.";
            return RedirectToAction(nameof(Index), new { page, search });
        }

        var actorId = GetCurrentUserId();
        var affected = await userManagementService.UnblockUsersAsync(selectedIds, actorId, ct);

        TempData["Success"] = $"Разблокировано пользователей: {affected}.";
        return RedirectToAction(nameof(Index), new { page, search });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        long[] selectedIds,
        string? search = null,
        int page = 1,
        CancellationToken ct = default)
    {
        if (selectedIds.Length == 0)
        {
            TempData["Warning"] = "Выберите хотя бы одного пользователя.";
            return RedirectToAction(nameof(Index), new { page, search });
        }

        var actorId = GetCurrentUserId();
        var deleted = await userManagementService.DeleteUsersAsync(selectedIds, actorId, ct);

        if (actorId.HasValue && selectedIds.Contains(actorId.Value))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Info"] = "Ваш аккаунт был удалён.";
            return RedirectToAction("Login", "Account");
        }

        TempData["Success"] = $"Удалено пользователей: {deleted}.";
        return RedirectToAction(nameof(Index), new { page, search });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnverified(
        string? search = null,
        int page = 1,
        CancellationToken ct = default)
    {
        var actorId = GetCurrentUserId();
        var deleted = await userManagementService.DeleteUnverifiedAsync(actorId, ct);

        TempData["Success"] = $"Удалено неподтверждённых пользователей: {deleted}.";
        return RedirectToAction(nameof(Index), new { page, search });
    }

    private long? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out var id) ? id : null;
    }
}
