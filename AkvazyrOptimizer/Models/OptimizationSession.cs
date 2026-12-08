using System;
using System.Collections.Generic;

namespace AkvazyrOptimizer.Models;

public sealed class OptimizationSession
{
	public DateTime Timestamp { get; set; } = DateTime.Now;

	public string Name { get; set; } = "AKZ Optimization";

	public List<string> OptimizationIds { get; set; } = new List<string>();

	public int ScoreBefore { get; set; }

	public int ScoreAfter { get; set; }
}
