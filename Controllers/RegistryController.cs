using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using BaiThi.Data;
using BaiThi.Models;
using BaiThi.Security;
using BaiThi.Services;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Controllers;

[DynamicAuthorize]
public sealed class RegistryController(
    ApplicationDbContext db,
    IWebHostEnvironment environment,
    IAuditLogService auditLog,
    IEmailSender emailSender,
    ILogger<RegistryController> logger) : Controller
{
    private sealed record FieldDefinition(string Name, string Label, string Type, bool Required = false, string? Hint = null);
    private sealed record EntityDefinition(string Key, string Title, string Description, Type Type, string[] Columns, FieldDefinition[] Fields, bool CanImport = false);

    private static readonly IReadOnlyDictionary<string, EntityDefinition> Definitions =
        new Dictionary<string, EntityDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["faculties"] = new("faculties", "Khoa", "Quản lý danh mục khoa đào tạo.", typeof(Faculty), ["Code", "Name"],
                [new("Code", "Mã khoa", "text", true), new("Name", "Tên khoa", "text", true)], true),
            ["majors"] = new("majors", "Ngành đào tạo", "Quản lý ngành học và khoa trực thuộc.", typeof(Major), ["Code", "Name", "FacultyId"],
                [new("Code", "Mã ngành", "text", true), new("Name", "Tên ngành", "text", true), new("FacultyId", "Khoa", "select", true)], true),
            ["certificatetypes"] = new("certificatetypes", "Loại chứng chỉ", "Quản lý các loại chứng chỉ ngoại ngữ được công nhận.", typeof(CertificateType), ["Code", "Name"],
                [new("Code", "Mã chứng chỉ", "text", true), new("Name", "Tên chứng chỉ", "text", true)], true),
            ["graduationrules"] = new("graduationrules", "Quy chế chuẩn đầu ra", "Thiết lập ngưỡng chứng chỉ theo khóa và ngành đào tạo.", typeof(GraduationRule), ["Cohort", "MajorId", "CertificateTypeId", "MinimumScore", "MinimumComponentScore", "ValidityMonths"],
                [new("Cohort", "Khóa", "text", true), new("MajorId", "Ngành", "select", true), new("CertificateTypeId", "Loại chứng chỉ", "select", true), new("MinimumScore", "Điểm tổng tối thiểu", "number", true), new("MinimumComponentScore", "Điểm thành phần tối thiểu", "number"), new("ValidityMonths", "Hiệu lực (tháng)", "number", true), new("IsRequired", "Bắt buộc", "checkbox")], true),
            ["students"] = new("students", "Sinh viên", "Quản lý hồ sơ sinh viên và thông tin xét tốt nghiệp.", typeof(Student), ["StudentNumber", "FullName", "MajorId", "Cohort", "ClassName", "StudyYear"],
                [new("StudentNumber", "Mã sinh viên", "text", true), new("FullName", "Họ và tên", "text", true), new("Email", "Email", "email"), new("MajorId", "Ngành", "select", true), new("Cohort", "Khóa", "text", true), new("ClassName", "Lớp", "text"), new("StudyYear", "Năm học", "number", true)], true),
            ["certificates"] = new("certificates", "Hồ sơ chứng chỉ", "Tiếp nhận và hậu kiểm chứng chỉ ngoại ngữ của sinh viên.", typeof(StudentCertificate), ["StudentId", "CertificateTypeId", "CertificateNumber", "Score", "IssuedOn", "ExpiresOn", "Status"],
                [new("StudentId", "Sinh viên", "select", true), new("CertificateTypeId", "Loại chứng chỉ", "select", true), new("CertificateNumber", "Số hiệu", "text", true), new("Score", "Điểm tổng", "number", true), new("ListeningScore", "Điểm nghe", "number"), new("SpeakingScore", "Điểm nói", "number"), new("ReadingScore", "Điểm đọc", "number"), new("WritingScore", "Điểm viết", "number"), new("IssuedOn", "Ngày thi", "date", true), new("ExpiresOn", "Ngày hết hạn", "date"), new("Issuer", "Nơi cấp", "text", true), new("Status", "Trạng thái", "readonly"), new("RejectionReason", "Lý do từ chối", "textarea"), new("EvidencePath", "Tệp minh chứng hiện tại", "readonly"), new("EvidenceFile", "Ảnh/PDF minh chứng", "file", false, "Tối đa 10MB. Tệp được lưu trên máy chủ.")], true),
            ["exams"] = new("exams", "Kỳ thi nội bộ", "Quản lý kỳ thi đánh giá năng lực ngoại ngữ tại trường.", typeof(InternalExam), ["Code", "Name", "ScheduledAt", "MajorId", "Capacity", "Status"],
                [new("Code", "Mã kỳ thi", "text", true), new("Name", "Tên kỳ thi", "text", true), new("ScheduledAt", "Thời gian", "datetime-local", true), new("MajorId", "Ngành áp dụng", "select"), new("Capacity", "Sức chứa", "number", true), new("Status", "Trạng thái", "select", true)], true)
        };

    [HttpGet]
    public async Task<IActionResult> Index(string entity = "students", CancellationToken cancellationToken = default)
    {
        var definition = GetDefinition(entity);
        if (definition is null) return NotFound();
        if (User.IsInRole("Student") && definition.Key != "certificates") return Forbid();
        return View(await BuildPageAsync(definition, null, cancellationToken));
    }

    private async Task<List<Student>> LoadStudentsAsync(CancellationToken cancellationToken)
    {
        var query = db.Students.AsNoTracking().Include(item => item.Major).ThenInclude(item => item.Faculty).AsQueryable();
        if (User.IsInRole("Student"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            query = query.Where(item => item.UserId == userId);
        }
        return await query.OrderBy(item => item.StudentNumber).ToListAsync(cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Table(string entity, string? q, CancellationToken cancellationToken)
    {
        var definition = GetDefinition(entity);
        if (definition is null) return NotFound();
        if (User.IsInRole("Student") && definition.Key != "certificates") return Forbid();
        return PartialView("_RegistryTable", await BuildPageAsync(definition, q, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Form(string entity, int? id, bool details = false, CancellationToken cancellationToken = default)
    {
        var definition = GetDefinition(entity);
        if (definition is null) return NotFound();
        if (User.IsInRole("Student") && definition.Key != "certificates") return Forbid();
        object? record = null;
        if (id.HasValue)
        {
            record = await FindAsync(definition.Key, id.Value, cancellationToken);
            if (record is null) return NotFound();
            if (definition.Key == "certificates" && User.IsInRole("Student") &&
                ((StudentCertificate)record).StudentId != await GetCurrentStudentIdAsync(cancellationToken))
                return Forbid();
            if (definition.Key == "certificates" && User.IsInRole("Student") &&
                ((StudentCertificate)record).Status is "Passed" or "OriginalCheck")
                return Forbid();
        }

        return PartialView("_RegistryForm", await BuildFormAsync(definition, record, details, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string entity, int? id, IFormCollection form, IFormFile? evidenceFile, CancellationToken cancellationToken)
    {
        var definition = GetDefinition(entity);
        if (definition is null) return NotFound();
        if (User.IsInRole("Student") && definition.Key != "certificates") return Forbid();
        object record;
        if (id.HasValue)
        {
            record = await FindAsync(definition.Key, id.Value, cancellationToken) ?? throw new KeyNotFoundException("Không tìm thấy bản ghi.");
        }
        else
        {
            record = CreateRecord(definition);
        }
        if (definition.Key == "certificates" && User.IsInRole("Student"))
        {
            var studentId = await GetCurrentStudentIdAsync(cancellationToken);
            if (!studentId.HasValue) return Forbid();
            if (id.HasValue && ((StudentCertificate)record).StudentId != studentId.Value) return Forbid();
            if (id.HasValue && ((StudentCertificate)record).Status is "Passed" or "OriginalCheck") return Forbid();
            ((StudentCertificate)record).StudentId = studentId.Value;
        }

        foreach (var field in definition.Fields.Where(field => field.Type is not ("file" or "readonly")))
        {
            if (form.TryGetValue(field.Name, out var value))
            {
                if (!TrySetValue(record, field.Name, value.ToArray().LastOrDefault() ?? "", out var error))
                {
                    ModelState.AddModelError(field.Name, error!);
                }
            }
        }
        if (record is StudentCertificate certificate && evidenceFile is not null)
        {
            var validation = await TryValidateEvidenceAsync(evidenceFile, cancellationToken);
            if (!validation.IsValid)
            {
                ModelState.AddModelError("EvidenceFile", validation.Error!);
            }
        }
        if (record is StudentCertificate pendingCertificate && User.IsInRole("Student") &&
            evidenceFile is null && string.IsNullOrWhiteSpace(pendingCertificate.EvidencePath))
            ModelState.AddModelError("EvidenceFile", "Sinh viên phải đính kèm ảnh hoặc PDF chứng chỉ.");
        if (record is StudentCertificate newCertificate)
        {
            if (!id.HasValue) newCertificate.SubmittedAt = DateTimeOffset.UtcNow;
            if (await db.StudentCertificates.AnyAsync(other => other.Id != newCertificate.Id && other.CertificateNumber == newCertificate.CertificateNumber, cancellationToken))
                ModelState.AddModelError(nameof(newCertificate.CertificateNumber), "Số hiệu chứng chỉ đã tồn tại.");
            if (newCertificate.ExpiresOn.HasValue && newCertificate.ExpiresOn.Value < DateOnly.FromDateTime(DateTime.UtcNow))
                ModelState.AddModelError(nameof(newCertificate.ExpiresOn), "Không thể nộp chứng chỉ đã hết hạn.");
            if (User.IsInRole("Student"))
            {
                newCertificate.StudentId = await GetCurrentStudentIdAsync(cancellationToken) ?? 0;
                newCertificate.Status = "Pending";
                newCertificate.RejectionReason = null;
                newCertificate.ReviewedAt = null;
                newCertificate.ReviewedByUserId = null;
            }
        }

        ValidateEntity(record);
        await ValidateForeignKeysAsync(record, cancellationToken);
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_RegistryForm", await BuildFormAsync(definition, record, false, cancellationToken));
        }

        string? savedFilePath = null;
        var previousEvidencePath = (record as StudentCertificate)?.EvidencePath;
        if (record is StudentCertificate uploadCertificate && evidenceFile is not null)
        {
            savedFilePath = await SaveEvidenceAsync(evidenceFile, cancellationToken);
            uploadCertificate.EvidencePath = savedFilePath;
            if (string.IsNullOrWhiteSpace(uploadCertificate.Status)) uploadCertificate.Status = "Pending";
        }

        try
        {
            if (id.HasValue)
                db.Entry(record).State = EntityState.Modified;
            else
                AddRecord(definition.Key, record);
            await db.SaveChangesAsync(cancellationToken);
            if (savedFilePath is not null && !string.IsNullOrWhiteSpace(previousEvidencePath))
                DeleteEvidence(previousEvidencePath);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Registry save failed for {Entity}", definition.Key);
            if (savedFilePath is not null) DeleteEvidence(savedFilePath);
            ModelState.AddModelError(string.Empty, "Không thể lưu dữ liệu. Kiểm tra khóa trùng hoặc thông tin liên kết.");
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return PartialView("_RegistryForm", await BuildFormAsync(definition, record, false, cancellationToken));
        }

        return Json(new { success = true, message = id.HasValue ? "Đã cập nhật bản ghi." : "Đã tạo bản ghi." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string entity, int id, CancellationToken cancellationToken)
    {
        var definition = GetDefinition(entity);
        if (definition is null) return NotFound();
        if (User.IsInRole("Student") && definition.Key != "certificates") return Forbid();
        var record = await FindAsync(definition.Key, id, cancellationToken);
        if (record is null) return Json(new { success = false, message = "Không tìm thấy bản ghi." });
        if (record is StudentCertificate ownedCertificate && User.IsInRole("Student") &&
            ownedCertificate.StudentId != await GetCurrentStudentIdAsync(cancellationToken))
            return Forbid();
        if (record is StudentCertificate protectedCertificate && User.IsInRole("Student") &&
            protectedCertificate.Status is "Passed" or "OriginalCheck")
            return Forbid();
        var evidencePath = (record as StudentCertificate)?.EvidencePath;
        RemoveRecord(definition.Key, record);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(evidencePath)) DeleteEvidence(evidencePath);
            return Json(new { success = true, message = "Đã xóa bản ghi." });
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Registry delete failed for {Entity} {Id}", definition.Key, id);
            return Json(new { success = false, message = "Không thể xóa vì bản ghi đang được dữ liệu khác sử dụng." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Evidence(int id, CancellationToken cancellationToken)
    {
        var certificate = await db.StudentCertificates.Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (certificate is null || string.IsNullOrWhiteSpace(certificate.EvidencePath)) return NotFound();
        if (User.IsInRole("Student") && certificate.Student.UserId != User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value)
            return Forbid();
        var path = GetEvidenceFullPath(certificate.EvidencePath);
        if (!System.IO.File.Exists(path)) return NotFound();
        var extension = Path.GetExtension(path).ToLowerInvariant();
        var contentType = extension == ".pdf" ? "application/pdf" : extension == ".png" ? "image/png" : "image/jpeg";
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return File(stream, contentType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveCertificate(int id, CancellationToken cancellationToken)
    {
        var certificate = await db.StudentCertificates
            .Include(item => item.Student).ThenInclude(item => item.Major)
            .Include(item => item.CertificateType)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (certificate is null) return NotFound();
        var rule = await db.GraduationRules.AsNoTracking()
            .SingleOrDefaultAsync(item => item.MajorId == certificate.Student.MajorId && item.Cohort == certificate.Student.Cohort && item.CertificateTypeId == certificate.CertificateTypeId, cancellationToken);
        if (rule is null) return Json(new { success = false, message = "Chưa cấu hình quy chế cho ngành, khóa và chứng chỉ này." });
        if (certificate.ExpiresOn.HasValue && certificate.ExpiresOn.Value < DateOnly.FromDateTime(DateTime.UtcNow))
            return Json(new { success = false, message = "Chứng chỉ đã hết hạn." });
        if (certificate.IssuedOn.AddMonths(rule.ValidityMonths) < DateOnly.FromDateTime(DateTime.UtcNow))
            return Json(new { success = false, message = $"Chứng chỉ đã quá thời hạn hiệu lực {rule.ValidityMonths} tháng theo quy chế." });
        if (rule.MinimumScore.HasValue && certificate.Score < rule.MinimumScore.Value)
            return Json(new { success = false, message = $"Điểm {certificate.Score} chưa đạt mức chuẩn {rule.MinimumScore.Value}." });
        if (rule.MinimumComponentScore.HasValue && new[] { certificate.ListeningScore, certificate.SpeakingScore, certificate.ReadingScore, certificate.WritingScore }
                .Where(score => score.HasValue)
                .Any(score => score!.Value < rule.MinimumComponentScore.Value))
            return Json(new { success = false, message = $"Có điểm thành phần thấp hơn mức tối thiểu {rule.MinimumComponentScore.Value}." });
        if (!string.IsNullOrEmpty(certificate.CertificateNumber) && await db.StudentCertificates.AnyAsync(other => other.Id != id && other.CertificateNumber == certificate.CertificateNumber, cancellationToken))
            return Json(new { success = false, message = "Số hiệu chứng chỉ đã tồn tại." });
        if (certificate.Status == "Passed")
            return Json(new { success = false, message = "Hồ sơ này đã được duyệt trước đó." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        certificate.Status = "Passed";
        certificate.RejectionReason = null;
        certificate.ReviewedAt = DateTimeOffset.UtcNow;
        certificate.ReviewedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        await auditLog.RecordAsync("CertificateApproved", nameof(StudentCertificate), certificate.Id.ToString(CultureInfo.InvariantCulture), new { certificate.CertificateNumber, certificate.Score }, certificate.ReviewedByUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var emailSent = await SendCertificateNotificationAsync(certificate.Student.Email, "Chứng chỉ ngoại ngữ đã được duyệt", $"Chứng chỉ {certificate.CertificateType.Name} đã được công nhận là đạt chuẩn đầu ra.", cancellationToken);
        return Json(new { success = true, message = emailSent ? "Đã phê duyệt và gửi email thông báo." : "Đã phê duyệt; email thông báo chưa gửi được." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectCertificate(int id, string reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return Json(new { success = false, message = "Cần nhập lý do từ chối." });
        if (reason.Trim().Length > 1000)
            return Json(new { success = false, message = "Lý do từ chối tối đa 1.000 ký tự." });
        var certificate = await db.StudentCertificates.Include(item => item.Student).Include(item => item.CertificateType)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (certificate is null) return NotFound();
        if (certificate.Status == "Passed")
            return Json(new { success = false, message = "Không thể từ chối hồ sơ đã được duyệt." });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        certificate.Status = "Rejected";
        certificate.RejectionReason = reason.Trim();
        certificate.ReviewedAt = DateTimeOffset.UtcNow;
        certificate.ReviewedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        await auditLog.RecordAsync("CertificateRejected", nameof(StudentCertificate), certificate.Id.ToString(CultureInfo.InvariantCulture), new { certificate.CertificateNumber, Reason = certificate.RejectionReason }, certificate.ReviewedByUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var emailSent = await SendCertificateNotificationAsync(certificate.Student.Email, "Hồ sơ chứng chỉ cần cập nhật", $"Chứng chỉ {certificate.CertificateType.Name} chưa được chấp nhận. Lý do: {certificate.RejectionReason}", cancellationToken);
        return Json(new { success = true, message = emailSent ? "Đã từ chối và gửi phản hồi cho sinh viên." : "Đã từ chối; email thông báo chưa gửi được." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestOriginal(int id, CancellationToken cancellationToken)
    {
        var certificate = await db.StudentCertificates.FindAsync([id], cancellationToken);
        if (certificate is null) return NotFound();
        if (certificate.Status == "Passed")
            return Json(new { success = false, message = "Hồ sơ đã được công nhận." });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        certificate.Status = "OriginalCheck";
        certificate.ReviewedAt = DateTimeOffset.UtcNow;
        certificate.ReviewedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        await auditLog.RecordAsync("CertificateOriginalCheckRequested", nameof(StudentCertificate), certificate.Id.ToString(CultureInfo.InvariantCulture), new { certificate.CertificateNumber }, certificate.ReviewedByUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Json(new { success = true, message = "Đã chuyển hồ sơ sang trạng thái hậu kiểm bản gốc." });
    }

    [HttpGet]
    public IActionResult Template(string entity)
    {
        if (!string.Equals(entity, "students", StringComparison.OrdinalIgnoreCase)) return NotFound();
        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var sheet = workbook.Worksheets.Add("Students");
        var headers = new[] { "StudentNumber", "FullName", "Email", "MajorCode", "Cohort", "ClassName", "StudyYear" };
        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
            sheet.Cell(1, index + 1).Style.Font.Bold = true;
        }
        sheet.Cell(2, 1).Value = "2121050001";
        sheet.Cell(2, 2).Value = "Nguyễn Văn A";
        sheet.Cell(2, 3).Value = "student@example.edu.vn";
        sheet.Cell(2, 4).Value = "CT";
        sheet.Cell(2, 5).Value = "K67";
        sheet.Cell(2, 6).Value = "DCCTCT67_01";
        sheet.Cell(2, 7).Value = 3;
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Mau-import-sinh-vien.xlsx");
    }

    private async Task<bool> SendCertificateNotificationAsync(string? email, string subject, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            await emailSender.SendEmailAsync(email, subject, $"<p>{System.Net.WebUtility.HtmlEncode(message)}</p>");
            return true;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed sending certificate status email to {Email}", email);
            return false;
        }
    }

    private async Task<RegistryPageViewModel> BuildPageAsync(EntityDefinition definition, string? query, CancellationToken cancellationToken)
    {
        var records = await LoadAllAsync(definition.Key, cancellationToken);
        var rows = records.Select(record => BuildRow(definition, record))
            .Where(row => string.IsNullOrWhiteSpace(query) || string.Join(" ", row.Values).Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .ToArray();
        return new RegistryPageViewModel
        {
            Entity = definition.Key,
            Title = definition.Title,
            Description = definition.Description,
            Columns = definition.Columns.Select(column => new RegistryColumn(ColumnTitle(definition.Key, column), column)).ToArray(),
            Rows = rows,
            TableUrl = Url.Action(nameof(Table), new { entity = definition.Key })!,
            FormUrl = Url.Action(nameof(Form), new { entity = definition.Key })!,
            TemplateUrl = Url.Action(nameof(ImportsController.Template), "Imports", new { entity = definition.Key })!,
            CanImport = definition.CanImport
        };
    }

    private async Task<RegistryFormViewModel> BuildFormAsync(EntityDefinition definition, object? record, bool readOnly, CancellationToken cancellationToken)
    {
        var fields = new List<RegistryField>();
        foreach (var field in definition.Fields)
        {
            if (field.Name == "EvidenceFile") { fields.Add(new(field.Name, field.Label, field.Type, null, field.Required, Hint: field.Hint)); continue; }
            var value = record is null ? DefaultValue(definition.Key, field.Name) : GetValue(record, field.Name);
            var options = await GetOptionsAsync(definition.Key, field.Name, cancellationToken);
            fields.Add(new(field.Name, field.Label, field.Type, value, field.Required, options, field.Hint));
        }
        return new RegistryFormViewModel
        {
            Entity = definition.Key,
            Id = record is null ? null : GetValue(record, "Id"),
            Title = readOnly ? $"Chi tiết · {definition.Title}" : record is null ? $"Tạo mới · {definition.Title}" : $"Cập nhật · {definition.Title}",
            Fields = fields,
            ReadOnly = readOnly,
            Errors = ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage).Where(error => !string.IsNullOrWhiteSpace(error)).ToArray()
        };
    }

    private async Task<IReadOnlyList<RegistryOption>?> GetOptionsAsync(string entity, string field, CancellationToken cancellationToken)
    {
        if (field == "FacultyId")
            return await db.Faculties.AsNoTracking().OrderBy(item => item.Name).Select(item => new RegistryOption(item.Id.ToString(), item.Name)).ToListAsync(cancellationToken);
        if (field == "MajorId")
            return await db.Majors.AsNoTracking().OrderBy(item => item.Name).Select(item => new RegistryOption(item.Id.ToString(), item.Name)).ToListAsync(cancellationToken);
        if (field == "CertificateTypeId")
            return await db.CertificateTypes.AsNoTracking().OrderBy(item => item.Name).Select(item => new RegistryOption(item.Id.ToString(), item.Name)).ToListAsync(cancellationToken);
        if (field == "StudentId")
        {
            var students = db.Students.AsNoTracking().AsQueryable();
            if (User.IsInRole("Student"))
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                students = students.Where(item => item.UserId == userId);
            }
            return await students.OrderBy(item => item.StudentNumber).Select(item => new RegistryOption(item.Id.ToString(), item.StudentNumber + " · " + item.FullName)).ToListAsync(cancellationToken);
        }
        if (field == "Status" && entity == "certificates")
            return [new("Pending", "Chờ duyệt"), new("Passed", "Đã đạt CĐR"), new("Rejected", "Từ chối"), new("OriginalCheck", "Cần hậu kiểm bản gốc")];
        if (field == "Status" && entity == "exams")
            return [new("Scheduled", "Đã lên lịch"), new("Open", "Đang đăng ký"), new("Completed", "Đã hoàn thành"), new("Cancelled", "Đã hủy")];
        return null;
    }

    private async Task<List<object>> LoadAllAsync(string entity, CancellationToken cancellationToken) => entity switch
    {
        "faculties" => (await db.Faculties.AsNoTracking().OrderBy(item => item.Code).ToListAsync(cancellationToken)).Cast<object>().ToList(),
        "majors" => (await db.Majors.AsNoTracking().Include(item => item.Faculty).OrderBy(item => item.Code).ToListAsync(cancellationToken)).Cast<object>().ToList(),
        "certificatetypes" => (await db.CertificateTypes.AsNoTracking().OrderBy(item => item.Code).ToListAsync(cancellationToken)).Cast<object>().ToList(),
        "graduationrules" => (await db.GraduationRules.AsNoTracking().Include(item => item.Major).Include(item => item.CertificateType).OrderBy(item => item.Cohort).ToListAsync(cancellationToken)).Cast<object>().ToList(),
        "students" => (await LoadStudentsAsync(cancellationToken)).Cast<object>().ToList(),
        "certificates" => (await LoadCertificatesAsync(cancellationToken)).Cast<object>().ToList(),
        "exams" => (await db.InternalExams.AsNoTracking().Include(item => item.Major).OrderByDescending(item => item.ScheduledAt).ToListAsync(cancellationToken)).Cast<object>().ToList(),
        _ => []
    };

    private async Task<List<StudentCertificate>> LoadCertificatesAsync(CancellationToken cancellationToken)
    {
        var query = db.StudentCertificates.AsNoTracking().Include(item => item.Student).Include(item => item.CertificateType).AsQueryable();
        if (User.IsInRole("Student"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            query = query.Where(item => item.Student.UserId == userId);
        }
        return await query.OrderByDescending(item => item.SubmittedAt).ToListAsync(cancellationToken);
    }

    private async Task<object?> FindAsync(string entity, int id, CancellationToken cancellationToken) => entity switch
    {
        "faculties" => await db.Faculties.FindAsync([id], cancellationToken),
        "majors" => await db.Majors.FindAsync([id], cancellationToken),
        "certificatetypes" => await db.CertificateTypes.FindAsync([id], cancellationToken),
        "graduationrules" => await db.GraduationRules.FindAsync([id], cancellationToken),
        "students" => await db.Students.FindAsync([id], cancellationToken),
        "certificates" => await db.StudentCertificates.FindAsync([id], cancellationToken),
        "exams" => await db.InternalExams.FindAsync([id], cancellationToken),
        _ => null
    };

    private static RegistryRow BuildRow(EntityDefinition definition, object record)
    {
        var cells = definition.Columns.Select(column => definition.Key switch
        {
            "majors" when column == "FacultyId" => ((Major)record).Faculty?.Name ?? "—",
            "graduationrules" when column == "MajorId" => ((GraduationRule)record).Major?.Name ?? "—",
            "graduationrules" when column == "CertificateTypeId" => ((GraduationRule)record).CertificateType?.Name ?? "—",
            "students" when column == "MajorId" => ((Student)record).Major?.Name ?? "—",
            "certificates" when column == "StudentId" => $"{((StudentCertificate)record).Student?.StudentNumber} · {((StudentCertificate)record).Student?.FullName}",
            "certificates" when column == "CertificateTypeId" => ((StudentCertificate)record).CertificateType?.Name ?? "—",
            "certificates" when column == "Status" => ((StudentCertificate)record).Status switch
            {
                "Pending" => "Chờ duyệt",
                "Passed" => "Đã đạt CĐR",
                "Rejected" => "Từ chối",
                "OriginalCheck" => "Cần hậu kiểm bản gốc",
                _ => ((StudentCertificate)record).Status
            },
            "exams" when column == "MajorId" => ((InternalExam)record).Major?.Name ?? "Tất cả ngành",
            _ => GetValue(record, column) ?? "—"
        }).ToArray();
        return new RegistryRow(GetValue(record, "Id") ?? "", cells);
    }

    private static string ColumnTitle(string entity, string column) => (entity, column) switch
    {
        (_, "Code") => "Mã",
        (_, "Name") => "Tên",
        (_, "FacultyId") => "Khoa",
        ("graduationrules", "MajorId") => "Ngành",
        ("graduationrules", "CertificateTypeId") => "Loại chứng chỉ",
        ("graduationrules", "MinimumScore") => "Điểm tối thiểu",
        ("graduationrules", "MinimumComponentScore") => "Điểm thành phần",
        ("graduationrules", "ValidityMonths") => "Hiệu lực (tháng)",
        ("students", "StudentNumber") => "MSSV",
        ("students", "FullName") => "Họ tên",
        ("students", "MajorId") => "Ngành",
        ("students", "Cohort") => "Khóa",
        ("students", "ClassName") => "Lớp",
        ("students", "StudyYear") => "Năm học",
        ("certificates", "StudentId") => "Sinh viên",
        ("certificates", "CertificateTypeId") => "Loại chứng chỉ",
        ("certificates", "CertificateNumber") => "Số hiệu",
        ("certificates", "Score") => "Điểm",
        ("certificates", "IssuedOn") => "Ngày thi",
        ("certificates", "ExpiresOn") => "Ngày hết hạn",
        ("certificates", "Status") => "Trạng thái",
        ("exams", "ScheduledAt") => "Thời gian",
        ("exams", "MajorId") => "Ngành",
        ("exams", "Capacity") => "Sức chứa",
        ("exams", "Status") => "Trạng thái",
        _ => column
    };

    private static string? GetValue(object record, string name)
    {
        var property = record.GetType().GetProperty(name);
        var value = property?.GetValue(record);
        return value switch
        {
            null => null,
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
            DateTimeOffset offset => offset.ToString("O", CultureInfo.InvariantCulture),
            bool boolean => boolean ? "true" : "false",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture)
        };
    }

    private static object CreateRecord(EntityDefinition definition) => Activator.CreateInstance(definition.Type) ?? throw new InvalidOperationException("Entity could not be instantiated.");

    private void AddRecord(string entity, object record)
    {
        switch (entity)
        {
            case "faculties": db.Faculties.Add((Faculty)record); break;
            case "majors": db.Majors.Add((Major)record); break;
            case "certificatetypes": db.CertificateTypes.Add((CertificateType)record); break;
            case "graduationrules": db.GraduationRules.Add((GraduationRule)record); break;
            case "students": db.Students.Add((Student)record); break;
            case "certificates": db.StudentCertificates.Add((StudentCertificate)record); break;
            case "exams": db.InternalExams.Add((InternalExam)record); break;
        }
    }

    private void RemoveRecord(string entity, object record)
    {
        switch (entity)
        {
            case "faculties": db.Faculties.Remove((Faculty)record); break;
            case "majors": db.Majors.Remove((Major)record); break;
            case "certificatetypes": db.CertificateTypes.Remove((CertificateType)record); break;
            case "graduationrules": db.GraduationRules.Remove((GraduationRule)record); break;
            case "students": db.Students.Remove((Student)record); break;
            case "certificates": db.StudentCertificates.Remove((StudentCertificate)record); break;
            case "exams": db.InternalExams.Remove((InternalExam)record); break;
        }
    }

    private async Task ValidateForeignKeysAsync(object entity, CancellationToken cancellationToken)
    {
        switch (entity)
        {
            case Major item when !await db.Faculties.AnyAsync(x => x.Id == item.FacultyId, cancellationToken):
                ModelState.AddModelError(nameof(item.FacultyId), "Khoa không tồn tại.");
                break;
            case GraduationRule item:
                if (!await db.Majors.AnyAsync(x => x.Id == item.MajorId, cancellationToken)) ModelState.AddModelError(nameof(item.MajorId), "Ngành không tồn tại.");
                if (!await db.CertificateTypes.AnyAsync(x => x.Id == item.CertificateTypeId, cancellationToken)) ModelState.AddModelError(nameof(item.CertificateTypeId), "Loại chứng chỉ không tồn tại.");
                break;
            case Student item when !await db.Majors.AnyAsync(x => x.Id == item.MajorId, cancellationToken):
                ModelState.AddModelError(nameof(item.MajorId), "Ngành không tồn tại.");
                break;
            case StudentCertificate item:
                if (!await db.Students.AnyAsync(x => x.Id == item.StudentId, cancellationToken)) ModelState.AddModelError(nameof(item.StudentId), "Sinh viên không tồn tại.");
                if (!await db.CertificateTypes.AnyAsync(x => x.Id == item.CertificateTypeId, cancellationToken)) ModelState.AddModelError(nameof(item.CertificateTypeId), "Loại chứng chỉ không tồn tại.");
                break;
            case InternalExam item when item.MajorId.HasValue && !await db.Majors.AnyAsync(x => x.Id == item.MajorId, cancellationToken):
                ModelState.AddModelError(nameof(item.MajorId), "Ngành không tồn tại.");
                break;
        }
    }

    private void ValidateEntity(object entity)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true);
        foreach (var result in results)
            foreach (var memberName in result.MemberNames.DefaultIfEmpty(string.Empty))
                ModelState.AddModelError(memberName, result.ErrorMessage ?? "Giá trị không hợp lệ.");
    }

    private static bool TrySetValue(object record, string propertyName, string value, out string? error)
    {
        error = null;
        var property = record.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (property is null || !property.CanWrite || propertyName == "Id")
        {
            error = "Trường dữ liệu không hợp lệ.";
            return false;
        }
        var target = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (string.IsNullOrWhiteSpace(value) && Nullable.GetUnderlyingType(property.PropertyType) is not null)
        {
            property.SetValue(record, null);
            return true;
        }
        try
        {
            object converted = target == typeof(string) ? value.Trim()
                : target == typeof(int) ? int.Parse(value, CultureInfo.InvariantCulture)
                : target == typeof(decimal) ? decimal.Parse(value, CultureInfo.InvariantCulture)
                : target == typeof(bool) ? bool.Parse(value)
                : target == typeof(DateOnly) ? DateOnly.Parse(value, CultureInfo.InvariantCulture)
                : target == typeof(DateTime) ? DateTime.Parse(value, CultureInfo.InvariantCulture)
                : throw new FormatException("Kiểu dữ liệu không được hỗ trợ.");
            property.SetValue(record, converted);
            return true;
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            error = "Giá trị không đúng định dạng.";
            return false;
        }
    }

    private static string? DefaultValue(string entity, string field) => (entity, field) switch
    {
        ("students", "Cohort") => "K67",
        ("students", "StudyYear") => "1",
        ("graduationrules", "ValidityMonths") => "24",
        ("certificates", "Status") => "Pending",
        ("certificates", "IssuedOn") => DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ("exams", "ScheduledAt") => DateTime.Now.AddDays(7).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
        ("exams", "Capacity") => "100",
        ("exams", "Status") => "Scheduled",
        _ => null
    };

    private static EntityDefinition? GetDefinition(string entity) => Definitions.TryGetValue(entity ?? "", out var definition) ? definition : null;

    private static async Task<(bool IsValid, string? Error)> TryValidateEvidenceAsync(IFormFile file, CancellationToken cancellationToken)
    {
        string? error = null;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length <= 0 || file.Length > 10 * 1024 * 1024)
        {
            error = "Tệp bắt buộc và dung lượng tối đa là 10MB.";
            return (false, error);
        }
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".pdf"))
        {
            error = "Chỉ chấp nhận ảnh JPG, PNG hoặc tệp PDF.";
            return (false, error);
        }
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header, cancellationToken);
        var validSignature = extension switch
        {
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".pdf" => read >= 5 && header[0] == '%' && header[1] == 'P' && header[2] == 'D' && header[3] == 'F' && header[4] == '-',
            _ => false
        };
        return validSignature ? (true, null) : (false, "Nội dung tệp không khớp với phần mở rộng đã chọn.");
    }

    private async Task<string> SaveEvidenceAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "CertificateEvidence");
        Directory.CreateDirectory(folder);
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, safeName);
        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);
        return safeName;
    }

    private void DeleteEvidence(string path)
    {
        var fullPath = GetEvidenceFullPath(path);
        var uploadRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "CertificateEvidence")) + Path.DirectorySeparatorChar;
        if (fullPath.StartsWith(uploadRoot, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }

    private string GetEvidenceFullPath(string fileName)
    {
        var root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "CertificateEvidence"));
        var fullPath = Path.GetFullPath(Path.Combine(root, fileName));
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The stored evidence path is invalid.");
        return fullPath;
    }

    private Task<int?> GetCurrentStudentIdAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return db.Students.Where(student => student.UserId == userId).Select(student => (int?)student.Id).SingleOrDefaultAsync(cancellationToken);
    }
}
