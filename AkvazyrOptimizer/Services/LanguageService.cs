using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AkvazyrOptimizer.Services;

public class LanguageService
{
	private readonly string _settingsFile;

	private readonly Dictionary<string, string> _en = BuildEnglish();

	private readonly Dictionary<string, string> _ro = BuildRomanian();

	public string CurrentLanguage { get; private set; } = "en";

	public bool AdvancedMode { get; private set; }

	public bool ExpertMode { get; private set; }

	public event EventHandler? LanguageChanged;

	public event EventHandler? SettingsChanged;

	public LanguageService()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_settingsFile = Path.Combine(text, "settings.json");
		Load();
	}

	public string T(string key)
	{
		if (((CurrentLanguage == "ro") ? _ro : _en).TryGetValue(key, out string value))
		{
			return value;
		}
		if (!_en.TryGetValue(key, out value))
		{
			return key;
		}
		return value;
	}

	public void SetLanguage(string language)
	{
		string text = (language.Equals("ro", StringComparison.OrdinalIgnoreCase) ? "ro" : "en");
		if (!(CurrentLanguage == text))
		{
			CurrentLanguage = text;
			Save();
			LanguageChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public void SetAdvancedMode(bool enabled)
	{
		if (AdvancedMode != enabled)
		{
			AdvancedMode = enabled;
			Save();
			SettingsChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public void SetExpertMode(bool enabled)
	{
		if (ExpertMode != enabled)
		{
			ExpertMode = enabled;
			if (enabled)
			{
				AdvancedMode = true;
			}
			Save();
			SettingsChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void Load()
	{
		try
		{
			if (File.Exists(_settingsFile))
			{
				Dictionary<string, string> dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_settingsFile));
				if (dictionary != null && dictionary.TryGetValue("language", out var value) && (value == "ro" || value == "en"))
				{
					CurrentLanguage = value;
				}
				if (dictionary != null && dictionary.TryGetValue("advanced", out var value2))
				{
					AdvancedMode = value2.Equals("true", StringComparison.OrdinalIgnoreCase);
				}
				if (dictionary != null && dictionary.TryGetValue("expert", out var value3))
				{
					ExpertMode = value3.Equals("true", StringComparison.OrdinalIgnoreCase);
				}
				if (ExpertMode)
				{
					AdvancedMode = true;
				}
			}
		}
		catch
		{
		}
	}

	private void Save()
	{
		try
		{
			File.WriteAllText(_settingsFile, JsonSerializer.Serialize(new Dictionary<string, string>
			{
				["language"] = CurrentLanguage,
				["advanced"] = AdvancedMode.ToString().ToLowerInvariant(),
				["expert"] = ExpertMode.ToString().ToLowerInvariant()
			}, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	private static Dictionary<string, string> BuildEnglish()
	{
		return new Dictionary<string, string>
		{
			["app.subtitle"] = "Performance • Latency • Cleanup • Control",
			["nav.dashboard"] = "Dashboard",
			["nav.registry"] = "Tweaks & Registry",
			["nav.apps"] = "Apps Uninstaller",
			["nav.gaming"] = "Gaming & Latency",
			["nav.cleanup"] = "Deep Cleanup",
			["nav.services"] = "Services Manager",
			["nav.startup"] = "Startup Manager",
			["nav.processes"] = "Processes & Focus",
			["nav.network"] = "Network Center",
			["nav.hardware"] = "Hardware Monitor",
			["nav.profiles"] = "Profiles",
			["nav.privacy"] = "Privacy",
			["nav.recommend"] = "Recommendations",
			["nav.activity"] = "Activity",
			["nav.tools"] = "System Tools",
			["nav.recovery"] = "Recovery",
			["nav.settings"] = "Settings",
			["status.online"] = "SYSTEM ONLINE",
			["common.all"] = "All categories",
			["group.gaming"] = "Gaming",
			["group.input"] = "Input / Latency",
			["group.startup"] = "Startup",
			["group.visual"] = "Visual",
			["group.background"] = "Background",
			["group.explorer"] = "Explorer / UI",
			["group.power"] = "Power",
			["group.privacy"] = "Privacy",
			["group.graphics"] = "Graphics",
			["dashboard.title"] = "Dashboard",
			["dashboard.subtitle"] = "Analyze, optimize and recover your Windows PC.",
			["dashboard.score"] = "AKZ PERFORMANCE SCORE",
			["dashboard.quick"] = "AKZ Quick Optimize",
			["dashboard.quick.desc"] = "Apply the safe recommended profile with registry backups and reversible changes.",
			["dashboard.optimize"] = "OPTIMIZE NOW",
			["dashboard.rescan"] = "RESCAN",
			["dashboard.details"] = "SCAN DETAILS",
			["dashboard.points"] = "POINT BREAKDOWN",
			["dashboard.hardware"] = "SYSTEM OVERVIEW",
			["dashboard.noissues"] = "No recommended issues found",
			["dashboard.oneissue"] = "1 item needs attention",
			["dashboard.issues"] = "{0} items need attention",
			["dashboard.great"] = "Your PC is in great shape",
			["dashboard.canopt"] = "Your PC can be optimized",
			["dashboard.recommended"] = "Optimization recommended",
			["dashboard.attention"] = "Your PC needs attention",
			["cat.startup"] = "Startup",
			["cat.storage"] = "Storage",
			["cat.gaming"] = "Gaming",
			["cat.input"] = "Input / Latency",
			["cat.power"] = "Power",
			["cat.visual"] = "Visual",
			["cat.background"] = "Background",
			["cat.maintenance"] = "Maintenance",
			["registry.title"] = "Tweaks & Registry",
			["registry.subtitle"] = "Performance, latency and Windows behavior controls with per-tweak restore.",
			["registry.search"] = "Search tweaks...",
			["registry.apply"] = "APPLY",
			["registry.undo"] = "UNDO",
			["registry.applied"] = "Applied",
			["registry.notapplied"] = "Available",
			["registry.restart"] = "RESTART",
			["registry.applyrecommended"] = "APPLY RECOMMENDED",
			["registry.note"] = "AKZ backs up every supported registry value before changing it.",
			["registry.note2"] = "Advanced tweaks are never included blindly in the recommended profile. If Windows does not support a setting, AKZ leaves the rest of the system untouched.",
			["registry.noresults"] = "No tweaks match this filter.",
			["registry.done"] = "Tweaks applied:",
			["apps.title"] = "Apps Uninstaller",
			["apps.subtitle"] = "Desktop + Microsoft Store apps, classified before you remove anything.",
			["apps.search"] = "Search installed apps...",
			["apps.refresh"] = "REFRESH",
			["apps.uninstall"] = "UNINSTALL",
			["apps.locked"] = "PROTECTED",
			["apps.confirm"] = "Uninstall {0}?",
			["apps.count"] = "Showing {0} of {1} detected apps",
			["apps.loading"] = "Scanning desktop and Microsoft Store apps...",
			["apps.info"] = "AKZ labels Windows components instead of pretending every preinstalled app is junk. Protected shell/security components cannot be removed from here.",
			["apps.recommended"] = "Safe if unused",
			["apps.optional"] = "Optional",
			["apps.windows"] = "Windows component",
			["apps.protected"] = "Protected",
			["apps.windowswarning"] = "This app is part of Windows. Remove it only if you know you do not use it.",
			["apps.failed"] = "Could not start the uninstall operation.",
			["gaming.title"] = "Gaming & Low Latency",
			["gaming.subtitle"] = "Gaming profiles plus input/UI responsiveness controls. No fake HPET/Nagle magic.",
			["gaming.quick"] = "AKZ Gaming Profile",
			["gaming.quick.desc"] = "Game Mode, capture controls, lighter visuals and the AKZ performance power profile.",
			["gaming.apply"] = "APPLY GAMING PROFILE",
			["gaming.latency"] = "AKZ Low Latency Profile",
			["gaming.latency.desc"] = "Adds mouse acceleration off, fastest keyboard repeat and UI delay reductions to the gaming profile.",
			["gaming.latency.apply"] = "APPLY LOW LATENCY",
			["gaming.active"] = "Included gaming / latency controls",
			["gaming.result"] = "Applied:",
			["gaming.xtreme"] = "AKZ XTREME FPS",
			["gaming.xtreme.desc"] = "Maximum-performance profile: competitive tweaks, MMCSS gaming scheduling, background suppression and aggressive AKZ power tuning. Higher heat/power use is expected.",
			["gaming.xtreme.apply"] = "APPLY XTREME FPS",
			["gaming.xtremeplus"] = "AKZ XTREME+ FPS",
			["gaming.xtremeplus.desc"] = "Maximum profile: XTREME plus deeper background/UI suppression and benchmark-focused QoS tuning. Security stays enabled.",
			["gaming.xtremeplus.apply"] = "APPLY XTREME+ FPS",
			["gaming.focus.title"] = "Game Focus Mode",
			["gaming.focus.desc"] = "Automatically raises the selected game to High priority and lowers a small allow-list of background apps while the game is running.",
			["gaming.focus.target"] = "Process name (example: cs2.exe)",
			["gaming.focus.enable"] = "ENABLE AUTO FOCUS",
			["gaming.focus.disable"] = "DISABLE AUTO FOCUS",
			["opt.userPresenceQos.name"] = "Disable inactivity QoS downshift",
			["opt.userPresenceQos.desc"] = "Prevents Windows from lowering foreground QoS after user inactivity. Useful for unattended benchmarks; increases power use.",
			["cleanup.title"] = "Deep Cleanup",
			["cleanup.subtitle"] = "Clean rebuildable caches and temporary files by category.",
			["cleanup.privacy.title"] = "ACCOUNT-SAFE CLEANUP",
			["cleanup.privacy.desc"] = "AKZ does not delete browser passwords, cookies, saved logins, browser profiles, account tokens, documents or personal folders. Locked files are skipped.",
			["cleanup.total"] = "TOTAL DETECTED",
			["cleanup.scan"] = "RESCAN",
			["cleanup.cleanselected"] = "CLEAN SELECTED",
			["cleanup.confirm"] = "Clean the selected categories? Files currently in use will be skipped.",
			["cleanup.done"] = "Cleanup complete. Removed approximately {0}.",
			["tools.title"] = "System Tools",
			["tools.subtitle"] = "Useful Windows repair, network and settings shortcuts in one place.",
			["tools.network"] = "Network",
			["tools.repair"] = "Repair & shell",
			["tools.shortcuts"] = "Windows shortcuts",
			["tools.flushdns"] = "Flush DNS cache",
			["tools.winsock"] = "Reset Winsock",
			["tools.tcp"] = "Reset TCP/IP",
			["tools.sfc"] = "Run SFC /scannow",
			["tools.dism"] = "Run DISM RestoreHealth",
			["tools.explorer"] = "Restart Explorer",
			["tools.taskmgr"] = "Task Manager",
			["tools.startup"] = "Startup Apps",
			["tools.graphics"] = "Graphics Settings",
			["tools.gamemode"] = "Game Mode Settings",
			["tools.temp"] = "Open Temp Folder",
			["tools.adminnote"] = "Winsock, TCP/IP, SFC and DISM request administrator rights. Network resets can require a restart.",
			["tools.failed"] = "Windows could not start this action.",
			["recovery.title"] = "Recovery",
			["recovery.subtitle"] = "Undo AKZ optimizations and restore previous values.",
			["recovery.undoall"] = "UNDO ALL SUPPORTED OPTIMIZATIONS",
			["recovery.info"] = "AKZ stores registry backups locally before supported changes.",
			["settings.title"] = "Settings",
			["settings.subtitle"] = "Language, branding and application behavior.",
			["settings.language"] = "Language",
			["settings.language.desc"] = "Switch instantly between English and Romanian.",
			["settings.about"] = "About",
			["settings.version"] = "AKZ Fusion • Windows System Suite • Windows 10/11 • x64",
			["settings.safety"] = "AKZ safety model",
			["settings.safety.desc"] = "Safe/recommended tweaks are separated from advanced ones. Registry changes use backups by default; Expert Override can force changes without them. Cleanup avoids account/session data and protected Windows apps stay blocked.",
			["opt.gameMode.name"] = "Windows Game Mode",
			["opt.gameMode.desc"] = "Enables the Windows Game Mode toggle used by the operating system for gaming workloads.",
			["opt.gameDvr.name"] = "Disable Game DVR background capture",
			["opt.gameDvr.desc"] = "Stops background Game DVR capture. Xbox recording/capture features can be affected.",
			["opt.gameBarController.name"] = "Disable Game Bar controller trigger",
			["opt.gameBarController.desc"] = "Stops a controller Xbox button from opening Game Bar.",
			["opt.gameBarPanel.name"] = "Disable Game Bar startup panel",
			["opt.gameBarPanel.desc"] = "Hides the Game Bar startup panel. Optional UI cleanup.",
			["opt.mouseAccel.name"] = "Raw-feel mouse profile",
			["opt.mouseAccel.desc"] = "Disables Windows pointer acceleration thresholds for more consistent mouse movement. Does not change game raw-input behavior.",
			["opt.keyboardResponse.name"] = "Fast keyboard repeat",
			["opt.keyboardResponse.desc"] = "Sets the shortest repeat delay and fastest Windows key repeat rate.",
			["opt.mouseHover.name"] = "Fast mouse hover response",
			["opt.mouseHover.desc"] = "Reduces Windows hover delay for menus/tooltips. Optional because some users prefer the default delay.",
			["opt.menu.name"] = "AKZ Fast Menus",
			["opt.menu.desc"] = "Reduces the Windows menu display delay for a snappier desktop interface.",
			["opt.startupDelay.name"] = "Remove startup-app delay",
			["opt.startupDelay.desc"] = "Removes the Explorer delay/idle wait before normal startup apps are launched after sign-in.",
			["opt.transparency.name"] = "Disable transparency",
			["opt.transparency.desc"] = "Turns off Windows transparency effects to reduce non-essential composition work.",
			["opt.taskbarAnimations.name"] = "Disable taskbar animations",
			["opt.taskbarAnimations.desc"] = "Removes taskbar animation effects for a more immediate UI response.",
			["opt.windowAnimations.name"] = "Disable minimize/maximize animations",
			["opt.windowAnimations.desc"] = "Disables window minimize/maximize animations. Sign-out/restart may be needed.",
			["opt.aeroPeek.name"] = "Disable Aero Peek",
			["opt.aeroPeek.desc"] = "Disables the desktop Peek visual effect.",
			["opt.listviewAlpha.name"] = "Disable list selection fade",
			["opt.listviewAlpha.desc"] = "Removes alpha/fade effects used for Explorer list selection.",
			["opt.listviewShadow.name"] = "Disable icon label shadows",
			["opt.listviewShadow.desc"] = "Removes Explorer desktop label shadows for a lighter visual profile.",
			["opt.windowsSuggestions.name"] = "Disable Windows suggestions",
			["opt.windowsSuggestions.desc"] = "Disables several suggestion/content-delivery prompts for the current user.",
			["opt.setupSuggestions.name"] = "Disable finish-setup suggestions",
			["opt.setupSuggestions.desc"] = "Stops the recurring Windows 'finish setting up your device' engagement prompt for the current user.",
			["opt.feedback.name"] = "Reduce feedback prompts",
			["opt.feedback.desc"] = "Disables the scheduled Windows feedback prompt frequency value for the current user.",
			["opt.backgroundApps.name"] = "Disable Store apps in background",
			["opt.backgroundApps.desc"] = "Advanced: prevents supported Store apps from running in the background. Can affect notifications and sync.",
			["opt.webSearch.name"] = "Disable web suggestions in Windows Search",
			["opt.webSearch.desc"] = "Advanced: suppresses web suggestions in the Windows search box for the current user policy scope.",
			["opt.searchHighlights.name"] = "Disable Search highlights",
			["opt.searchHighlights.desc"] = "Turns off dynamic Search highlights where supported by the installed Windows build.",
			["opt.widgets.name"] = "Hide Widgets taskbar button",
			["opt.widgets.desc"] = "Hides the Windows 11 Widgets button. This does not uninstall the component.",
			["opt.chat.name"] = "Hide Chat taskbar button",
			["opt.chat.desc"] = "Hides the legacy Windows Chat/Teams taskbar button where present.",
			["opt.copilotButton.name"] = "Hide Copilot taskbar button",
			["opt.copilotButton.desc"] = "Hides the Copilot taskbar button on Windows builds that expose this setting.",
			["opt.edgeStartupBoost.name"] = "Disable Edge Startup Boost",
			["opt.edgeStartupBoost.desc"] = "Advanced: prevents Microsoft Edge Startup Boost from preloading background processes. Can make the first Edge launch slower.",
			["opt.advertisingId.name"] = "Disable Windows advertising ID",
			["opt.advertisingId.desc"] = "Turns off the per-user advertising ID used for personalized app advertising.",
			["opt.tailoredExperiences.name"] = "Disable tailored experiences",
			["opt.tailoredExperiences.desc"] = "Turns off personalized tips and experiences based on diagnostic data.",
			["opt.lockScreenTips.name"] = "Disable lock-screen tips",
			["opt.lockScreenTips.desc"] = "Disables rotating lock-screen suggestions and overlays for the current user.",
			["opt.silentApps.name"] = "Disable silent app suggestions",
			["opt.silentApps.desc"] = "Stops supported Content Delivery Manager silent app suggestions for the current user.",
			["opt.showExtensions.name"] = "Always show file extensions",
			["opt.showExtensions.desc"] = "Shows known file extensions in Explorer. Useful for power users and safer file inspection.",
			["opt.thisPcLaunch.name"] = "Open Explorer to This PC",
			["opt.thisPcLaunch.desc"] = "Changes Explorer home target from Home/Quick Access to This PC.",
			["opt.disableShake.name"] = "Disable Aero Shake",
			["opt.disableShake.desc"] = "Prevents accidental window minimization when a title bar is shaken.",
			["opt.edgeBackground.name"] = "Disable Edge background mode",
			["opt.edgeBackground.desc"] = "Advanced: asks Edge not to keep background processes running after the browser closes.",
			["opt.chromeBackground.name"] = "Disable Chrome background mode",
			["opt.chromeBackground.desc"] = "Advanced: asks Chrome not to keep background apps running after the browser closes.",
			["opt.hags.name"] = "Enable Hardware-accelerated GPU scheduling",
			["opt.hags.desc"] = "Advanced: enables HAGS where Windows, GPU and driver support it. Restart required; benchmark before/after.",
			["opt.powerThrottling.name"] = "Disable Windows power throttling",
			["opt.powerThrottling.desc"] = "Advanced desktop tweak: disables OS power throttling. Not recommended for battery-focused laptops.",
			["opt.consumerFeatures.name"] = "Disable Windows consumer features",
			["opt.consumerFeatures.desc"] = "Advanced policy that reduces consumer app suggestions. Administrator rights and restart may be required.",
			["opt.mmcssResponsiveness.name"] = "MMCSS gaming responsiveness",
			["opt.mmcssResponsiveness.desc"] = "Reduces CPU reservation for low-priority work to 10% while keeping MMCSS enabled. Advanced gaming scheduling tweak.",
			["opt.mmcssGames.name"] = "MMCSS Games high scheduling",
			["opt.mmcssGames.desc"] = "Sets the Windows MMCSS Games task to High scheduling priority for supported games and multimedia workloads.",
			["opt.power.name"] = "AKZ Ultimate Performance",
			["opt.power.desc"] = "Creates and activates an AKZ-branded Ultimate Performance power plan on supported desktop PCs.",
			["opt.visual.name"] = "AKZ Visual Performance",
			["opt.visual.desc"] = "Legacy combined visual profile retained for older backups."
		};
	}

	private static Dictionary<string, string> BuildRomanian()
	{
		return new Dictionary<string, string>
		{
			["app.subtitle"] = "Performanta • Latenta • Curatare • Control",
			["nav.dashboard"] = "Panou principal",
			["nav.registry"] = "Tweak-uri & Registry",
			["nav.apps"] = "Dezinstalare aplicatii",
			["nav.gaming"] = "Gaming & Latenta",
			["nav.cleanup"] = "Curatare avansata",
			["nav.services"] = "Servicii Windows",
			["nav.startup"] = "Manager pornire",
			["nav.processes"] = "Procese & Focus",
			["nav.network"] = "Centru retea",
			["nav.hardware"] = "Monitor hardware",
			["nav.profiles"] = "Profiluri",
			["nav.privacy"] = "Confidentialitate",
			["nav.recommend"] = "Recomandari",
			["nav.activity"] = "Activitate",
			["nav.tools"] = "Unelte sistem",
			["nav.recovery"] = "Recuperare",
			["nav.settings"] = "Setari",
			["status.online"] = "SISTEM ONLINE",
			["common.all"] = "Toate categoriile",
			["group.gaming"] = "Gaming",
			["group.input"] = "Input / Latenta",
			["group.startup"] = "Pornire",
			["group.visual"] = "Vizual",
			["group.background"] = "Fundal",
			["group.explorer"] = "Explorer / UI",
			["group.power"] = "Energie",
			["group.privacy"] = "Confidentialitate",
			["group.graphics"] = "Grafica",
			["dashboard.title"] = "Panou principal",
			["dashboard.subtitle"] = "Analizeaza, optimizeaza si restaureaza PC-ul cu Windows.",
			["dashboard.score"] = "SCOR PERFORMANTA AKZ",
			["dashboard.quick"] = "AKZ Quick Optimize",
			["dashboard.quick.desc"] = "Aplica profilul recomandat sigur, cu backup registry si modificari reversibile.",
			["dashboard.optimize"] = "OPTIMIZEAZA",
			["dashboard.rescan"] = "RESCANEAZA",
			["dashboard.details"] = "DETALII SCANARE",
			["dashboard.points"] = "DETALIERE PUNCTAJ",
			["dashboard.hardware"] = "PREZENTARE SISTEM",
			["dashboard.noissues"] = "Nu sunt probleme recomandate",
			["dashboard.oneissue"] = "1 element necesita atentie",
			["dashboard.issues"] = "{0} elemente necesita atentie",
			["dashboard.great"] = "PC-ul este intr-o stare foarte buna",
			["dashboard.canopt"] = "PC-ul poate fi optimizat",
			["dashboard.recommended"] = "Optimizare recomandata",
			["dashboard.attention"] = "PC-ul necesita atentie",
			["cat.startup"] = "Pornire",
			["cat.storage"] = "Stocare",
			["cat.gaming"] = "Gaming",
			["cat.input"] = "Input / Latenta",
			["cat.power"] = "Energie",
			["cat.visual"] = "Vizual",
			["cat.background"] = "Fundal",
			["cat.maintenance"] = "Mentenanta",
			["registry.title"] = "Tweak-uri & Registry",
			["registry.subtitle"] = "Control pentru performanta, latenta si comportamentul Windows, cu restore individual.",
			["registry.search"] = "Cauta tweak-uri...",
			["registry.apply"] = "APLICA",
			["registry.undo"] = "RESTAUREAZA",
			["registry.applied"] = "Aplicat",
			["registry.notapplied"] = "Disponibil",
			["registry.restart"] = "RESTART",
			["registry.applyrecommended"] = "APLICA RECOMANDATE",
			["registry.note"] = "AKZ face backup fiecarui registru suportat inainte sa il modifice.",
			["registry.note2"] = "Tweak-urile Advanced nu sunt incluse orbeste in profilul recomandat. Setarile nesuportate de versiunea ta de Windows nu blocheaza restul aplicatiei.",
			["registry.noresults"] = "Niciun tweak nu corespunde filtrului.",
			["registry.done"] = "Tweak-uri aplicate:",
			["apps.title"] = "Dezinstalare aplicatii",
			["apps.subtitle"] = "Aplicatii desktop + Microsoft Store, clasificate inainte sa stergi ceva.",
			["apps.search"] = "Cauta aplicatii...",
			["apps.refresh"] = "REINCARCA",
			["apps.uninstall"] = "DEZINSTALEAZA",
			["apps.locked"] = "PROTEJAT",
			["apps.confirm"] = "Dezinstalezi {0}?",
			["apps.count"] = "Afisate {0} din {1} aplicatii detectate",
			["apps.loading"] = "Scanez aplicatiile desktop si Microsoft Store...",
			["apps.info"] = "AKZ marcheaza componentele Windows in loc sa pretinda ca orice aplicatie preinstalata este inutila. Componentele critice de shell/securitate sunt blocate aici.",
			["apps.recommended"] = "Sigur daca nu-l folosesti",
			["apps.optional"] = "Optional",
			["apps.windows"] = "Componenta Windows",
			["apps.protected"] = "Protejat",
			["apps.windowswarning"] = "Aplicatia face parte din Windows. Sterge-o doar daca stii ca nu o folosesti.",
			["apps.failed"] = "Nu am putut porni dezinstalarea.",
			["gaming.title"] = "Gaming & Low Latency",
			["gaming.subtitle"] = "Profile de gaming si raspuns input/UI. Fara tweak-uri placebo HPET/Nagle.",
			["gaming.quick"] = "Profil AKZ Gaming",
			["gaming.quick.desc"] = "Game Mode, control captura, efecte vizuale mai usoare si profil de energie AKZ.",
			["gaming.apply"] = "APLICA PROFIL GAMING",
			["gaming.latency"] = "Profil AKZ Low Latency",
			["gaming.latency.desc"] = "Adauga mouse acceleration off, keyboard repeat rapid si reduceri de delay UI peste profilul gaming.",
			["gaming.latency.apply"] = "APLICA LOW LATENCY",
			["gaming.active"] = "Controale incluse pentru gaming / latenta",
			["gaming.result"] = "Aplicate:",
			["gaming.xtreme"] = "AKZ XTREME FPS",
			["gaming.xtreme.desc"] = "Profil de performanta maxima: tweak-uri competitive, scheduling MMCSS pentru gaming, reducere procese de fundal si profil AKZ de energie agresiv. Temperatura si consumul pot creste.",
			["gaming.xtreme.apply"] = "APLICA XTREME FPS",
			["gaming.xtremeplus"] = "AKZ XTREME+ FPS",
			["gaming.xtremeplus.desc"] = "Profil maxim: XTREME plus reducere mai agresiva a proceselor/UI de fundal si QoS orientat spre benchmark. Securitatea ramane activa.",
			["gaming.xtremeplus.apply"] = "APLICA XTREME+ FPS",
			["gaming.focus.title"] = "Mod Focus Joc",
			["gaming.focus.desc"] = "Ridica automat jocul selectat la prioritate High si coboara cateva aplicatii de fundal permise cat timp jocul ruleaza.",
			["gaming.focus.target"] = "Nume proces (exemplu: cs2.exe)",
			["gaming.focus.enable"] = "ACTIVEAZA AUTO FOCUS",
			["gaming.focus.disable"] = "DEZACTIVEAZA AUTO FOCUS",
			["opt.userPresenceQos.name"] = "Dezactiveaza reducerea QoS la inactivitate",
			["opt.userPresenceQos.desc"] = "Impiedica Windows sa reduca QoS-ul aplicatiei foreground dupa inactivitate. Util la benchmark-uri nesupravegheate; creste consumul.",
			["cleanup.title"] = "Curatare avansata",
			["cleanup.subtitle"] = "Curata cache-uri regenerabile si fisiere temporare pe categorii.",
			["cleanup.privacy.title"] = "CURATARE SIGURA PENTRU CONTURI",
			["cleanup.privacy.desc"] = "AKZ nu sterge parole din browser, cookies, sesiuni/login-uri salvate, profile de browser, token-uri de cont, documente sau foldere personale. Fisierele folosite sunt sarite.",
			["cleanup.total"] = "TOTAL DETECTAT",
			["cleanup.scan"] = "RESCANEAZA",
			["cleanup.cleanselected"] = "CURATA SELECTATE",
			["cleanup.confirm"] = "Cureti categoriile selectate? Fisierele folosite vor fi sarite.",
			["cleanup.done"] = "Curatare terminata. Eliminat aproximativ {0}.",
			["tools.title"] = "Unelte sistem",
			["tools.subtitle"] = "Reparatii Windows, retea si scurtaturi utile intr-un singur loc.",
			["tools.network"] = "Retea",
			["tools.repair"] = "Reparatie & shell",
			["tools.shortcuts"] = "Scurtaturi Windows",
			["tools.flushdns"] = "Goleste cache DNS",
			["tools.winsock"] = "Reset Winsock",
			["tools.tcp"] = "Reset TCP/IP",
			["tools.sfc"] = "Ruleaza SFC /scannow",
			["tools.dism"] = "Ruleaza DISM RestoreHealth",
			["tools.explorer"] = "Restart Explorer",
			["tools.taskmgr"] = "Task Manager",
			["tools.startup"] = "Aplicatii Startup",
			["tools.graphics"] = "Setari grafice",
			["tools.gamemode"] = "Setari Game Mode",
			["tools.temp"] = "Deschide Temp",
			["tools.adminnote"] = "Winsock, TCP/IP, SFC si DISM cer drepturi de administrator. Resetarile de retea pot necesita restart.",
			["tools.failed"] = "Windows nu a putut porni actiunea.",
			["recovery.title"] = "Recuperare",
			["recovery.subtitle"] = "Anuleaza optimizarile AKZ si restaureaza valorile anterioare.",
			["recovery.undoall"] = "ANULEAZA TOATE OPTIMIZARILE SUPORTATE",
			["recovery.info"] = "AKZ salveaza backup-uri registry local inainte de modificarile suportate.",
			["settings.title"] = "Setari",
			["settings.subtitle"] = "Limba, branding si comportamentul aplicatiei.",
			["settings.language"] = "Limba",
			["settings.language.desc"] = "Schimba instant intre English si Romana.",
			["settings.about"] = "Despre",
			["settings.version"] = "AKZ Fusion • Windows System Suite • Windows 10/11 • x64",
			["settings.safety"] = "Model de siguranta AKZ",
			["settings.safety.desc"] = "Tweak-urile sigure/recomandate sunt separate de cele Advanced. Registry are backup, cleanup-ul evita datele de cont/sesiune, iar componentele Windows protejate sunt blocate la uninstall.",
			["opt.gameMode.name"] = "Windows Game Mode",
			["opt.gameMode.desc"] = "Activeaza Game Mode din Windows pentru workload-uri de gaming.",
			["opt.gameDvr.name"] = "Dezactiveaza captura Game DVR",
			["opt.gameDvr.desc"] = "Opreste captura Game DVR in fundal. Functiile de recording Xbox pot fi afectate.",
			["opt.gameBarController.name"] = "Dezactiveaza trigger-ul Game Bar de pe controller",
			["opt.gameBarController.desc"] = "Opreste butonul Xbox de pe controller sa deschida Game Bar.",
			["opt.gameBarPanel.name"] = "Dezactiveaza panoul de start Game Bar",
			["opt.gameBarPanel.desc"] = "Ascunde panoul de pornire Game Bar. Curatare UI optionala.",
			["opt.mouseAccel.name"] = "Profil mouse fara acceleratie",
			["opt.mouseAccel.desc"] = "Dezactiveaza pragurile de acceleratie Windows pentru miscare mai consistenta. Nu schimba raw input-ul jocurilor.",
			["opt.keyboardResponse.name"] = "Keyboard repeat rapid",
			["opt.keyboardResponse.desc"] = "Seteaza delay-ul minim si viteza maxima de repetare a tastelor in Windows.",
			["opt.mouseHover.name"] = "Mouse hover rapid",
			["opt.mouseHover.desc"] = "Reduce delay-ul de hover pentru meniuri/tooltips. Optional fiindca unii prefera delay-ul standard.",
			["opt.menu.name"] = "AKZ Fast Menus",
			["opt.menu.desc"] = "Reduce delay-ul meniurilor Windows pentru o interfata mai rapida.",
			["opt.startupDelay.name"] = "Elimina delay-ul aplicatiilor Startup",
			["opt.startupDelay.desc"] = "Elimina intarzierea/asteptarea idle folosita de Explorer inainte sa porneasca aplicatiile dupa logare.",
			["opt.transparency.name"] = "Dezactiveaza transparenta",
			["opt.transparency.desc"] = "Opreste efectele de transparenta Windows si reduce compozitia vizuala neesentiala.",
			["opt.taskbarAnimations.name"] = "Dezactiveaza animatiile taskbar",
			["opt.taskbarAnimations.desc"] = "Elimina animatiile taskbar pentru raspuns UI mai imediat.",
			["opt.windowAnimations.name"] = "Dezactiveaza animatiile minimize/maximize",
			["opt.windowAnimations.desc"] = "Opreste animatiile ferestrelor. Poate necesita sign-out/restart.",
			["opt.aeroPeek.name"] = "Dezactiveaza Aero Peek",
			["opt.aeroPeek.desc"] = "Opreste efectul vizual Peek pentru desktop.",
			["opt.listviewAlpha.name"] = "Dezactiveaza fade-ul selectiei",
			["opt.listviewAlpha.desc"] = "Elimina efectul alpha/fade la selectii in Explorer.",
			["opt.listviewShadow.name"] = "Dezactiveaza umbrele textului iconitelor",
			["opt.listviewShadow.desc"] = "Elimina umbrele etichetelor de pe desktop pentru profil vizual mai usor.",
			["opt.windowsSuggestions.name"] = "Dezactiveaza sugestiile Windows",
			["opt.windowsSuggestions.desc"] = "Opreste mai multe prompturi de sugestii/content delivery pentru utilizatorul curent.",
			["opt.setupSuggestions.name"] = "Dezactiveaza sugestiile Finish setup",
			["opt.setupSuggestions.desc"] = "Opreste promptul Windows de finalizare a configurarii dispozitivului.",
			["opt.feedback.name"] = "Reduce prompturile de feedback",
			["opt.feedback.desc"] = "Dezactiveaza frecventa prompturilor Windows Feedback pentru utilizatorul curent.",
			["opt.backgroundApps.name"] = "Dezactiveaza aplicatiile Store in fundal",
			["opt.backgroundApps.desc"] = "Advanced: opreste aplicatiile Store suportate sa ruleze in fundal. Poate afecta notificari si sincronizare.",
			["opt.webSearch.name"] = "Dezactiveaza sugestiile web din Windows Search",
			["opt.webSearch.desc"] = "Advanced: ascunde sugestiile web din Windows Search pentru utilizatorul curent.",
			["opt.searchHighlights.name"] = "Dezactiveaza Search highlights",
			["opt.searchHighlights.desc"] = "Opreste continutul dinamic Search highlights unde versiunea Windows suporta setarea.",
			["opt.widgets.name"] = "Ascunde Widgets din taskbar",
			["opt.widgets.desc"] = "Ascunde butonul Widgets din Windows 11 fara sa dezinstaleze componenta.",
			["opt.chat.name"] = "Ascunde Chat din taskbar",
			["opt.chat.desc"] = "Ascunde vechiul buton Chat/Teams unde exista.",
			["opt.copilotButton.name"] = "Ascunde Copilot din taskbar",
			["opt.copilotButton.desc"] = "Ascunde butonul Copilot pe versiunile Windows care expun setarea.",
			["opt.edgeStartupBoost.name"] = "Dezactiveaza Edge Startup Boost",
			["opt.edgeStartupBoost.desc"] = "Advanced: opreste preincarcarea proceselor Edge. Prima pornire Edge poate deveni mai lenta.",
			["opt.advertisingId.name"] = "Dezactiveaza ID-ul de reclame Windows",
			["opt.advertisingId.desc"] = "Opreste ID-ul de publicitate per utilizator folosit pentru reclame personalizate in aplicatii.",
			["opt.tailoredExperiences.name"] = "Dezactiveaza experientele personalizate",
			["opt.tailoredExperiences.desc"] = "Opreste sfaturi si experiente personalizate pe baza datelor de diagnostic.",
			["opt.lockScreenTips.name"] = "Dezactiveaza sfaturile de pe lock screen",
			["opt.lockScreenTips.desc"] = "Opreste sugestiile si overlay-urile rotative de pe ecranul de blocare.",
			["opt.silentApps.name"] = "Dezactiveaza sugestiile silent de aplicatii",
			["opt.silentApps.desc"] = "Opreste sugestiile de aplicatii suportate de Content Delivery Manager pentru utilizatorul curent.",
			["opt.showExtensions.name"] = "Arata mereu extensiile fisierelor",
			["opt.showExtensions.desc"] = "Afiseaza extensiile cunoscute in Explorer, util pentru power users si verificarea fisierelor.",
			["opt.thisPcLaunch.name"] = "Deschide Explorer in This PC",
			["opt.thisPcLaunch.desc"] = "Schimba destinatia de pornire Explorer din Home/Quick Access in This PC.",
			["opt.disableShake.name"] = "Dezactiveaza Aero Shake",
			["opt.disableShake.desc"] = "Previne minimizarea accidentala a ferestrelor cand misti rapid bara de titlu.",
			["opt.edgeBackground.name"] = "Dezactiveaza Edge in fundal",
			["opt.edgeBackground.desc"] = "Advanced: cere Edge sa nu tina procese in fundal dupa inchiderea browserului.",
			["opt.chromeBackground.name"] = "Dezactiveaza Chrome in fundal",
			["opt.chromeBackground.desc"] = "Advanced: cere Chrome sa nu tina aplicatii in fundal dupa inchiderea browserului.",
			["opt.hags.name"] = "Activeaza Hardware-accelerated GPU scheduling",
			["opt.hags.desc"] = "Advanced: activeaza HAGS unde Windows, placa video si driverul suporta. Necesita restart; testeaza inainte/dupa.",
			["opt.powerThrottling.name"] = "Dezactiveaza Windows power throttling",
			["opt.powerThrottling.desc"] = "Tweak Advanced pentru desktop: dezactiveaza power throttling. Nu este recomandat pentru autonomie pe laptop.",
			["opt.consumerFeatures.name"] = "Dezactiveaza Windows consumer features",
			["opt.consumerFeatures.desc"] = "Politica Advanced care reduce sugestiile de aplicatii consumer. Poate cere administrator si restart.",
			["opt.mmcssResponsiveness.name"] = "MMCSS gaming responsiveness",
			["opt.mmcssResponsiveness.desc"] = "Reduce rezerva CPU pentru task-uri low-priority la 10%, pastrand MMCSS activ. Tweak Advanced pentru scheduling gaming.",
			["opt.mmcssGames.name"] = "MMCSS Games high scheduling",
			["opt.mmcssGames.desc"] = "Seteaza task-ul Windows MMCSS Games pe scheduling High pentru jocurile si workload-urile compatibile.",
			["opt.power.name"] = "AKZ Ultimate Performance",
			["opt.power.desc"] = "Creeaza si activeaza un plan Ultimate Performance AKZ pe desktop-uri suportate.",
			["opt.visual.name"] = "AKZ Visual Performance",
			["opt.visual.desc"] = "Profil vizual legacy pastrat pentru backup-uri vechi."
		};
	}
}
