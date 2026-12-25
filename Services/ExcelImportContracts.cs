namespace BaiThi.Services;

public enum ExcelImportMode
{
    Append,
    Overwrite
}

public sealed record ExcelImportRowResult(int RowNumber, IReadOnlyList<string> Values, string? Error, bool Duplicate = false);

public sealed record ExcelImportResult(int Added, int Updated, int Skipped);

public sealed record ExcelImportPreview(
    string ImportKey,
    string? PreviewToken,
    IReadOnlyList<ExcelImportRowResult> Rows,
    IReadOnlyList<string> Errors);

public interface IExcelImportHandler
{
    string ImportKey { get; }
    IReadOnlyList<string> TemplateHeaders { get; }

    Task<ExcelImportData> ParseAndValidateAsync(
        Data.ApplicationDbContext db,
        Stream workbook,
        CancellationToken cancellationToken);

    Task<ExcelImportResult> ApplyAsync(
        Data.ApplicationDbContext db,
        IReadOnlyList<object> records,
        ExcelImportMode mode,
        CancellationToken cancellationToken);
}

public sealed record ExcelImportData(
    IReadOnlyList<object> Records,
    IReadOnlyList<ExcelImportRowResult> Rows,
    IReadOnlyList<string> Errors);

public interface IExcelImportService
{
    Task<ExcelImportPreview> PreviewAsync(
        string importKey,
        Stream workbook,
        CancellationToken cancellationToken = default);

    Task<ExcelImportResult> ConfirmAsync(
        string previewToken,
        ExcelImportMode mode,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}
