using System.Collections.Generic;
using System.Linq;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Tweaks;

namespace AkvazyrOptimizer.Services;

public class RecommendationService
{
	private readonly OptimizationManager _manager;

	private readonly CleanupService _cleanup;

	public RecommendationService(OptimizationManager manager, CleanupService cleanup)
	{
		_manager = manager;
		_cleanup = cleanup;
	}

	public List<RecommendationItem> Build()
	{
		List<RecommendationItem> list = new List<RecommendationItem>();
		int count = _manager.GetRecommendedOptimizations().Count;
		if (count > 0)
		{
			list.Add(new RecommendationItem
			{
				Title = "Recommended AKZ tweaks",
				Description = $"{count} safe/recommended tweak(s) are currently available.",
				Severity = "Warning",
				Action = "recommended",
				ActionLabel = "FIX ALL"
			});
		}
		IOptimization? optimization = _manager.Find("gameMode");
		if (optimization == null || !optimization.IsApplied())
		{
			list.Add(new RecommendationItem
			{
				Title = "Windows Game Mode is off",
				Description = "Enable the Windows gaming profile switch used by AKZ.",
				Severity = "Warning",
				Action = "apply:gameMode",
				ActionLabel = "ENABLE"
			});
		}
		IOptimization? optimization2 = _manager.Find("gameDvr");
		if (optimization2 == null || !optimization2.IsApplied())
		{
			list.Add(new RecommendationItem
			{
				Title = "Background Game DVR capture is active",
				Description = "If you do not use Xbox background recording, AKZ can disable it.",
				Severity = "Info",
				Action = "apply:gameDvr",
				ActionLabel = "DISABLE"
			});
		}
		long num = (from x in _cleanup.ScanDetailed()
			where x.DefaultSelected
			select x).Sum((CleanupItem x) => x.Bytes);
		if (num > 536870912)
		{
			list.Add(new RecommendationItem
			{
				Title = "Cleanup available",
				Description = "About " + CleanupService.FormatBytes(num) + " of selected safe/rebuildable cache can be cleaned.",
				Severity = ((num > 2147483648u) ? "Warning" : "Info"),
				Action = "cleanup",
				ActionLabel = "CLEAN"
			});
		}
		int num2 = StartupCounter.Count();
		if (num2 > 8)
		{
			list.Add(new RecommendationItem
			{
				Title = "Heavy startup",
				Description = $"{num2} startup entries detected. Review them in Startup Manager.",
				Severity = ((num2 > 12) ? "Warning" : "Info"),
				Action = "review-startup",
				ActionLabel = "REVIEW"
			});
		}
		if (!SystemInfoService.HasBattery())
		{
			IOptimization? optimization3 = _manager.Find("power");
			if (optimization3 == null || !optimization3.IsApplied())
			{
				list.Add(new RecommendationItem
				{
					Title = "Performance power profile available",
					Description = "Desktop detected and AKZ Ultimate Performance is not active.",
					Severity = "Info",
					Action = "apply:power",
					ActionLabel = "ENABLE"
				});
			}
		}
		if (list.Count == 0)
		{
			list.Add(new RecommendationItem
			{
				Title = "System looks clean",
				Description = "No high-priority AKZ recommendation is currently pending.",
				Severity = "Good",
				Action = "",
				ActionLabel = "OK"
			});
		}
		return list;
	}
}
