using System.Text.Encodings.Web;
using BaiThi.Data;
using BaiThi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Controllers;

public sealed class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext db,
    IEmailSender emailSender,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut) ModelState.AddModelError(string.Empty, "Tài khoản tạm khóa. Vui lòng thử lại sau.");
        else if (result.IsNotAllowed) ModelState.AddModelError(string.Empty, "Vui lòng xác nhận email trước khi đăng nhập.");
        else ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register(CancellationToken cancellationToken)
    {
        ViewBag.Majors = await db.Majors.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, int majorId, CancellationToken cancellationToken)
    {
        ViewBag.Majors = await db.Majors.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);
        var major = await db.Majors.FindAsync([majorId], cancellationToken);
        if (major is null) ModelState.AddModelError(nameof(majorId), "Ngành học không hợp lệ.");
        if (await db.Students.AnyAsync(student => student.StudentNumber == model.StudentNumber, cancellationToken))
            ModelState.AddModelError(nameof(model.StudentNumber), "Mã sinh viên đã đăng ký.");
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.FullName.Trim(),
            EmailConfirmed = false
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        var student = new Student
        {
            StudentNumber = model.StudentNumber.Trim(),
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Cohort = model.Cohort.Trim(),
            ClassName = model.ClassName.Trim(),
            StudyYear = 1,
            MajorId = major!.Id,
            UserId = user.Id
        };
        db.Students.Add(student);
        var studentResult = await userManager.AddToRoleAsync(user, "Student");
        if (!studentResult.Succeeded)
        {
            db.Students.Remove(student);
            await userManager.DeleteAsync(user);
            foreach (var error in studentResult.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        await db.SaveChangesAsync(cancellationToken);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var confirmationUrl = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, token }, Request.Scheme);
        try
        {
            await emailSender.SendEmailAsync(user.Email!, "Xác nhận email tài khoản", $"<p>Xin chào {HtmlEncoder.Default.Encode(model.FullName)},</p><p>Vui lòng xác nhận địa chỉ email bằng cách <a href=\"{HtmlEncoder.Default.Encode(confirmationUrl ?? string.Empty)}\">nhấn vào đây</a>.</p>");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed sending confirmation email to user {UserId}", user.Id);
            TempData["AccountMessage"] = "Tài khoản đã tạo nhưng email xác nhận chưa gửi được. Vui lòng liên hệ quản trị viên.";
            return RedirectToAction(nameof(Login));
        }

        TempData["AccountMessage"] = "Đã tạo tài khoản. Vui lòng mở email để xác nhận trước khi đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token)) return BadRequest();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return NotFound();
        var result = await userManager.ConfirmEmailAsync(user, token);
        TempData["AccountMessage"] = result.Succeeded ? "Email đã được xác nhận. Bạn có thể đăng nhập." : "Liên kết xác nhận không hợp lệ hoặc đã hết hạn.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null && await userManager.IsEmailConfirmedAsync(user))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetUrl = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme);
            try
            {
                await emailSender.SendEmailAsync(user.Email!, "Đặt lại mật khẩu", $"<p>Để đặt lại mật khẩu, <a href=\"{HtmlEncoder.Default.Encode(resetUrl ?? string.Empty)}\">nhấn vào đây</a>.</p>");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed sending password reset email to user {UserId}", user.Id);
                ModelState.AddModelError(string.Empty, "Không thể gửi email lúc này. Vui lòng thử lại sau.");
                return View(model);
            }
        }
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token)) return BadRequest();
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null) return RedirectToAction(nameof(ResetPasswordConfirmation));
        var result = await userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded) return RedirectToAction(nameof(ResetPasswordConfirmation));
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPasswordConfirmation() => View();
}
