using System.Globalization;
using ClosedXML.Excel;
using BaiThi.Data;
using BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Services;

public sealed class BusinessEntityExcelImportHandler(string importKey) : IExcelImportHandler
{
    private sealed record Schema(string[] Headers, string KeyColumn);
    private sealed record WorkbookRecord(IReadOnlyDictionary<string, string> Values, string BusinessKey, bool Duplicate);

    private static readonly IReadOnlyDictionary<string, Schema> Schemas = new Dictionary<string, Schema>(StringComparer.OrdinalIgnoreCase)
    {
        ["faculties"] = new(["Code", "Name"], "Code"),
        ["majors"] = new(["Code", "Name", "FacultyCode"], "Code"),
        ["certificatetypes"] = new(["Code", "Name"], "Code"),
        ["graduationrules"] = new(["MajorCode", "Cohort", "CertificateTypeCode", "IsRequired", "MinimumScore", "MinimumComponentScore", "ValidityMonths"], "MajorCode"),
        ["certificates"] = new(["StudentNumber", "CertificateTypeCode", "CertificateNumber", "IssuedOn", "ExpiresOn", "Score", "ListeningScore", "SpeakingScore", "ReadingScore", "WritingScore", "Issuer"], "CertificateNumber"),
        ["exams"] = new(["Code", "Name", "ScheduledAt", "MajorCode", "Capacity", "Status"], "Code")
    };

    private const int MaxRows = 5000;
    public string ImportKey => importKey;
    public IReadOnlyList<string> TemplateHeaders => Schemas.TryGetValue(importKey, out var schema) ? schema.Headers : [];

