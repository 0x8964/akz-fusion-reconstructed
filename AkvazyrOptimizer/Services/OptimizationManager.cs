using System;
using System.Collections.Generic;
using System.Linq;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Tweaks;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public class OptimizationManager
{
	private readonly List<IOptimization> _optimizations;

	private readonly OptimizationSessionService _sessions;

	public IReadOnlyList<IOptimization> Optimizations => _optimizations;

	public OptimizationManager(RegistryBackupService backup, OptimizationSessionService sessions)
	{
		_sessions = sessions;
		_optimizations = new List<IOptimization>
		{
			new GameModeOptimization(backup),
			new GameDvrOptimization(backup),
			new RegistryOptimization(backup, "gameBarController", "Gaming", new RegistrySetting[1] { CU("Software\\Microsoft\\GameBar", "UseNexusForGameBarEnabled", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "gameBarPanel", "Gaming", new RegistrySetting[1] { CU("Software\\Microsoft\\GameBar", "ShowStartupPanel", 0, RegistryValueKind.DWord) }, recommended: false, "Optional"),
			new RegistryOptimization(backup, "mouseAccel", "Input", new RegistrySetting[3]
			{
				CU("Control Panel\\Mouse", "MouseSpeed", "0", RegistryValueKind.String),
				CU("Control Panel\\Mouse", "MouseThreshold1", "0", RegistryValueKind.String),
				CU("Control Panel\\Mouse", "MouseThreshold2", "0", RegistryValueKind.String)
			}, recommended: true, "Safe", requiresRestart: true),
			new RegistryOptimization(backup, "keyboardResponse", "Input", new RegistrySetting[2]
			{
				CU("Control Panel\\Keyboard", "KeyboardDelay", "0", RegistryValueKind.String),
				CU("Control Panel\\Keyboard", "KeyboardSpeed", "31", RegistryValueKind.String)
			}, recommended: true, "Safe", requiresRestart: true),
			new RegistryOptimization(backup, "mouseHover", "Input", new RegistrySetting[1] { CU("Control Panel\\Mouse", "MouseHoverTime", "10", RegistryValueKind.String) }, recommended: false, "Optional", requiresRestart: true),
			new MenuDelayOptimization(backup),
			new RegistryOptimization(backup, "startupDelay", "Startup", new RegistrySetting[2]
			{
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "StartupDelayInMSec", 0, RegistryValueKind.DWord),
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "WaitForIdleState", 0, RegistryValueKind.DWord)
			}, recommended: true, "Safe", requiresRestart: true),
			new RegistryOptimization(backup, "transparency", "Visual", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "taskbarAnimations", "Visual", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "windowAnimations", "Visual", new RegistrySetting[1] { CU("Control Panel\\Desktop\\WindowMetrics", "MinAnimate", "0", RegistryValueKind.String) }, recommended: true, "Safe", requiresRestart: true),
			new RegistryOptimization(backup, "aeroPeek", "Visual", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\DWM", "EnableAeroPeek", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "listviewAlpha", "Visual", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewAlphaSelect", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "listviewShadow", "Visual", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewShadow", 0, RegistryValueKind.DWord) }),
			new RegistryOptimization(backup, "windowsSuggestions", "Background", new RegistrySetting[3]
			{
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0, RegistryValueKind.DWord),
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SoftLandingEnabled", 0, RegistryValueKind.DWord),
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0, RegistryValueKind.DWord)
			}, recommended: true, "Optional"),
			new RegistryOptimization(backup, "setupSuggestions", "Background", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0, RegistryValueKind.DWord) }, recommended: true, "Optional"),
			new RegistryOptimization(backup, "feedback", "Background", new RegistrySetting[1] { CU("Software\\Microsoft\\Siuf\\Rules", "NumberOfSIUFInPeriod", 0, RegistryValueKind.DWord) }, recommended: false, "Optional"),
			new RegistryOptimization(backup, "backgroundApps", "Background", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", 1, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "webSearch", "Explorer", new RegistrySetting[1] { CU("Software\\Policies\\Microsoft\\Windows\\Explorer", "DisableSearchBoxSuggestions", 1, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "searchHighlights", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings", "IsDynamicSearchBoxEnabled", 0, RegistryValueKind.DWord) }, recommended: true, "Optional"),
			new RegistryOptimization(backup, "widgets", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarDa", 0, RegistryValueKind.DWord) }, recommended: false, "Optional", requiresRestart: true),
			new RegistryOptimization(backup, "chat", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarMn", 0, RegistryValueKind.DWord) }, recommended: false, "Optional", requiresRestart: true),
			new RegistryOptimization(backup, "copilotButton", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ShowCopilotButton", 0, RegistryValueKind.DWord) }, recommended: false, "Optional", requiresRestart: true),
			new RegistryOptimization(backup, "edgeStartupBoost", "Background", new RegistrySetting[1] { CU("Software\\Policies\\Microsoft\\Edge", "StartupBoostEnabled", 0, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "advertisingId", "Privacy", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled", 0, RegistryValueKind.DWord) }, recommended: true, "Optional"),
			new RegistryOptimization(backup, "tailoredExperiences", "Privacy", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, RegistryValueKind.DWord) }, recommended: true, "Optional"),
			new RegistryOptimization(backup, "lockScreenTips", "Privacy", new RegistrySetting[2]
			{
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "RotatingLockScreenEnabled", 0, RegistryValueKind.DWord),
				CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 0, RegistryValueKind.DWord)
			}, recommended: false, "Optional"),
			new RegistryOptimization(backup, "silentApps", "Background", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0, RegistryValueKind.DWord) }, recommended: false, "Optional"),
			new RegistryOptimization(backup, "showExtensions", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "HideFileExt", 0, RegistryValueKind.DWord) }, recommended: false, "Safe", requiresRestart: true),
			new RegistryOptimization(backup, "thisPcLaunch", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "LaunchTo", 1, RegistryValueKind.DWord) }, recommended: false, "Optional", requiresRestart: true),
			new RegistryOptimization(backup, "disableShake", "Explorer", new RegistrySetting[1] { CU("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "DisallowShaking", 1, RegistryValueKind.DWord) }, recommended: false, "Optional"),
			new RegistryOptimization(backup, "edgeBackground", "Background", new RegistrySetting[1] { CU("Software\\Policies\\Microsoft\\Edge", "BackgroundModeEnabled", 0, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "chromeBackground", "Background", new RegistrySetting[1] { CU("Software\\Policies\\Google\\Chrome", "BackgroundModeEnabled", 0, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "hags", "Graphics", new RegistrySetting[1] { LM("SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", 2, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "powerThrottling", "Power", new RegistrySetting[1] { LM("SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling", "PowerThrottlingOff", 1, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "userPresenceQos", "Power", new RegistrySetting[1] { LM("SYSTEM\\CurrentControlSet\\Control\\Power\\PowerThrottling", "DisableUserPresenceQos", 1, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "consumerFeatures", "Privacy", new RegistrySetting[1] { LM("SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent", "DisableWindowsConsumerFeatures", 1, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "mmcssResponsiveness", "Gaming", new RegistrySetting[1] { LM("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile", "SystemResponsiveness", 10, RegistryValueKind.DWord) }, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new RegistryOptimization(backup, "mmcssGames", "Gaming", new RegistrySetting[3]
			{
				LM("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "Scheduling Category", "High", RegistryValueKind.String),
				LM("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "Priority", 2, RegistryValueKind.DWord),
				LM("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games", "Background Only", "False", RegistryValueKind.String)
			}, recommended: false, "Advanced", requiresRestart: true, advanced: true),
			new UltimatePowerOptimization()
		};
		static RegistrySetting CU(string path, string name, object value, RegistryValueKind kind)
		{
			return new RegistrySetting(RegistryHive.CurrentUser, path, name, value, kind);
		}
		static RegistrySetting LM(string path, string name, object value, RegistryValueKind kind)
		{
			return new RegistrySetting(RegistryHive.LocalMachine, path, name, value, kind);
		}
	}

	public IOptimization? Find(string id)
	{
		return _optimizations.FirstOrDefault((IOptimization x) => x.Id == id);
	}

	public List<IOptimization> GetRecommendedOptimizations()
	{
		return _optimizations.Where((IOptimization x) => x.IsRecommended()).ToList();
	}

	public List<OptimizationExecutionResult> ApplyRecommended()
	{
		return ApplyMany(GetRecommendedOptimizations(), "Quick Optimize");
	}

	public List<OptimizationExecutionResult> ApplyProfile(string profile)
	{
		return ApplyMany((from x in (profile switch
			{
				"lowlatency" => (IEnumerable<string>)new string[11]
				{
					"gameMode", "gameDvr", "gameBarController", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "transparency", "taskbarAnimations", "windowAnimations",
					"power"
				}, 
				"gaming" => new string[8] { "gameMode", "gameDvr", "gameBarController", "transparency", "taskbarAnimations", "windowAnimations", "menu", "power" }, 
				"competitive" => new string[19]
				{
					"gameMode", "gameDvr", "gameBarController", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency", "taskbarAnimations",
					"windowAnimations", "aeroPeek", "listviewAlpha", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags", "powerThrottling", "power"
				}, 
				"xtreme" => new string[24]
				{
					"gameMode", "gameDvr", "gameBarController", "gameBarPanel", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency",
					"taskbarAnimations", "windowAnimations", "aeroPeek", "listviewAlpha", "listviewShadow", "backgroundApps", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags",
					"powerThrottling", "mmcssResponsiveness", "mmcssGames", "power"
				}, 
				"xtremeplus" => new string[34]
				{
					"gameMode", "gameDvr", "gameBarController", "gameBarPanel", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency",
					"taskbarAnimations", "windowAnimations", "aeroPeek", "listviewAlpha", "listviewShadow", "backgroundApps", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags",
					"powerThrottling", "userPresenceQos", "mmcssResponsiveness", "mmcssGames", "webSearch", "searchHighlights", "widgets", "chat", "copilotButton", "windowsSuggestions",
					"setupSuggestions", "silentApps", "consumerFeatures", "power"
				}, 
				"streaming" => new string[8] { "gameMode", "gameDvr", "gameBarController", "menu", "transparency", "taskbarAnimations", "windowAnimations", "power" }, 
				"privacy" => new string[7] { "windowsSuggestions", "setupSuggestions", "feedback", "advertisingId", "tailoredExperiences", "lockScreenTips", "silentApps" }, 
				_ => (from x in GetRecommendedOptimizations()
					select x.Id).ToArray(), 
			}).Select(Find)
			where x != null
			select x).Cast<IOptimization>(), "Profile: " + profile);
	}

	public bool AnyRequiresRestart(IEnumerable<OptimizationExecutionResult> results)
	{
		HashSet<string> successful = (from x in results
			where x.Success
			select x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
		return _optimizations.Any((IOptimization x) => successful.Contains(x.Id) && x.RequiresRestart);
	}

	public bool ProfileRequiresRestart(string profile)
	{
		return (from x in (profile switch
			{
				"lowlatency" => (IEnumerable<string>)new string[11]
				{
					"gameMode", "gameDvr", "gameBarController", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "transparency", "taskbarAnimations", "windowAnimations",
					"power"
				}, 
				"gaming" => new string[8] { "gameMode", "gameDvr", "gameBarController", "transparency", "taskbarAnimations", "windowAnimations", "menu", "power" }, 
				"competitive" => new string[19]
				{
					"gameMode", "gameDvr", "gameBarController", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency", "taskbarAnimations",
					"windowAnimations", "aeroPeek", "listviewAlpha", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags", "powerThrottling", "power"
				}, 
				"xtreme" => new string[24]
				{
					"gameMode", "gameDvr", "gameBarController", "gameBarPanel", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency",
					"taskbarAnimations", "windowAnimations", "aeroPeek", "listviewAlpha", "listviewShadow", "backgroundApps", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags",
					"powerThrottling", "mmcssResponsiveness", "mmcssGames", "power"
				}, 
				"xtremeplus" => new string[34]
				{
					"gameMode", "gameDvr", "gameBarController", "gameBarPanel", "mouseAccel", "keyboardResponse", "mouseHover", "menu", "startupDelay", "transparency",
					"taskbarAnimations", "windowAnimations", "aeroPeek", "listviewAlpha", "listviewShadow", "backgroundApps", "edgeStartupBoost", "edgeBackground", "chromeBackground", "hags",
					"powerThrottling", "userPresenceQos", "mmcssResponsiveness", "mmcssGames", "webSearch", "searchHighlights", "widgets", "chat", "copilotButton", "windowsSuggestions",
					"setupSuggestions", "silentApps", "consumerFeatures", "power"
				}, 
				"streaming" => new string[8] { "gameMode", "gameDvr", "gameBarController", "menu", "transparency", "taskbarAnimations", "windowAnimations", "power" }, 
				_ => (from x in GetRecommendedOptimizations()
					select x.Id).ToArray(), 
			}).Select(Find)
			where x != null
			select x).Cast<IOptimization>().Any((IOptimization x) => x.RequiresRestart && !x.IsApplied());
	}

	public List<OptimizationExecutionResult> UndoAll()
	{
		List<OptimizationExecutionResult> list = new List<OptimizationExecutionResult>();
		foreach (IOptimization item in _optimizations.AsEnumerable().Reverse())
		{
			list.Add(item.Undo());
		}
		return list;
	}

	public List<OptimizationExecutionResult> UndoLastSession()
	{
		OptimizationSession last = _sessions.GetLast();
		if (last == null)
		{
			return new List<OptimizationExecutionResult>();
		}
		List<OptimizationExecutionResult> list = new List<OptimizationExecutionResult>();
		foreach (string item in last.OptimizationIds.AsEnumerable().Reverse())
		{
			IOptimization optimization = Find(item);
			if (optimization != null && optimization.IsApplied())
			{
				list.Add(optimization.Undo());
			}
		}
		if (list.Count == 0 || list.All((OptimizationExecutionResult x) => x.Success))
		{
			_sessions.RemoveLast();
		}
		return list;
	}

	private List<OptimizationExecutionResult> ApplyMany(IEnumerable<IOptimization> optimizations, string sessionName)
	{
		List<OptimizationExecutionResult> list = new List<OptimizationExecutionResult>();
		List<string> list2 = new List<string>();
		foreach (IOptimization optimization in optimizations)
		{
			if (!optimization.IsApplied())
			{
				OptimizationExecutionResult optimizationExecutionResult = optimization.Apply();
				list.Add(optimizationExecutionResult);
				if (optimizationExecutionResult.Success)
				{
					list2.Add(optimization.Id);
				}
			}
		}
		if (list2.Count > 0)
		{
			_sessions.Record(sessionName, list2);
		}
		return list;
	}
}
