namespace AkvazyrOptimizer.Models;

public sealed class StorageHealthItem
{
	public string Name { get; set; } = "Unknown drive";

	public string MediaType { get; set; } = "Unknown";

	public string HealthStatus { get; set; } = "Unknown";

	public int Score { get; set; } = 70;

	public int? EnduranceLeft { get; set; }

	public long? PowerOnHours { get; set; }

	public int? Temperature { get; set; }

	public long? ReadErrors { get; set; }

	public long? WriteErrors { get; set; }

	public string Confidence { get; set; } = "Medium";

	public string Summary { get; set; } = "Limited telemetry";
}