    public async Task<ExcelImportData> ParseAndValidateAsync(ApplicationDbContext db, Stream workbook, CancellationToken cancellationToken)
    {
        if (!Schemas.TryGetValue(importKey, out var schema)) throw new InvalidDataException("This import type is not enabled.");
        using var excel = new XLWorkbook(workbook);
        var sheet = excel.Worksheets.FirstOrDefault() ?? throw new InvalidDataException("The workbook has no worksheet.");
        var header = sheet.FirstRowUsed() ?? throw new InvalidDataException("The worksheet is empty.");
        var columns = header.CellsUsed().ToDictionary(cell => cell.GetString().Trim(), cell => cell.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
        var missing = schema.Headers.Where(name => !columns.ContainsKey(name)).ToArray();
        if (missing.Length > 0) throw new InvalidDataException($"Thiếu cột bắt buộc: {string.Join(", ", missing)}.");
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? header.RowNumber();
        if (lastRow - header.RowNumber() > MaxRows) throw new InvalidDataException($"Tối đa {MaxRows} dòng dữ liệu mỗi lần import.");

        var existingKeys = await GetExistingKeysAsync(db, cancellationToken);
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var records = new List<object>();
        var rows = new List<ExcelImportRowResult>();
        for (var index = header.RowNumber() + 1; index <= lastRow; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var values = schema.Headers.ToDictionary(name => name, name => sheet.Row(index).Cell(columns[name]).GetFormattedString().Trim(), StringComparer.OrdinalIgnoreCase);
            if (values.Values.All(string.IsNullOrWhiteSpace)) continue;
            var errors = await ValidateRowAsync(db, values, cancellationToken);
            var key = importKey.Equals("graduationrules", StringComparison.OrdinalIgnoreCase)
                ? $"{values["MajorCode"]}|{values["Cohort"]}|{values["CertificateTypeCode"]}"
                : values[schema.KeyColumn];
            if (string.IsNullOrWhiteSpace(key)) errors.Add($"Cột khóa nghiệp vụ {schema.KeyColumn} không được để trống.");
            else if (!seenKeys.Add(key)) errors.Add($"Khóa nghiệp vụ '{key}' bị trùng trong file.");
            var duplicate = !string.IsNullOrWhiteSpace(key) && existingKeys.Contains(key);
            if (errors.Count == 0)
                records.Add(new WorkbookRecord(values, key, duplicate));
            rows.Add(new ExcelImportRowResult(index, schema.Headers.Select(name => values[name]).ToArray(), errors.Count == 0 ? null : string.Join(" ", errors), duplicate));
        }
        return new ExcelImportData(records, rows, []);
    }

    public async Task<ExcelImportResult> ApplyAsync(ApplicationDbContext db, IReadOnlyList<object> records, ExcelImportMode mode, CancellationToken cancellationToken)
    {
        var added = 0;
        var updated = 0;
        var skipped = 0;
        foreach (var import in records.Cast<WorkbookRecord>())
        {
            var result = await ApplyRowAsync(db, import, mode, cancellationToken);
            added += result.Added;
            updated += result.Updated;
            skipped += result.Skipped;
        }
        return new ExcelImportResult(added, updated, skipped);
    }

    private async Task<HashSet<string>> GetExistingKeysAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        IEnumerable<string> keys = importKey switch
        {
            "faculties" => await db.Faculties.Select(item => item.Code).ToListAsync(cancellationToken),
            "majors" => await db.Majors.Select(item => item.Code).ToListAsync(cancellationToken),
            "certificatetypes" => await db.CertificateTypes.Select(item => item.Code).ToListAsync(cancellationToken),
            "graduationrules" => await db.GraduationRules.Select(item => item.Major.Code + "|" + item.Cohort + "|" + item.CertificateType.Code).ToListAsync(cancellationToken),
            "certificates" => await db.StudentCertificates.Select(item => item.CertificateNumber).ToListAsync(cancellationToken),
            "exams" => await db.InternalExams.Select(item => item.Code).ToListAsync(cancellationToken),
            _ => []
        };
        return keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private async Task<List<string>> ValidateRowAsync(ApplicationDbContext db, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        bool Required(string key)
        {
            var valid = values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value);
            if (!valid) errors.Add($"{key} không được để trống.");
            return valid;
        }
        bool DecimalValue(string key, bool required = false)
        {
            if (!values.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
            {
                if (required) errors.Add($"{key} không được để trống.");
                return !required;
            }
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) || number < 0 || number > 990)
            {
                errors.Add($"{key} phải là số từ 0 đến 990.");
                return false;
            }
            return true;
        }
        bool IntValue(string key, int minimum, int maximum)
        {
            if (!int.TryParse(values.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) || number < minimum || number > maximum)
            {
                errors.Add($"{key} phải là số từ {minimum} đến {maximum}.");
                return false;
            }
            return true;
        }
        bool DateValue(string key, bool required = false)
        {
            if (string.IsNullOrWhiteSpace(values.GetValueOrDefault(key)))
            {
                if (required) errors.Add($"{key} không được để trống.");
                return !required;
            }
            if (!DateOnly.TryParse(values[key], CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                errors.Add($"{key} phải có định dạng ngày hợp lệ (yyyy-MM-dd).");
                return false;
            }
            return true;
        }

        switch (importKey)
        {
            case "faculties":
            case "certificatetypes":
                Required("Code"); Required("Name");
                break;
            case "majors":
                Required("Code"); Required("Name");
                if (Required("FacultyCode") && !await db.Faculties.AnyAsync(item => item.Code == values["FacultyCode"], cancellationToken))
                    errors.Add($"FacultyCode '{values["FacultyCode"]}' không tồn tại.");
                break;
            case "graduationrules":
                Required("MajorCode"); Required("Cohort"); Required("CertificateTypeCode");
                if (Required("MajorCode") && !await db.Majors.AnyAsync(item => item.Code == values["MajorCode"], cancellationToken))
                    errors.Add($"MajorCode '{values["MajorCode"]}' không tồn tại.");
                if (Required("CertificateTypeCode") && !await db.CertificateTypes.AnyAsync(item => item.Code == values["CertificateTypeCode"], cancellationToken))
                    errors.Add($"CertificateTypeCode '{values["CertificateTypeCode"]}' không tồn tại.");
                DecimalValue("MinimumScore");
                DecimalValue("MinimumComponentScore");
                IntValue("ValidityMonths", 1, 120);
                if (!bool.TryParse(values.GetValueOrDefault("IsRequired"), out _)) errors.Add("IsRequired phải là true hoặc false.");
                break;
            case "certificates":
                Required("StudentNumber"); Required("CertificateTypeCode"); Required("CertificateNumber"); Required("Issuer");
                if (Required("StudentNumber") && !await db.Students.AnyAsync(item => item.StudentNumber == values["StudentNumber"], cancellationToken))
                    errors.Add($"StudentNumber '{values["StudentNumber"]}' không tồn tại.");
                if (Required("CertificateTypeCode") && !await db.CertificateTypes.AnyAsync(item => item.Code == values["CertificateTypeCode"], cancellationToken))
                    errors.Add($"CertificateTypeCode '{values["CertificateTypeCode"]}' không tồn tại.");
                DateValue("IssuedOn", true); DateValue("ExpiresOn");
                DecimalValue("Score", true); DecimalValue("ListeningScore"); DecimalValue("SpeakingScore"); DecimalValue("ReadingScore"); DecimalValue("WritingScore");
                if (DateOnly.TryParse(values.GetValueOrDefault("ExpiresOn"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiration) && expiration < DateOnly.FromDateTime(DateTime.UtcNow))
                    errors.Add("Chứng chỉ đã hết hạn.");
                break;
            case "exams":
                Required("Code"); Required("Name"); Required("ScheduledAt"); Required("Status");
                if (!DateTime.TryParse(values.GetValueOrDefault("ScheduledAt"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out _))
                    errors.Add("ScheduledAt phải là ngày giờ hợp lệ.");
                if (IntValue("Capacity", 1, 5000) && !string.IsNullOrWhiteSpace(values.GetValueOrDefault("MajorCode")) &&
                    !await db.Majors.AnyAsync(item => item.Code == values["MajorCode"], cancellationToken))
                    errors.Add($"MajorCode '{values["MajorCode"]}' không tồn tại.");
                break;
        }
        return errors;
    }

    private async Task<ExcelImportResult> ApplyRowAsync(ApplicationDbContext db, WorkbookRecord row, ExcelImportMode mode, CancellationToken cancellationToken)
    {
        if (row.Duplicate && mode == ExcelImportMode.Append) return new ExcelImportResult(0, 0, 1);
        switch (importKey)
        {
            case "faculties":
            {
                var existing = await db.Faculties.SingleOrDefaultAsync(item => item.Code == row.BusinessKey, cancellationToken);
                if (existing is null) db.Faculties.Add(new Faculty { Code = row.BusinessKey, Name = row.Values["Name"] });
                else existing.Name = row.Values["Name"];
                return existing is null ? new(1, 0, 0) : new(0, 1, 0);
            }
            case "majors":
            {
                var existing = await db.Majors.SingleOrDefaultAsync(item => item.Code == row.BusinessKey, cancellationToken);
                var facultyId = await db.Faculties.Where(item => item.Code == row.Values["FacultyCode"]).Select(item => item.Id).SingleAsync(cancellationToken);
                if (existing is null) db.Majors.Add(new Major { Code = row.BusinessKey, Name = row.Values["Name"], FacultyId = facultyId });
                else { existing.Name = row.Values["Name"]; existing.FacultyId = facultyId; }
                return existing is null ? new(1, 0, 0) : new(0, 1, 0);
            }
            case "certificatetypes":
            {
                var existing = await db.CertificateTypes.SingleOrDefaultAsync(item => item.Code == row.BusinessKey, cancellationToken);
                if (existing is null) db.CertificateTypes.Add(new CertificateType { Code = row.BusinessKey, Name = row.Values["Name"] });
                else existing.Name = row.Values["Name"];
                return existing is null ? new(1, 0, 0) : new(0, 1, 0);
            }
            case "graduationrules":
            {
                var majorId = await db.Majors.Where(item => item.Code == row.Values["MajorCode"]).Select(item => item.Id).SingleAsync(cancellationToken);
                var typeId = await db.CertificateTypes.Where(item => item.Code == row.Values["CertificateTypeCode"]).Select(item => item.Id).SingleAsync(cancellationToken);
                var key = new { majorId, cohort = row.Values["Cohort"], typeId };
                var existing = await db.GraduationRules.SingleOrDefaultAsync(item => item.MajorId == key.majorId && item.Cohort == key.cohort && item.CertificateTypeId == key.typeId, cancellationToken);
                if (existing is null)
                {
                    db.GraduationRules.Add(CreateRule(row.Values, majorId, typeId));
                    return new(1, 0, 0);
                }
                CopyRule(existing, row.Values);
                return new(0, 1, 0);
            }
            case "certificates":
            {
                var existing = await db.StudentCertificates.SingleOrDefaultAsync(item => item.CertificateNumber == row.BusinessKey, cancellationToken);
                var studentId = await db.Students.Where(item => item.StudentNumber == row.Values["StudentNumber"]).Select(item => item.Id).SingleAsync(cancellationToken);
                var typeId = await db.CertificateTypes.Where(item => item.Code == row.Values["CertificateTypeCode"]).Select(item => item.Id).SingleAsync(cancellationToken);
                var certificate = CreateCertificate(row.Values, studentId, typeId);
                if (existing is null)
                {
                    db.StudentCertificates.Add(certificate);
                    return new(1, 0, 0);
                }
                existing.StudentId = certificate.StudentId; existing.CertificateTypeId = certificate.CertificateTypeId;
                existing.IssuedOn = certificate.IssuedOn; existing.ExpiresOn = certificate.ExpiresOn; existing.Score = certificate.Score;
                existing.ListeningScore = certificate.ListeningScore; existing.SpeakingScore = certificate.SpeakingScore;
                existing.ReadingScore = certificate.ReadingScore; existing.WritingScore = certificate.WritingScore;
                existing.Issuer = certificate.Issuer;
                return new(0, 1, 0);
            }
            case "exams":
            {
                var existing = await db.InternalExams.SingleOrDefaultAsync(item => item.Code == row.BusinessKey, cancellationToken);
                int? majorId = string.IsNullOrWhiteSpace(row.Values["MajorCode"]) ? null :
                    await db.Majors.Where(item => item.Code == row.Values["MajorCode"]).Select(item => (int?)item.Id).SingleAsync(cancellationToken);
                if (existing is null) db.InternalExams.Add(CreateExam(row.Values, majorId));
                else
                {
                    existing.Name = row.Values["Name"];
                    existing.ScheduledAt = DateTime.Parse(row.Values["ScheduledAt"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal);
                    existing.MajorId = majorId;
                    existing.Capacity = int.Parse(row.Values["Capacity"], CultureInfo.InvariantCulture);
                    existing.Status = row.Values["Status"];
                }
                return existing is null ? new(1, 0, 0) : new(0, 1, 0);
            }
            default:
                throw new InvalidOperationException($"Import type '{importKey}' is not supported.");
        }
    }

    private static GraduationRule CreateRule(IReadOnlyDictionary<string, string> values, int majorId, int typeId) => new()
    {
        MajorId = majorId,
        CertificateTypeId = typeId,
        Cohort = values["Cohort"],
        IsRequired = bool.Parse(values["IsRequired"]),
        MinimumScore = ParseOptionalDecimal(values["MinimumScore"]),
        MinimumComponentScore = ParseOptionalDecimal(values["MinimumComponentScore"]),
        ValidityMonths = int.Parse(values["ValidityMonths"], CultureInfo.InvariantCulture)
    };

    private static void CopyRule(GraduationRule target, IReadOnlyDictionary<string, string> values)
    {
        target.IsRequired = bool.Parse(values["IsRequired"]);
        target.MinimumScore = ParseOptionalDecimal(values["MinimumScore"]);
        target.MinimumComponentScore = ParseOptionalDecimal(values["MinimumComponentScore"]);
        target.ValidityMonths = int.Parse(values["ValidityMonths"], CultureInfo.InvariantCulture);
    }

    private static StudentCertificate CreateCertificate(IReadOnlyDictionary<string, string> values, int studentId, int typeId) => new()
    {
        StudentId = studentId,
        CertificateTypeId = typeId,
        CertificateNumber = values["CertificateNumber"],
        IssuedOn = DateOnly.Parse(values["IssuedOn"], CultureInfo.InvariantCulture),
        ExpiresOn = ParseOptionalDate(values["ExpiresOn"]),
        Score = decimal.Parse(values["Score"], CultureInfo.InvariantCulture),
        ListeningScore = ParseOptionalDecimal(values["ListeningScore"]),
        SpeakingScore = ParseOptionalDecimal(values["SpeakingScore"]),
        ReadingScore = ParseOptionalDecimal(values["ReadingScore"]),
        WritingScore = ParseOptionalDecimal(values["WritingScore"]),
        Issuer = values["Issuer"],
        Status = "Pending",
        SubmittedAt = DateTimeOffset.UtcNow
    };

    private static InternalExam CreateExam(IReadOnlyDictionary<string, string> values, int? majorId) => new()
    {
        Code = values["Code"],
        Name = values["Name"],
        ScheduledAt = DateTime.Parse(values["ScheduledAt"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal),
        MajorId = majorId,
        Capacity = int.Parse(values["Capacity"], CultureInfo.InvariantCulture),
        Status = values["Status"]
    };

    private static decimal? ParseOptionalDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
    private static DateOnly? ParseOptionalDate(string value) => DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
}
