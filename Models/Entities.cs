using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BaiThi.Models;

public sealed class ApplicationUser : IdentityUser
{
    [StringLength(160)]
    public string? DisplayName { get; set; }
}

public sealed class ApplicationRole : IdentityRole
{
    public ICollection<ActionPermission> ActionPermissions { get; set; } = new List<ActionPermission>();
}

public sealed class Faculty
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Major> Majors { get; set; } = new List<Major>();
}

public sealed class Major
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<GraduationRule> GraduationRules { get; set; } = new List<GraduationRule>();
}

public sealed class CertificateType
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    public ICollection<GraduationRule> GraduationRules { get; set; } = new List<GraduationRule>();
    public ICollection<StudentCertificate> StudentCertificates { get; set; } = new List<StudentCertificate>();
}

public sealed class GraduationRule
{
    public int Id { get; set; }
    public int MajorId { get; set; }
    public Major Major { get; set; } = null!;
    public int CertificateTypeId { get; set; }
    public CertificateType CertificateType { get; set; } = null!;
    [Required, StringLength(20)]
    public string Cohort { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;

    [Range(0, 990)]
    public decimal? MinimumScore { get; set; }
    [Range(0, 990)]
    public decimal? MinimumComponentScore { get; set; }
    [Range(1, 120)]
    public int ValidityMonths { get; set; } = 24;
}

public sealed class Student
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Required, StringLength(20)]
    public string Cohort { get; set; } = string.Empty;
    [StringLength(40)]
    public string? ClassName { get; set; }
    [Range(1, 8)]
    public int StudyYear { get; set; } = 1;
    public int MajorId { get; set; }
    public Major Major { get; set; } = null!;

    [StringLength(450)]
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ICollection<StudentCertificate> Certificates { get; set; } = new List<StudentCertificate>();
}

public sealed class StudentCertificate
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CertificateTypeId { get; set; }
    public CertificateType CertificateType { get; set; } = null!;
    public DateOnly IssuedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }

    [Required, StringLength(100)]
    public string CertificateNumber { get; set; } = string.Empty;
    [Range(0, 990)]
    public decimal Score { get; set; }
    [Range(0, 990)]
    public decimal? ListeningScore { get; set; }
    [Range(0, 990)]
    public decimal? SpeakingScore { get; set; }
    [Range(0, 990)]
    public decimal? ReadingScore { get; set; }
    [Range(0, 990)]
    public decimal? WritingScore { get; set; }
    [StringLength(160)]
    public string Issuer { get; set; } = string.Empty;
    [StringLength(40)]
    public string Status { get; set; } = "Pending";
    [StringLength(1000)]
    public string? RejectionReason { get; set; }
    [StringLength(500)]
    public string? EvidencePath { get; set; }
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
    [StringLength(450)]
    public string? ReviewedByUserId { get; set; }
    public ApplicationUser? ReviewedByUser { get; set; }
    public int? InternalExamId { get; set; }
    public InternalExam? InternalExam { get; set; }
}

public sealed class InternalExam
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    public DateTime ScheduledAt { get; set; }
    public int? MajorId { get; set; }
    public Major? Major { get; set; }
    [Range(1, 5000)]
    public int Capacity { get; set; } = 100;
    [StringLength(40)]
    public string Status { get; set; } = "Scheduled";
}

public sealed class ActionPermission
{
    public int Id { get; set; }

    [Required, StringLength(450)]
    public string RoleId { get; set; } = string.Empty;
    public ApplicationRole Role { get; set; } = null!;

    [Required, StringLength(100)]
    public string ControllerName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ActionName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? AreaName { get; set; }

    public bool IsAllowed { get; set; }
}

public sealed class AuditLog
{
    public long Id { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }

    [Required, StringLength(100)]
    public string Action { get; set; } = string.Empty;

    [StringLength(160)]
    public string? EntityName { get; set; }

    [StringLength(450)]
    public string? EntityKey { get; set; }

    public string? ChangesJson { get; set; }

    [StringLength(64)]
    public string? IpAddress { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
