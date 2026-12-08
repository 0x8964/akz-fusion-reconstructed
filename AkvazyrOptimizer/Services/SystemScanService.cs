using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Tweaks;

namespace AkvazyrOptimizer.Services;

public class SystemScanService
{
	private readonly OptimizationManager _optimizationManager;

	private readonly CleanupService _cleanupService;

	private readonly StartupManagerService _startupManager;

	private readonly LanguageService _language;

	private bool Ro => _language.CurrentLanguage == "ro";

	public SystemScanService(OptimizationManager optimizationManager, CleanupService cleanupService, StartupManagerService startupManager, LanguageService language)
	{
		_optimizationManager = optimizationManager;
		_cleanupService = cleanupService;
		_startupManager = startupManager;
		_language = language;
	}

	public List<ScanResult> Scan()
	{
		return new List<ScanResult>
		{
			CheckStartupApps(),
			CheckSystemDrive(),
			CheckTempFiles(),
			CheckUptime(),
			CheckGameMode(),
			CheckGameDvr(),
			CheckGamingScheduler(),
			CheckInputLatency(),
			CheckPowerPlan(),
			CheckVisualPerformance(),
			CheckBackgroundNoise()
		};
	}

	public int CalculateScore(IEnumerable<ScanResult> results)
	{
		return CalculateBreakdown(results).Total;
	}

	public ScoreBreakdown CalculateBreakdown(IEnumerable<ScanResult> results)
	{
		Dictionary<string, int> max = new Dictionary<string, int>
		{
			["Startup"] = 10,
			["Storage"] = 15,
			["Gaming"] = 20,
			["Input"] = 10,
			["Power"] = 15,
			["Visual"] = 10,
			["Background"] = 10,
			["Maintenance"] = 10
		};
		Dictionary<string, int> penalties = (from x in results
			group x by x.Category).ToDictionary((IGrouping<string, ScanResult> g) => g.Key, (IGrouping<string, ScanResult> g) => g.Sum((ScanResult x) => x.ScorePenalty));
		return new ScoreBreakdown
		{
			Startup = Score("Startup"),
			Storage = Score("Storage"),
			Gaming = Score("Gaming"),
			Input = Score("Input"),
			Power = Score("Power"),
			Visual = Score("Visual"),
			Background = Score("Background"),
			Maintenance = Score("Maintenance")
		};
		int Score(string category)
		{
			int value;
			return Math.Clamp(max[category] - (penalties.TryGetValue(category, out value) ? value : 0), 0, max[category]);
		}
	}

	private ScanResult CheckStartupApps()
	{
		List<StartupItem> list = (from x in _startupManager.GetStartupItems()
			where x.Enabled
			select x).ToList();
		int count = list.Count;
		int num = 0;
		foreach (StartupItem item in list)
		{
			string value = (item.Name + " " + item.Command).ToLowerInvariant();
			if (!IsCoreStartup(value))
			{
				if (IsHeavyStartup(value))
				{
					num += 3;
				}
				else
				{
					num = ((!IsMediumStartup(value)) ? (num + 1) : (num + 2));
				}
			}
		}
		if (num <= 3)
		{
			return Result(Ro ? "Aplicatii startup" : "Startup applications", Ro ? $"{count} intrari active, impact redus la pornire." : $"{count} enabled items, low startup impact.", "Startup", ScanSeverity.Good, 0);
		}
		if (num <= 7)
		{
			return Result(Ro ? "Aplicatii startup" : "Startup applications", Ro ? $"{count} intrari active, impact moderat la pornire." : $"{count} enabled items, moderate startup impact.", "Startup", ScanSeverity.Warning, 4);
		}
		if (num <= 11)
		{
			return Result(Ro ? "Aplicatii startup" : "Startup applications", Ro ? $"{count} intrari active, unele pot incetini logarea." : $"{count} enabled items, some may slow sign-in.", "Startup", ScanSeverity.Warning, 7);
		}
		return Result(Ro ? "Aplicatii startup" : "Startup applications", Ro ? $"{count} intrari active cu impact mare; revizuirea este recomandata." : $"{count} enabled items with high startup impact; review recommended.", "Startup", ScanSeverity.Critical, 10);
	}

	private static bool IsCoreStartup(string value)
	{
		return new string[16]
		{
			"securityhealth", "windows security", "ctfmon", "realtek", "synaptics", "touchpad", "intel", "nvidia", "amd software", "radeon",
			"bluetooth", "wifi", "audio", "hkcmd", "igfx", "hotkeys"
		}.Any(value.Contains);
	}

