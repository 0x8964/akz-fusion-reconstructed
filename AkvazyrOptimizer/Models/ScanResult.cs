namespace AkvazyrOptimizer.Models;

public class ScanResult
{
	public string Title { get; set; } = "";

	public string Description { get; set; } = "";

	public string Category { get; set; } = "";

	public ScanSeverity Severity { get; set; }

	public int ScorePenalty { get; set; }
}
