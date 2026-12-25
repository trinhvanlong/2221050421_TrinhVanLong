using BaiThi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<CertificateType> CertificateTypes => Set<CertificateType>();
    public DbSet<GraduationRule> GraduationRules => Set<GraduationRule>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentCertificate> StudentCertificates => Set<StudentCertificate>();
    public DbSet<InternalExam> InternalExams => Set<InternalExam>();
    public DbSet<ActionPermission> ActionPermissions => Set<ActionPermission>();
    public DbSet<ActionPermission> RoleActionPermissions => Set<ActionPermission>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Faculty>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<Major>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<CertificateType>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<Student>().HasIndex(x => x.StudentNumber).IsUnique();
        builder.Entity<InternalExam>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<ActionPermission>().ToTable("RoleActionPermissions");
        builder.Entity<GraduationRule>()
            .Property(x => x.MinimumScore)
            .HasPrecision(6, 2);
        builder.Entity<GraduationRule>()
            .Property(x => x.MinimumComponentScore)
            .HasPrecision(6, 2);
        builder.Entity<StudentCertificate>()
            .Property(x => x.Score)
            .HasPrecision(6, 2);
        builder.Entity<StudentCertificate>()
            .Property(x => x.ListeningScore)
            .HasPrecision(6, 2);
        builder.Entity<StudentCertificate>()
            .Property(x => x.SpeakingScore)
            .HasPrecision(6, 2);
        builder.Entity<StudentCertificate>()
            .Property(x => x.ReadingScore)
            .HasPrecision(6, 2);
        builder.Entity<StudentCertificate>()
            .Property(x => x.WritingScore)
            .HasPrecision(6, 2);
        builder.Entity<ActionPermission>()
            .HasIndex(x => new { x.RoleId, x.ControllerName, x.ActionName, x.AreaName })
            .IsUnique();
        builder.Entity<StudentCertificate>().HasIndex(x => x.CertificateNumber).IsUnique();

        builder.Entity<Major>()
            .HasOne(x => x.Faculty)
            .WithMany(x => x.Majors)
            .HasForeignKey(x => x.FacultyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<GraduationRule>()
            .HasIndex(x => new { x.MajorId, x.Cohort, x.CertificateTypeId })
            .IsUnique();
        builder.Entity<GraduationRule>()
            .HasOne(x => x.Major)
            .WithMany(x => x.GraduationRules)
            .HasForeignKey(x => x.MajorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<GraduationRule>()
            .HasOne(x => x.CertificateType)
            .WithMany(x => x.GraduationRules)
            .HasForeignKey(x => x.CertificateTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Student>()
            .HasOne(x => x.Major)
            .WithMany(x => x.Students)
            .HasForeignKey(x => x.MajorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Student>()
            .HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<Student>(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<StudentCertificate>()
            .HasOne(x => x.Student)
            .WithMany(x => x.Certificates)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<StudentCertificate>()
            .HasOne(x => x.CertificateType)
            .WithMany(x => x.StudentCertificates)
            .HasForeignKey(x => x.CertificateTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<InternalExam>()
            .HasOne(x => x.Major)
            .WithMany()
            .HasForeignKey(x => x.MajorId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<ActionPermission>()
            .HasOne(x => x.Role)
            .WithMany(x => x.ActionPermissions)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<StudentCertificate>()
            .HasOne(x => x.ReviewedByUser)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<StudentCertificate>()
            .HasOne(x => x.InternalExam)
            .WithMany()
            .HasForeignKey(x => x.InternalExamId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
