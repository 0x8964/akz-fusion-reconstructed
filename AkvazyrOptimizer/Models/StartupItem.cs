namespace AkvazyrOptimizer.Models;

public class StartupItem
{
	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string Command { get; set; } = "";

	public string Source { get; set; } = "";

	public StartupItemKind Kind { get; set; }

	public bool Enabled { get; set; }

	public bool IsProtected { get; set; }

	public string RegistryHive { get; set; } = "";

	public string RegistryPath { get; set; } = "";

	public string RegistryValueName { get; set; } = "";

	public string FilePath { get; set; } = "";

	public string TaskName { get; set; } = "";

	public string TaskPath { get; set; } = "";
}
