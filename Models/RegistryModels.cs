namespace BaiThi.Models;

public sealed record RegistryOption(string Value, string Label);

public sealed record RegistryField(
    string Name,
    string Label,
    string Type,
    string? Value,
    bool Required = false,
    IReadOnlyList<RegistryOption>? Options = null,
    string? Hint = null);

public sealed record RegistryColumn(string Label, string PropertyName);

public sealed record RegistryRow(string Id, IReadOnlyList<string> Values);

public sealed class RegistryPageViewModel
{
    public required string Entity { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required IReadOnlyList<RegistryColumn> Columns { get; init; }
    public required IReadOnlyList<RegistryRow> Rows { get; init; }
    public required string TableUrl { get; init; }
    public required string FormUrl { get; init; }
    public required string TemplateUrl { get; init; }
    public required bool CanImport { get; init; }
}

public sealed class RegistryFormViewModel
{
    public required string Entity { get; init; }
    public string? Id { get; init; }
    public required string Title { get; init; }
    public required IReadOnlyList<RegistryField> Fields { get; init; }
    public bool ReadOnly { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
}

public sealed class PermissionMatrixViewModel
{
    public required string RoleId { get; init; }
    public required string RoleName { get; init; }
    public required IReadOnlyList<PermissionMatrixRow> Rows { get; init; }
}

public sealed record PermissionMatrixRow(string Area, string Controller, string Action, bool IsAllowed);

public sealed class RoleAssignmentViewModel
{
    public required string UserId { get; init; }
    public required string Email { get; init; }
    public string? DisplayName { get; init; }
    public string? StudentCode { get; init; }
    public required IReadOnlyList<string> RoleNames { get; init; }
    public required IReadOnlyList<string> AllRoles { get; init; }
}
