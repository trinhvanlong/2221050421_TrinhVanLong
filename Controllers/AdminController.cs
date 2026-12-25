using System.Security.Claims;
using System.Text.Json;
using BaiThi.Data;
using BaiThi.Models;
using BaiThi.Security;
using BaiThi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Controllers;

[DynamicAuthorize]
public sealed class AdminController(
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db,
    IActionDescriptorCollectionProvider actionDescriptors,
    IActionPermissionService permissionService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles.OrderBy(role => role.Name).ToListAsync(cancellationToken);
        return View(roles);
    }

    [HttpGet]
    public async Task<IActionResult> RoleForm(string? id = null)
    {
        var role = string.IsNullOrWhiteSpace(id) ? new ApplicationRole() : await roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        return PartialView("_RoleForm", role);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRole(string? id, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 256)
            return Json(new { success = false, message = "Tên role bắt buộc và tối đa 256 ký tự.", errors = new[] { "Tên role không hợp lệ." } });
        IdentityResult result;
        if (string.IsNullOrWhiteSpace(id))
        {
            result = await roleManager.CreateAsync(new ApplicationRole { Name = name.Trim() });
        }
        else
        {
            var role = await roleManager.FindByIdAsync(id);
            if (role is null) return Json(new { success = false, message = "Không tìm thấy role." });
            if (role.Name == "Admin") return Json(new { success = false, message = "Không thể đổi tên role Admin." });
            role.Name = name.Trim();
            result = await roleManager.UpdateAsync(role);
        }
        return result.Succeeded
            ? Json(new { success = true, message = "Đã lưu role." })
            : Json(new { success = false, message = string.Join("; ", result.Errors.Select(error => error.Description)), errors = result.Errors.Select(error => error.Description) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null) return Json(new { success = false, message = "Không tìm thấy role." });
        if (role.Name == "Admin") return Json(new { success = false, message = "Không thể xóa role Admin." });
        var result = await roleManager.DeleteAsync(role);
        return result.Succeeded
            ? Json(new { success = true, message = "Đã xóa role." })
            : Json(new { success = false, message = string.Join("; ", result.Errors.Select(error => error.Description)) });
    }

    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.OrderBy(user => user.Email).ToListAsync(cancellationToken);
        var assignments = new List<RoleAssignmentViewModel>();
        var allRoles = await roleManager.Roles.Select(role => role.Name!).ToListAsync(cancellationToken);
        foreach (var user in users)
        {
            var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
            assignments.Add(new RoleAssignmentViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? user.Id,
                DisplayName = user.DisplayName,
                StudentCode = student?.StudentNumber,
                RoleNames = (await userManager.GetRolesAsync(user)).ToArray(),
                AllRoles = allRoles
            });
        }
        return View(assignments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignUserRoles(string userId, string[]? roles, string? studentCode, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return Json(new { success = false, message = "Không tìm thấy người dùng." });
        var selectedRoles = (roles ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var knownRoleNames = await roleManager.Roles.Select(role => role.Name!).ToListAsync(cancellationToken);
        if (selectedRoles.Any(role => !knownRoleNames.Contains(role, StringComparer.OrdinalIgnoreCase)))
            return Json(new { success = false, message = "Có role không hợp lệ." });

        Student? selectedStudent = null;
        if (selectedRoles.Contains("Student", StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(studentCode))
                return Json(new { success = false, message = "Cần liên kết mã sinh viên cho role Student." });
            selectedStudent = await db.Students.SingleOrDefaultAsync(item => item.StudentNumber == studentCode.Trim(), cancellationToken);
            if (selectedStudent is null)
                return Json(new { success = false, message = "Không tìm thấy mã sinh viên." });
            if (selectedStudent.UserId is not null && selectedStudent.UserId != user.Id)
                return Json(new { success = false, message = "Mã sinh viên đã liên kết với tài khoản khác." });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var currentRoles = await userManager.GetRolesAsync(user);
        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles.Except(selectedRoles, StringComparer.OrdinalIgnoreCase));
        if (!removeResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Json(new { success = false, message = string.Join("; ", removeResult.Errors.Select(error => error.Description)) });
        }
        var addResult = await userManager.AddToRolesAsync(user, selectedRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase));
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Json(new { success = false, message = string.Join("; ", addResult.Errors.Select(error => error.Description)) });
        }

        var priorStudent = await db.Students.SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
        if (priorStudent is not null && priorStudent.Id != selectedStudent?.Id) priorStudent.UserId = null;
        if (selectedStudent is not null) selectedStudent.UserId = user.Id;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Json(new { success = true, message = "Đã cập nhật vai trò và liên kết sinh viên." });
    }

    [HttpGet]
    public async Task<IActionResult> Permissions(string? roleId, CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles.OrderBy(role => role.Name).ToListAsync(cancellationToken);
        var selectedRole = roles.FirstOrDefault(role => role.Id == roleId) ?? roles.FirstOrDefault(role => role.Name == "AcademicStaff") ?? roles.FirstOrDefault();
        if (selectedRole is null) return View(new PermissionMatrixViewModel { RoleId = "", RoleName = "", Rows = [] });
        var granted = await db.ActionPermissions.AsNoTracking()
            .Where(item => item.RoleId == selectedRole.Id && item.IsAllowed)
            .Select(item => new { item.AreaName, item.ControllerName, item.ActionName })
            .ToListAsync(cancellationToken);
        var grantedKeys = granted.Select(item => ActionKey(item.AreaName, item.ControllerName, item.ActionName))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = GetActions()
            .Select(action => new PermissionMatrixRow(action.Area, action.Controller, action.Action, grantedKeys.Contains(ActionKey(action.Area, action.Controller, action.Action))))
            .ToArray();
        ViewBag.Roles = roles;
        return View(new PermissionMatrixViewModel { RoleId = selectedRole.Id, RoleName = selectedRole.Name ?? "", Rows = rows });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePermissions(string roleId, string[]? allowedActions, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null) return NotFound();
        var selected = (allowedActions ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var actions = GetActions().Where(action => selected.Contains(ActionKey(action.Area, action.Controller, action.Action))).ToArray();
        if (selected.Count != actions.Length)
            return BadRequest(new { success = false, message = "Ma trận có chứa action không hợp lệ." });
        var permissions = actions.Select(action => new ActionPermission
        {
            RoleId = role.Id,
            ControllerName = action.Controller,
            ActionName = action.Action,
            AreaName = string.IsNullOrWhiteSpace(action.Area) ? null : action.Area,
            IsAllowed = true
        }).ToArray();
        await permissionService.ReplaceRolePermissionsAsync(
            role.Id,
            permissions,
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken);
        return Json(new { success = true, message = $"Đã lưu {permissions.Length} quyền cho role {role.Name}." });
    }

    private IReadOnlyList<(string Area, string Controller, string Action)> GetActions()
    {
        return actionDescriptors.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Where(descriptor =>
                !descriptor.ControllerName.Equals("Account", StringComparison.OrdinalIgnoreCase) &&
                !descriptor.ControllerName.Equals("Auth", StringComparison.OrdinalIgnoreCase) &&
                !descriptor.MethodInfo.IsDefined(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), true) &&
                !descriptor.ControllerTypeInfo.IsDefined(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), true))
            .Select(descriptor =>
            {
                descriptor.RouteValues.TryGetValue("area", out var area);
                return (Area: area ?? "", Controller: descriptor.ControllerName, Action: descriptor.ActionName);
            })
            .Distinct()
            .OrderBy(item => item.Area).ThenBy(item => item.Controller).ThenBy(item => item.Action)
            .ToArray();
    }

    private static string ActionKey(string? area, string controller, string action) => $"{area ?? ""}|{controller}|{action}";
}