	private static bool IsHeavyStartup(string value)
	{
		return new string[15]
		{
			"discord", "steam", "epic", "battlenet", "onedrive", "dropbox", "adobe", "creative cloud", "teams", "spotify",
			"update", "updater", "launcher", "riot", "ubisoft"
		}.Any(value.Contains);
	}

	private static bool IsMediumStartup(string value)
	{
		return new string[12]
		{
			"edge", "chrome", "opera", "browser", "printer", "scanner", "logitech", "razer", "rgb", "icue",
			"nahimic", "helper"
		}.Any(value.Contains);
	}

	private ScanResult CheckSystemDrive()
	{
		try
		{
			DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\");
			double num = (double)driveInfo.AvailableFreeSpace * 100.0 / (double)driveInfo.TotalSize;
			if (num >= 20.0)
			{
				return Result(Ro ? "Discul de sistem" : "System drive", Ro ? $"{Math.Round(num)}% spatiu liber disponibil." : $"{Math.Round(num)}% free space available.", "Storage", ScanSeverity.Good, 0);
			}
			if (num >= 10.0)
			{
				return Result(Ro ? "Discul de sistem" : "System drive", Ro ? $"Doar {Math.Round(num)}% spatiu liber disponibil." : $"Only {Math.Round(num)}% free space available.", "Storage", ScanSeverity.Warning, 8);
			}
			return Result(Ro ? "Discul de sistem" : "System drive", Ro ? $"Critic: doar {Math.Round(num)}% spatiu liber disponibil." : $"Critical: only {Math.Round(num)}% free space available.", "Storage", ScanSeverity.Critical, 15);
		}
		catch
		{
			return Result(Ro ? "Discul de sistem" : "System drive", Ro ? "Analiza discului de sistem a esuat." : "Unable to analyze system drive.", "Storage", ScanSeverity.Warning, 4);
		}
	}

	private ScanResult CheckTempFiles()
	{
		double num = (double)_cleanupService.ScanTempBytes() / 1024.0 / 1024.0 / 1024.0;
		if (num < 0.5)
		{
			return Result(Ro ? "Fisiere temporare" : "Temporary files", Ro ? $"{num:F2} GB fisiere temporare." : $"{num:F2} GB temporary files.", "Storage", ScanSeverity.Good, 0);
		}
		if (num < 2.0)
		{
			return Result(Ro ? "Fisiere temporare" : "Temporary files", Ro ? $"{num:F2} GB pot fi curatati." : $"{num:F2} GB temporary files can be cleaned.", "Storage", ScanSeverity.Warning, 3);
		}
		return Result(Ro ? "Fisiere temporare" : "Temporary files", Ro ? $"{num:F2} GB fisiere temporare detectate." : $"{num:F2} GB temporary files detected.", "Storage", ScanSeverity.Warning, 5);
	}

	private ScanResult CheckUptime()
	{
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
		if (timeSpan.TotalDays < 5.0)
		{
			return Result(Ro ? "Uptime sistem" : "System uptime", Ro ? $"{timeSpan.Days}z {timeSpan.Hours}h uptime." : $"{timeSpan.Days}d {timeSpan.Hours}h uptime.", "Maintenance", ScanSeverity.Good, 0);
		}
		return Result(Ro ? "Uptime sistem" : "System uptime", Ro ? $"{timeSpan.Days} zile uptime. Se recomanda restart." : $"{timeSpan.Days} days uptime. Restart recommended.", "Maintenance", ScanSeverity.Warning, 10);
	}

	private ScanResult CheckGameMode()
	{
		IOptimization? optimization = _optimizationManager.Find("gameMode");
		if (optimization == null || !optimization.IsApplied())
		{
			return Result("Windows Game Mode", Ro ? "Game Mode este dezactivat." : "Game Mode is disabled.", "Gaming", ScanSeverity.Warning, 6);
		}
		return Result("Windows Game Mode", Ro ? "Game Mode este activ." : "Game Mode is enabled.", "Gaming", ScanSeverity.Good, 0);
	}

	private ScanResult CheckGameDvr()
	{
		IOptimization? optimization = _optimizationManager.Find("gameDvr");
		if (optimization == null || !optimization.IsApplied())
		{
			return Result(Ro ? "Captura Game DVR" : "Game DVR capture", Ro ? "Captura in fundal este activa." : "Background capture is enabled.", "Gaming", ScanSeverity.Warning, 5);
		}
		return Result(Ro ? "Captura Game DVR" : "Game DVR capture", Ro ? "Captura Game DVR in fundal este dezactivata." : "Background Game DVR capture is disabled.", "Gaming", ScanSeverity.Good, 0);
	}

