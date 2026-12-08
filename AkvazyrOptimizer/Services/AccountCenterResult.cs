namespace AkvazyrOptimizer.Services;

public sealed record AccountCenterResult(bool Success, string Error, AccountOverviewSnapshot? Overview = null);
