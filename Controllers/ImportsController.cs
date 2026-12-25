using ClosedXML.Excel;
using BaiThi.Models;
using BaiThi.Security;
using BaiThi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BaiThi.Controllers;

[DynamicAuthorize]
public sealed class ImportsController(
    IExcelImportService importService,
    IEnumerable<IExcelImportHandler> handlers,
    ILogger<ImportsController> logger) : Controller
{
    [HttpGet]
    public IActionResult Upload(string entity)
    {
        var handler = handlers.FirstOrDefault(item => item.ImportKey.Equals(entity, StringComparison.OrdinalIgnoreCase));
        if (handler is null) return NotFound();
        return PartialView("_ImportUpload", new ImportUploadViewModel { Entity = handler.ImportKey, Title = TitleFor(handler.ImportKey) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Preview(string entity, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { success = false, message = "Vui lòng chọn tệp Excel." });
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "Chỉ hỗ trợ workbook .xlsx." });
        var handler = handlers.FirstOrDefault(item => item.ImportKey.Equals(entity, StringComparison.OrdinalIgnoreCase));
        if (handler is null) return NotFound();

        try
        {
            await using var stream = file.OpenReadStream();
            var preview = await importService.PreviewAsync(handler.ImportKey, stream, cancellationToken);
            return PartialView("_ImportPreview", new ImportPreviewViewModel { Entity = handler.ImportKey, Preview = preview });
        }
        catch (InvalidDataException exception)
        {
            logger.LogInformation(exception, "Excel import preview rejected for {ImportKey}", handler.ImportKey);
            return BadRequest(new { success = false, message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            logger.LogInformation(exception, "Excel import preview failed for {ImportKey}", handler.ImportKey);
            return BadRequest(new { success = false, message = exception.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string entity, string previewToken, ExcelImportMode mode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(previewToken))
            return BadRequest(new { success = false, message = "Bản xem trước đã hết hạn. Vui lòng tải lại workbook." });
        if (!Enum.IsDefined(mode))
            return BadRequest(new { success = false, message = "Chế độ import không hợp lệ." });

        try
        {
            var result = await importService.ConfirmAsync(
                previewToken,
                mode,
                User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                cancellationToken);
            return Json(new
            {
                success = true,
                message = $"Import hoàn tất: thêm {result.Added}, cập nhật {result.Updated}, bỏ qua {result.Skipped}.",
                added = result.Added,
                updated = result.Updated,
                skipped = result.Skipped
            });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { success = false, message = exception.Message });
        }
    }

    [HttpGet]
    public IActionResult Template(string entity)
    {
        var handler = handlers.FirstOrDefault(item => item.ImportKey.Equals(entity, StringComparison.OrdinalIgnoreCase));
        if (handler is null) return NotFound();
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(handler.ImportKey);
        for (var index = 0; index < handler.TemplateHeaders.Count; index++)
        {
            worksheet.Cell(1, index + 1).Value = handler.TemplateHeaders[index];
            worksheet.Cell(1, index + 1).Style.Font.Bold = true;
            worksheet.Cell(1, index + 1).Style.Fill.BackgroundColor = XLColor.LightBlue;
        }
        AddExampleRow(worksheet, handler.ImportKey);
        worksheet.SheetView.FreezeRows(1);
        worksheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Template-{handler.ImportKey}.xlsx");
    }

    private static void AddExampleRow(IXLWorksheet sheet, string key)
    {
        var examples = key switch
        {
            "students" => new[] { "2121050001", "Nguyễn Văn A", "student@example.edu.vn", "CT", "K67", "DCCTCT67_01", "3" },
            "faculties" => new[] { "CNTT", "Công nghệ thông tin" },
            "majors" => new[] { "CT", "Công nghệ thông tin", "CNTT" },
            "certificatetypes" => new[] { "TOEIC", "TOEIC" },
            "graduationrules" => new[] { "CT", "K67", "TOEIC", "true", "500", "", "24" },
            "certificates" => new[] { "2121050001", "TOEIC", "DEMO-0001", "2025-09-10", "2027-09-10", "650", "340", "", "310", "", "IIG Việt Nam" },
            "exams" => new[] { "ENG-2026-01", "Kỳ thi tiếng Anh nội bộ", "2026-09-15 08:00", "CT", "100", "Scheduled" },
            _ => []
        };
        for (var index = 0; index < examples.Length; index++) sheet.Cell(2, index + 1).Value = examples[index];

        if (key == "graduationrules")
        {
            var validation = sheet.Range(2, 4, 1000, 4).CreateDataValidation();
            validation.List("\"true,false\"", inCellDropdown: true);
        }
    }

    private static string TitleFor(string entity) => entity switch
    {
        "students" => "Sinh viên",
        "faculties" => "Khoa",
        "majors" => "Ngành đào tạo",
        "certificatetypes" => "Loại chứng chỉ",
        "graduationrules" => "Quy chế CĐR",
        "certificates" => "Hồ sơ chứng chỉ",
        "exams" => "Kỳ thi nội bộ",
        _ => entity
    };
}
