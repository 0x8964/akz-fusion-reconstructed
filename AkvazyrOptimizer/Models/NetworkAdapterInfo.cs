namespace AkvazyrOptimizer.Models;

public class NetworkAdapterInfo
{
	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public string Type { get; set; } = "";

	public string Speed { get; set; } = "";

	public string Ip { get; set; } = "";

	public string Dns { get; set; } = "";

	public int InterfaceIndex { get; set; }
}
