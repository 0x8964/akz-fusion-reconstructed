namespace AkvazyrOptimizer.Models;

public class ScoreBreakdown
{
	public int Startup { get; set; }

	public int Storage { get; set; }

	public int Gaming { get; set; }

	public int Input { get; set; }

	public int Power { get; set; }

	public int Visual { get; set; }

	public int Background { get; set; }

	public int Maintenance { get; set; }

	public int Total => Startup + Storage + Gaming + Input + Power + Visual + Background + Maintenance;
}
