using System;
using System.Collections.Generic;

namespace AkvazyrOptimizer.Models;

public sealed class BootAnalysisResult
{
	public DateTime? LastBootEvent { get; set; }

	public int? BootDurationMs { get; set; }

	public int? MainPathBootMs { get; set; }

	public int? PostBootMs { get; set; }

	public List<string> SlowApplications { get; set; } = new List<string>();

	public string Quality { get; set; } = "Unknown";
}
