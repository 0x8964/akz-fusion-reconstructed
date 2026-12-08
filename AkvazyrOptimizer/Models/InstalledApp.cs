namespace AkvazyrOptimizer.Models;

public class InstalledApp
{
	public string Name { get; set; } = "";

	public string Publisher { get; set; } = "";

	public string Version { get; set; } = "";

	public string UninstallString { get; set; } = "";

	public string QuietUninstallString { get; set; } = "";

	public string PackageFullName { get; set; } = "";

	public long EstimatedSizeKb { get; set; }

	public bool IsSystemComponent { get; set; }

	public bool CanUninstall { get; set; } = true;

	public AppSource Source { get; set; }

	public AppSafety Safety { get; set; }

	public string SizeText
	{
		get
		{
			if (EstimatedSizeKb > 0)
			{
				if (EstimatedSizeKb >= 1048576)
				{
					return $"{(double)EstimatedSizeKb / 1024.0 / 1024.0:F1} GB";
				}
				return $"{(double)EstimatedSizeKb / 1024.0:F0} MB";
			}
			return "—";
		}
	}
}
