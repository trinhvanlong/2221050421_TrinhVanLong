using BaiThi.Services;

namespace BaiThi.Models;

public sealed class ImportUploadViewModel
{
    public required string Entity { get; init; }
    public required string Title { get; init; }
}

public sealed class ImportPreviewViewModel
{
    public required string Entity { get; init; }
    public required ExcelImportPreview Preview { get; init; }
}
