namespace BdoOptimizer.Services;

public enum ServiceStatus
{
    Success,
    NotFound,
    Conflict,
    Invalid
}

public sealed record ServiceResult(ServiceStatus Status, string? Error = null)
{
    public static ServiceResult Success() => new(ServiceStatus.Success);
    public static ServiceResult NotFound(string error) => new(ServiceStatus.NotFound, error);
    public static ServiceResult Conflict(string error) => new(ServiceStatus.Conflict, error);
    public static ServiceResult Invalid(string error) => new(ServiceStatus.Invalid, error);
}
