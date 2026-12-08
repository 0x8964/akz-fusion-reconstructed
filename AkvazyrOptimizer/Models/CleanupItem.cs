namespace AkvazyrOptimizer.Models;

public sealed class CleanupItem
{
	public string Id { get; init; } = "";

	public string Title { get; init; } = "";

	public string Description { get; init; } = "";

	public string Risk { get; init; } = "Safe";

	public long Bytes { get; set; }

	public bool DefaultSelected { get; init; } = true;
}
