using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using BaiThi.Data;
using BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace BaiThi.Services;

public sealed class ExcelImportPreviewStore
{
    private const int MaxPendingPreviews = 50;
    private readonly ConcurrentDictionary<string, PendingPreview> _previews = new(StringComparer.Ordinal);

    public bool TryAdd(string token, PendingPreview preview)
    {
        PruneExpired();
        return _previews.Count < MaxPendingPreviews && _previews.TryAdd(token, preview);
    }

    public bool TryGet(string token, out PendingPreview preview) => _previews.TryGetValue(token, out preview!);

    public bool TryRemove(string token, out PendingPreview preview) => _previews.TryRemove(token, out preview!);

    private void PruneExpired()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in _previews)
        {
            if (item.Value.ExpiresAt <= now)
            {
                _previews.TryRemove(item.Key, out _);
            }
        }
    }
}

public sealed class PendingPreview(
    IExcelImportHandler handler,
    IReadOnlyList<object> records,
    DateTimeOffset expiresAt)
{
    public IExcelImportHandler Handler { get; } = handler;
    public IReadOnlyList<object> Records { get; } = records;
    public DateTimeOffset ExpiresAt { get; } = expiresAt;
    public SemaphoreSlim Gate { get; } = new(1, 1);
}

public sealed class ExcelImportService(
    ApplicationDbContext db,
    IEnumerable<IExcelImportHandler> handlers,
    ExcelImportPreviewStore previewStore) : IExcelImportService
{
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(10);
    private const int MaxWorkbookBytes = 10 * 1024 * 1024;
    private readonly IReadOnlyDictionary<string, IExcelImportHandler> _handlers =
        handlers.ToDictionary(handler => handler.ImportKey, StringComparer.OrdinalIgnoreCase);

    public async Task<ExcelImportPreview> PreviewAsync(
        string importKey,
        Stream workbook,
        CancellationToken cancellationToken = default)
    {
        if (!_handlers.TryGetValue(importKey, out var handler))
        {
            throw new ArgumentException("This import type is not enabled.", nameof(importKey));
        }

        await using var boundedWorkbook = new MemoryStream();
        await CopyWithLimitAsync(workbook, boundedWorkbook, cancellationToken);
        boundedWorkbook.Position = 0;

        ExcelImportData data;
        try
        {
            data = await handler.ParseAndValidateAsync(db, boundedWorkbook, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            return new ExcelImportPreview(importKey, null, [], [exception.Message]);
        }
        catch (ArgumentException exception)
        {
            return new ExcelImportPreview(importKey, null, [], [exception.Message]);
        }

        if (data.Records.Count == 0)
        {
            var errors = data.Errors.Count > 0 ? data.Errors : ["The workbook contains no valid rows to import."];
            return new ExcelImportPreview(importKey, null, data.Rows, errors);
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        if (!previewStore.TryAdd(token, new PendingPreview(handler, data.Records, DateTimeOffset.UtcNow.Add(PreviewLifetime))))
        {
            throw new InvalidOperationException("Too many pending imports. Try again shortly.");
        }
        return new ExcelImportPreview(importKey, token, data.Rows, []);
    }

    public async Task<ExcelImportResult> ConfirmAsync(
        string previewToken,
        ExcelImportMode mode,
        string? userId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (!previewStore.TryGet(previewToken, out var preview))
        {
            throw new InvalidOperationException("The import preview is missing or expired.");
        }

        await preview.Gate.WaitAsync(cancellationToken);
        try
        {
            if (preview.ExpiresAt <= DateTimeOffset.UtcNow ||
                !previewStore.TryGet(previewToken, out var current) ||
                !ReferenceEquals(current, preview))
            {
                previewStore.TryRemove(previewToken, out _);
                throw new InvalidOperationException("The import preview is missing or expired.");
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await preview.Handler.ApplyAsync(db, preview.Records, mode, cancellationToken);
            db.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                IpAddress = ipAddress,
                Action = "ExcelImportConfirmed",
                EntityName = preview.Handler.ImportKey,
                EntityKey = mode.ToString(),
                ChangesJson = JsonSerializer.Serialize(new { Mode = mode.ToString(), result.Added, result.Updated, result.Skipped })
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            previewStore.TryRemove(previewToken, out _);
            return result;
        }
        finally
        {
            preview.Gate.Release();
        }
    }

    private static async Task CopyWithLimitAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        var total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > MaxWorkbookBytes)
            {
                throw new InvalidDataException($"Workbook exceeds the {MaxWorkbookBytes / (1024 * 1024)} MB limit.");
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
    }

}
