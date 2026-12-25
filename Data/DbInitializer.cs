using BaiThi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Data;

public sealed class DbInitializer(
    ApplicationDbContext db,
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DbInitializer> logger)
{
    private static readonly string[] Roles = ["Admin", "AcademicStaff", "Lecturer", "Student"];
    private static readonly (string Key, string Role, string Email, string Name)[] SeedAccounts =
    [
        ("Admin", "Admin", "admin@localhost", "Quản trị hệ thống"),
        ("Staff", "AcademicStaff", "staff@localhost", "Chuyên viên Phòng Đào tạo"),
        ("Lecturer", "Lecturer", "lecturer@localhost", "Giảng viên demo"),
        ("Student", "Student", "student@localhost", "Sinh viên demo")
    ];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var roleName in Roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new ApplicationRole { Name = roleName }), $"creating role {roleName}");
            }
        }

        await SeedCatalogAsync(cancellationToken);
        foreach (var account in SeedAccounts)
        {
            await SeedAccountAsync(account.Key, account.Role, account.Email, account.Name, cancellationToken);
        }
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        if (!await db.Faculties.AnyAsync(cancellationToken))
        {
            db.Faculties.AddRange(
                new Faculty { Code = "CNTT", Name = "Công nghệ thông tin" },
                new Faculty { Code = "KT", Name = "Kinh tế" },
                new Faculty { Code = "KTM", Name = "Kỹ thuật mỏ" },
                new Faculty { Code = "TDBD", Name = "Trắc địa - Bản đồ" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Majors.AnyAsync(cancellationToken))
        {
            var faculties = await db.Faculties.ToDictionaryAsync(item => item.Code, cancellationToken);
            db.Majors.AddRange(
                new Major { Code = "CT", Name = "Công nghệ thông tin", FacultyId = faculties["CNTT"].Id },
                new Major { Code = "KT", Name = "Kinh tế", FacultyId = faculties["KT"].Id },
                new Major { Code = "KM", Name = "Kỹ thuật mỏ", FacultyId = faculties["KTM"].Id },
                new Major { Code = "TDBD", Name = "Trắc địa - Bản đồ", FacultyId = faculties["TDBD"].Id });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.CertificateTypes.AnyAsync(cancellationToken))
        {
            db.CertificateTypes.AddRange(
                new CertificateType { Code = "TOEIC", Name = "TOEIC" },
                new CertificateType { Code = "IELTS", Name = "IELTS" },
                new CertificateType { Code = "VSTEP", Name = "VSTEP" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.GraduationRules.AnyAsync(cancellationToken))
        {
            var majors = await db.Majors.ToListAsync(cancellationToken);
            var types = await db.CertificateTypes.ToDictionaryAsync(item => item.Code, cancellationToken);
            var rules = new List<GraduationRule>();
            foreach (var major in majors)
            {
                foreach (var cohort in new[] { "K65", "K66", "K67" })
                {
                    rules.Add(new GraduationRule { MajorId = major.Id, Cohort = cohort, CertificateTypeId = types["TOEIC"].Id, MinimumScore = 500, ValidityMonths = 24 });
                    rules.Add(new GraduationRule { MajorId = major.Id, Cohort = cohort, CertificateTypeId = types["IELTS"].Id, MinimumScore = 5, ValidityMonths = 24 });
                    rules.Add(new GraduationRule { MajorId = major.Id, Cohort = cohort, CertificateTypeId = types["VSTEP"].Id, MinimumScore = 4, ValidityMonths = 24 });
                }
            }
            db.GraduationRules.AddRange(rules);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SeedAccountAsync(
        string key,
        string roleName,
        string defaultEmail,
        string displayName,
        CancellationToken cancellationToken)
    {
        var section = configuration.GetSection($"Seed:Accounts:{key}");
        var email = section["Email"];
        var password = section["Password"];
        if (environment.IsDevelopment())
        {
            email ??= defaultEmail;
            password ??= "DevOnly-ChangeMe-2026!";
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed account {Role} skipped; configure Seed:Accounts:{Key}:Email and Password.", roleName, key);
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = section["UserName"] ?? email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName
            };
            EnsureSucceeded(await userManager.CreateAsync(user, password), $"creating {roleName} seed user");
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, roleName), $"assigning {roleName} role");
        }

        if (key == "Student")
        {
            var studentNumber = section["StudentNumber"] ?? "2121050001";
            var student = await db.Students.SingleOrDefaultAsync(item => item.StudentNumber == studentNumber, cancellationToken);
            if (student is null)
            {
                var major = await db.Majors.SingleAsync(item => item.Code == "CT", cancellationToken);
                student = new Student
                {
                    StudentNumber = studentNumber,
                    FullName = displayName,
                    Email = email,
                    MajorId = major.Id,
                    Cohort = "K67",
                    ClassName = "DCCTCT67_01",
                    StudyYear = 3,
                    UserId = user.Id
                };
                db.Students.Add(student);
                await db.SaveChangesAsync(cancellationToken);
            }
            else if (student.UserId is null)
            {
                student.UserId = user.Id;
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Identity failed while {operation}: {errors}");
        }
    }
}
