namespace AkvazyrOptimizer.Models;

public class ServiceItem
{
	public string Name { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public string Description { get; set; } = "";

	public string State { get; set; } = "";

	public string StartMode { get; set; } = "";

	public string PathName { get; set; } = "";

	public bool IsProtected { get; set; }
}
