namespace AkvazyrOptimizer.Services;

public sealed record AdminResult<T>(bool Success, string Code, string Message, T? Data = default(T?));
