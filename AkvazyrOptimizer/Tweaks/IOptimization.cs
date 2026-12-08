using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Tweaks;

public interface IOptimization
{
	string Id { get; }

	string Category { get; }

	string Risk => "Safe";

	bool RequiresRestart => false;

	bool IsAdvanced => false;

	bool IsApplied();

	bool IsRecommended();

	OptimizationExecutionResult Apply();

	OptimizationExecutionResult Undo();
}
