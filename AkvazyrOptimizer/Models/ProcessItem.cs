namespace AkvazyrOptimizer.Models;

public class ProcessItem
{
	public int Pid { get; set; }

	public string Name { get; set; } = "";

	public string WindowTitle { get; set; } = "";

	public double MemoryMb { get; set; }

	public string Priority { get; set; } = "";

	public bool IsProtected { get; set; }
}
