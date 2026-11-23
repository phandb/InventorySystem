using InventorySystem.Models;
using InventorySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)    
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // GET: /Account/Login
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null, string? reason = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Reason"] = reason;
            return View();
        }

        // POST:  /Account/Login
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "invalid email or password.");
                return View(model);
            }

            // Check the password (counts failed attempts toward lockout) without sign in yet
            var result = await _signInManager.CheckPasswordSignInAsync(
                user, model.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty,
                    "Too many failed attempts.  Your account is locked for 15 minutes.");
                return View(model);

            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "invalid email or password.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty,
                    "Youra account is deactivated.  Contact an administrator.");
                return View(model);
            }

            // Password is correct and the account is active:  Sign in
            await _signInManager.SignInAsync(user, isPersistent: false);

            if (!string.IsNullOrEmpty(returnUrl ) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // POST: /Account/Logout — the real logout (from the Log out button)
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(string? reason = null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login), new { reason});
        }

        // GET: /Account/Logout — someone landed here by URL, refresh, or an expired session.
        // Don't sign out on a GET (a link on another site could trigger it); just go to Login.
        [AllowAnonymous]
        [HttpGet]
        [ActionName("Logout")]
        public IActionResult LogoutGet()
        {
            return RedirectToAction(nameof(Login));
        }

        // GET:  /Account/AccessDenied
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Account/KeepAlive — called by idle-timer.js while the user is active.
        // Any authenticated request renews the sliding login cookie; this one returns nothing.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult KeepAlive()
        {
            return NoContent();
        }
    }
}
