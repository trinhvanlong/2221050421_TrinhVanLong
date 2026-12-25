using System.ComponentModel.DataAnnotations;
using ClosedXML.Excel;
using BaiThi.Data;
using BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Services;

public sealed class StudentExcelImportHandler : IExcelImportHandler
{
    private const int MaxRows = 5000;
    private static readonly string[] RequiredHeaders = ["StudentNumber", "FullName", "Email", "MajorCode", "Cohort", "ClassName", "StudyYear"];

    public string ImportKey => "students";
    public IReadOnlyList<string> TemplateHeaders => RequiredHeaders;

    public async Task<ExcelImportData> ParseAndValidateAsync(
        ApplicationDbContext db,
        Stream workbook,
        CancellationToken cancellationToken)
    {
        using var excel = new XLWorkbook(workbook);
        var sheet = excel.Worksheets.FirstOrDefault()
            ?? throw new InvalidDataException("The workbook has no worksheet.");
        var headerRow = sheet.FirstRowUsed()
            ?? throw new InvalidDataException("The worksheet is empty.");
        var columns = headerRow.CellsUsed()
            .ToDictionary(cell => cell.GetString().Trim(), cell => cell.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
        var missing = RequiredHeaders.Where(header => !columns.ContainsKey(header)).ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidDataException($"Missing required columns: {string.Join(", ", missing)}.");
        }

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow.RowNumber();
        if (lastRow - headerRow.RowNumber() > MaxRows)
        {
            throw new InvalidDataException($"A maximum of {MaxRows} student rows is allowed.");
        }

        var majors = await db.Majors.AsNoTracking()
            .ToDictionaryAsync(major => major.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var existingStudentNumbers = await db.Students.AsNoTracking()
            .Select(student => student.StudentNumber)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);
        var records = new List<object>();
        var results = new List<ExcelImportRowResult>();
        var errors = new List<string>();
        var seenStudentNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var rowNumber = headerRow.RowNumber() + 1; rowNumber <= lastRow; rowNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = sheet.Row(rowNumber);
            var values = RequiredHeaders
                .Select(header => row.Cell(columns[header]).GetString().Trim())
                .ToArray();
            if (values.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            var record = StudentImportRecord.FromValues(values);
            var rowErrors = new List<string>();
            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(record, new ValidationContext(record), validationResults, validateAllProperties: true))
            {
                rowErrors.AddRange(validationResults.Select(result => result.ErrorMessage ?? "Invalid value."));
            }
            if (!seenStudentNumbers.Add(record.StudentNumber))
            {
                rowErrors.Add("Student number is duplicated in this workbook.");
            }
            if (!majors.ContainsKey(record.MajorCode))
            {
                rowErrors.Add($"Major code '{record.MajorCode}' does not exist.");
            }

            if (rowErrors.Count > 0)
            {
                results.Add(new ExcelImportRowResult(rowNumber, values, string.Join(" ", rowErrors)));
                continue;
            }
            records.Add(record);
            results.Add(new ExcelImportRowResult(rowNumber, values, null, existingStudentNumbers.Contains(record.StudentNumber)));
        }

        return new ExcelImportData(records, results, errors);
    }

    public async Task<ExcelImportResult> ApplyAsync(
        ApplicationDbContext db,
        IReadOnlyList<object> records,
        ExcelImportMode mode,
        CancellationToken cancellationToken)
    {
        var rows = records.Cast<StudentImportRecord>().ToArray();
        var studentNumbers = rows.Select(row => row.StudentNumber).ToArray();
        var existing = await db.Students
            .Where(student => studentNumbers.Contains(student.StudentNumber))
            .ToDictionaryAsync(student => student.StudentNumber, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var majors = await db.Majors
            .Where(major => rows.Select(row => row.MajorCode).Contains(major.Code))
            .ToDictionaryAsync(major => major.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var added = 0;
        var updated = 0;
        var skipped = 0;
        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.StudentNumber, out var student))
            {
                if (mode == ExcelImportMode.Append)
                {
                    skipped++;
                    continue;
                }
                student.FullName = row.FullName;
                student.Email = row.Email;
                student.MajorId = majors[row.MajorCode].Id;
                student.Cohort = row.Cohort;
                student.ClassName = row.ClassName;
                student.StudyYear = row.StudyYear;
                updated++;
            }
            else
            {
                db.Students.Add(new Student
                {
                    StudentNumber = row.StudentNumber,
                    FullName = row.FullName,
                    Email = row.Email,
                    MajorId = majors[row.MajorCode].Id,
                    Cohort = row.Cohort,
                    ClassName = row.ClassName,
                    StudyYear = row.StudyYear
                });
                added++;
            }
        }
        return new ExcelImportResult(added, updated, skipped);
    }

    private sealed record StudentImportRecord(
        [property: Required, StringLength(30)] string StudentNumber,
        [property: Required, StringLength(160)] string FullName,
        [property: EmailAddress, StringLength(256)] string Email,
        [property: Required, StringLength(20)] string MajorCode,
        [property: Required, StringLength(20)] string Cohort,
        [property: Required, StringLength(40)] string ClassName,
        [property: Range(1, 8)] int StudyYear)
    {
        public static StudentImportRecord FromValues(string[] values)
        {
            if (!int.TryParse(values[6], out var studyYear))
            {
                studyYear = 0;
            }
            return new StudentImportRecord(values[0], values[1], values[2], values[3], values[4], values[5], studyYear);
        }
    }
}
