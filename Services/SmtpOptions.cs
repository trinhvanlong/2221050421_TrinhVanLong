using System.ComponentModel.DataAnnotations;

namespace BaiThi.Services;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required, StringLength(255)]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 1025;

    [Required, EmailAddress, StringLength(256)]
    public string FromEmail { get; set; } = "noreply@example.invalid";

    [StringLength(160)]
    public string FromName { get; set; } = "BaiThi";

    public bool EnableSsl { get; set; }

    [StringLength(256)]
    public string? Username { get; set; }

    [StringLength(512)]
    public string? Password { get; set; }
}
