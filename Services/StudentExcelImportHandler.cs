using System.ComponentModel.DataAnnotations;
using ClosedXML.Excel;
using BaiThi.Data;
using BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Services;

public sealed class StudentExcelImportHandler : IExcelImportHandler
{
    private const int MaxRows = 5000;
    private static readonly string[] RequiredHeaders = ["StudentNumber", "FullName", "Email", "MajorCode"];

    public string ImportKey => "students";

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

            var record = new StudentImportRecord(values[0], values[1], values[2], values[3]);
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
                errors.Add($"Row {rowNumber}: {string.Join(" ", rowErrors)}");
            }
            else
            {
                records.Add(record);
            }

            results.Add(new ExcelImportRowResult(
                rowNumber,
                values,
                rowErrors.Count == 0 ? null : string.Join(" ", rowErrors)));
        }

        return new ExcelImportData(records, results, errors);
    }

    public async Task ApplyAsync(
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

        if (mode == ExcelImportMode.Append && rows.Any(row => existing.ContainsKey(row.StudentNumber)))
        {
            throw new InvalidOperationException("Append cannot add student numbers that already exist.");
        }

        var majors = await db.Majors
            .Where(major => rows.Select(row => row.MajorCode).Contains(major.Code))
            .ToDictionaryAsync(major => major.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.StudentNumber, out var student))
            {
                student.FullName = row.FullName;
                student.Email = row.Email;
                student.MajorId = majors[row.MajorCode].Id;
            }
            else
            {
                db.Students.Add(new Student
                {
                    StudentNumber = row.StudentNumber,
                    FullName = row.FullName,
                    Email = row.Email,
                    MajorId = majors[row.MajorCode].Id
                });
            }
        }
    }

    private sealed record StudentImportRecord(
        [property: Required, StringLength(30)] string StudentNumber,
        [property: Required, StringLength(160)] string FullName,
        [property: EmailAddress, StringLength(256)] string Email,
        [property: Required, StringLength(20)] string MajorCode);
}
