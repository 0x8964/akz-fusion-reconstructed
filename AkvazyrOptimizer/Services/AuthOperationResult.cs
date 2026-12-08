namespace AkvazyrOptimizer.Services;

public sealed record AuthOperationResult(bool Success, string Code, string Message, bool RequiresEmailConfirmation = false);
