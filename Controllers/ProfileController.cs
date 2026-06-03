using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SalesforceCRM.Models;
using SalesforceCRM.Services;

namespace SalesforceCRM.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISalesforceService _sfService;
        private readonly ILogger<ProfileController> _logger;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            ISalesforceService sfService,
            ILogger<ProfileController> logger)
        {
            _userManager = userManager;
            _sfService = sfService;
            _logger = logger;
        }

        // ── GET /Profile or /Profile/Index/{userId} ───────────────────────────
        [HttpGet]
        public async Task<IActionResult> Index(string? userId)
        {
            var currentUser = await _userManager.GetUserAsync(User)
                              ?? throw new InvalidOperationException("User not found");

            var targetUserId = userId ?? currentUser.Id;

            var isAdmin = User.IsInRole("Admin");
            if (targetUserId != currentUser.Id && !isAdmin)
                return Forbid();

            var targetUser = await _userManager.FindByIdAsync(targetUserId);
            if (targetUser == null) return NotFound();

            if (TempData["Success"] is string msg)
                ViewBag.SuccessMessage = msg;

            ViewBag.TargetUser = targetUser;
            ViewBag.IsOwnerOrAdmin = (targetUserId == currentUser.Id || isAdmin);
            return View(targetUser);
        }

        // ── GET /Profile/SyncToSalesforce?userId=... ──────────────────────────
        [HttpGet]
        public async Task<IActionResult> SyncToSalesforce(string userId)
        {
            if (!await CanAccessUser(userId))
                return Forbid();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            // Already synced? redirect back
            if (user.IsSyncedToSalesforce)
            {
                TempData["Success"] =
                    $"ℹ️ Already synced — Account: {user.SalesforceAccountId} | Contact: {user.SalesforceContactId}";
                return RedirectToAction(nameof(Index), new { userId });
            }

            // Pre-fill from identity data
            var nameParts = (user.FullName ?? "").Split(' ', 2);
            var vm = new SalesforceSyncViewModel
            {
                FirstName = nameParts.Length > 0 ? nameParts[0] : "",
                LastName = nameParts.Length > 1 ? nameParts[1] : "",
                Email = user.Email ?? "",
                Phone = user.PhoneNumber,
                AccountName = user.FullName ?? user.UserName ?? ""
            };

            ViewBag.TargetUser = user;
            return View(vm);
        }

        // ── POST /Profile/SyncToSalesforce?userId=... ─────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncToSalesforce(
            string userId, SalesforceSyncViewModel model)
        {
            if (!await CanAccessUser(userId))
                return Forbid();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.TargetUser = user;
                return View(model);
            }

            _logger.LogInformation(
                "Syncing user {UserId} ({Email}) to Salesforce…", userId, model.Email);

            var result = await _sfService.CreateAccountAndContactAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError("", $"Salesforce error: {result.ErrorMessage}");
                ViewBag.TargetUser = user;
                return View(model);
            }

            user.SalesforceAccountId = result.AccountId;
            user.SalesforceContactId = result.ContactId;
            user.SalesforceSyncedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            _logger.LogInformation(
                "User {UserId} synced → Account {AccId}, Contact {ConId}",
                userId, result.AccountId, result.ContactId);

            TempData["Success"] =
                $"✅ Successfully synced! Account: {result.AccountId} | Contact: {result.ContactId}";

            return RedirectToAction(nameof(Index), new { userId });
        }

        // ── Helper ────────────────────────────────────────────────────────────
        private async Task<bool> CanAccessUser(string userId)
        {
            var current = await _userManager.GetUserAsync(User);
            if (current == null) return false;
            return current.Id == userId || User.IsInRole("Admin");
        }
    }
}