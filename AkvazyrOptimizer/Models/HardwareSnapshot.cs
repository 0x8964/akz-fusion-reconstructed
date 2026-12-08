namespace AkvazyrOptimizer.Models;

public class HardwareSnapshot
{
	public string Cpu { get; set; } = "Unknown CPU";

	public int CpuLoad { get; set; }

	public string Gpu { get; set; } = "Unknown GPU";

	public string GpuDriver { get; set; } = "Unknown";

	public string GpuVram { get; set; } = "Unknown";

	public double RamUsedGb { get; set; }

	public double RamTotalGb { get; set; }

	public int RamPercent { get; set; }

	public string Motherboard { get; set; } = "Unknown";

	public string Bios { get; set; } = "Unknown";

	public string Windows { get; set; } = "Unknown";

	public string SystemDrive { get; set; } = "Unknown";

	public string Uptime { get; set; } = "Unknown";

	public string SecureBoot { get; set; } = "Unknown";

	public string Tpm { get; set; } = "Unknown";

	public string PowerPlan { get; set; } = "Unknown";
}
