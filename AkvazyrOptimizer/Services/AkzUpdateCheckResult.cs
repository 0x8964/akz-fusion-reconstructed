namespace AkvazyrOptimizer.Services;

public sealed record AkzUpdateCheckResult(AkzUpdateState State, string CurrentVersion, string? LatestVersion = null, string? ErrorMessage = null);
