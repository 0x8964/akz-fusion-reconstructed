namespace AkvazyrOptimizer.Models;

public class RecommendationItem
{
	public string Title { get; set; } = "";

	public string Description { get; set; } = "";

	public string Severity { get; set; } = "Info";

	public string Action { get; set; } = "";

	public string ActionLabel { get; set; } = "FIX";
}
