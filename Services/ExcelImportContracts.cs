namespace BaiThi.Services;

public enum ExcelImportMode
{
    Append,
    Overwrite
}

public sealed record ExcelImportRowResult(int RowNumber, IReadOnlyList<string> Values, string? Error);

public sealed record ExcelImportPreview(
    string ImportKey,
    string? PreviewToken,
    IReadOnlyList<ExcelImportRowResult> Rows,
    IReadOnlyList<string> Errors);

public interface IExcelImportHandler
{
    string ImportKey { get; }

    Task<ExcelImportData> ParseAndValidateAsync(
        Data.ApplicationDbContext db,
        Stream workbook,
        CancellationToken cancellationToken);

    Task ApplyAsync(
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

    Task ConfirmAsync(
        string previewToken,
        ExcelImportMode mode,
        CancellationToken cancellationToken = default);
}
