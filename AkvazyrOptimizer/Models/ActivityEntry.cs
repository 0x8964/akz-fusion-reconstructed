using System;

namespace AkvazyrOptimizer.Models;

public class ActivityEntry
{
	public DateTime Timestamp { get; set; }

	public string Area { get; set; } = "";

	public string Action { get; set; } = "";

	public string Details { get; set; } = "";

	public bool Success { get; set; }
}