	private ScanResult CheckGamingScheduler()
	{
		bool num = _optimizationManager.Find("mmcssResponsiveness")?.IsApplied() ?? false;
		bool flag = _optimizationManager.Find("mmcssGames")?.IsApplied() ?? false;
		int num2 = ((!num) ? 1 : 0) + ((!flag) ? 1 : 0);
		if (num2 == 0)
		{
			return Result("AKZ MMCSS Gaming", Ro ? "Scheduling-ul MMCSS Xtreme pentru gaming este activ." : "AKZ Xtreme MMCSS gaming scheduling is active.", "Gaming", ScanSeverity.Good, 0);
		}
		return Result("AKZ MMCSS Gaming", Ro ? $"{num2} tweak-uri Xtreme de scheduling sunt disponibile." : $"{num2} Xtreme scheduling tweak(s) are available.", "Gaming", ScanSeverity.Warning, (num2 == 2) ? 9 : 4);
	}

	private ScanResult CheckInputLatency()
	{
		bool num = _optimizationManager.Find("mouseAccel")?.IsApplied() ?? false;
		bool flag = _optimizationManager.Find("keyboardResponse")?.IsApplied() ?? false;
		int num2 = ((!num) ? 1 : 0) + ((!flag) ? 1 : 0);
		if (num2 != 0)
		{
			return Result(Ro ? "Raspuns input" : "Input response", Ro ? $"{num2} tweak-uri de input sunt disponibile." : $"{num2} input response tweak(s) are available.", "Input", ScanSeverity.Warning, num2 * 5);
		}
		return Result(Ro ? "Raspuns input" : "Input response", Ro ? "Tweak-urile AKZ de input sunt active." : "Core AKZ input response tweaks are active.", "Input", ScanSeverity.Good, 0);
	}

	private ScanResult CheckPowerPlan()
	{
		if (SystemInfoService.HasBattery())
		{
			return Result(Ro ? "Profil de energie" : "Power profile", Ro ? "Laptop detectat. Ultimate Performance este optional." : "Laptop detected. Ultimate Performance is optional.", "Power", ScanSeverity.Good, 0);
		}
		IOptimization? optimization = _optimizationManager.Find("power");
		if (optimization == null || !optimization.IsApplied())
		{
			return Result(Ro ? "Profil de energie" : "Power profile", Ro ? "AKZ Ultimate Performance nu este activ." : "AKZ Ultimate Performance is not active.", "Power", ScanSeverity.Warning, 15);
		}
		return Result(Ro ? "Profil de energie" : "Power profile", Ro ? "AKZ Ultimate Performance este activ." : "AKZ Ultimate Performance is active.", "Power", ScanSeverity.Good, 0);
	}

	private ScanResult CheckVisualPerformance()
	{
		int num = new string[4] { "transparency", "taskbarAnimations", "windowAnimations", "menu" }.Count((string id) =>
		{
			IOptimization? optimization = _optimizationManager.Find(id);
			return optimization == null || !optimization.IsApplied();
		});
		int num2 = Math.Min(10, num * 2 + ((num > 0) ? 2 : 0));
		if (num2 != 0)
		{
			return Result(Ro ? "Performanta vizuala" : "Visual performance", Ro ? $"{num} tweak-uri de UI nu sunt active." : $"{num} core UI performance tweaks are not active.", "Visual", ScanSeverity.Warning, num2);
		}
		return Result(Ro ? "Performanta vizuala" : "Visual performance", Ro ? "Tweak-urile AKZ de UI sunt active." : "Core AKZ UI performance tweaks are active.", "Visual", ScanSeverity.Good, 0);
	}

	private ScanResult CheckBackgroundNoise()
	{
		bool num = _optimizationManager.Find("windowsSuggestions")?.IsApplied() ?? false;
		bool flag = _optimizationManager.Find("setupSuggestions")?.IsApplied() ?? false;
		int num2 = ((!num) ? 1 : 0) + ((!flag) ? 1 : 0);
		if (num2 != 0)
		{
			return Result(Ro ? "Zgomot de fundal" : "Background noise", Ro ? $"{num2} tweak-uri optionale de curatare UI sunt disponibile." : $"{num2} optional background/UI cleanup tweak(s) are available.", "Background", ScanSeverity.Warning, num2 * 5);
		}
		return Result(Ro ? "Zgomot de fundal" : "Background noise", Ro ? "Sugestiile principale Windows sunt reduse." : "Core Windows suggestion prompts are reduced.", "Background", ScanSeverity.Good, 0);
	}

	private static ScanResult Result(string title, string description, string category, ScanSeverity severity, int penalty)
	{
		return new ScanResult
		{
			Title = title,
			Description = description,
			Category = category,
			Severity = severity,
			ScorePenalty = penalty
		};
	}
}
