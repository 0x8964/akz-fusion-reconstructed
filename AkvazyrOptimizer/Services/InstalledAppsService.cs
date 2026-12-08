using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using AkvazyrOptimizer.Models;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public class InstalledAppsService
{
	public List<InstalledApp> GetInstalledApps()
	{
		Dictionary<string, InstalledApp> dictionary = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
		ReadHive(RegistryHive.LocalMachine, RegistryView.Registry64, dictionary);
		ReadHive(RegistryHive.LocalMachine, RegistryView.Registry32, dictionary);
		ReadHive(RegistryHive.CurrentUser, RegistryView.Default, dictionary);
		foreach (InstalledApp item in ReadStoreApps())
		{
			dictionary["STORE|" + item.PackageFullName] = item;
		}
		return (from x in dictionary.Values
			orderby x.Safety, x.Name
			select x).ToList();
	}

	public bool StartUninstall(InstalledApp app)
	{
		if (!app.CanUninstall || app.Safety == AppSafety.Protected)
		{
			return false;
		}
		if (app.Source == AppSource.MicrosoftStore)
		{
			return StartStoreUninstall(app);
		}
		string text = ((!string.IsNullOrWhiteSpace(app.UninstallString)) ? app.UninstallString : app.QuietUninstallString);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		try
		{
			string fileName;
			string arguments;
			if (text.StartsWith("\""))
			{
				int num = text.IndexOf('"', 1);
				if (num < 1)
				{
					return false;
				}
				fileName = text.Substring(1, num - 1);
				arguments = text.Substring(num + 1).Trim();
			}
			else
			{
				int num2 = text.IndexOf(' ');
				fileName = ((num2 > 0) ? text.Substring(0, num2) : text);
				arguments = ((num2 > 0) ? text.Substring(num2 + 1) : "");
			}
			Process.Start(new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = arguments,
				UseShellExecute = true
			});
			return true;
		}
		catch
		{
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = "cmd.exe",
					Arguments = "/c " + text,
					UseShellExecute = true
				});
				return true;
			}
			catch
			{
				return false;
			}
		}
	}

	private static bool StartStoreUninstall(InstalledApp app)
	{
		try
		{
			string text = app.PackageFullName.Replace("'", "''");
			Process.Start(new ProcessStartInfo
			{
				FileName = "powershell.exe",
				Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Remove-AppxPackage -Package '" + text + "'\"",
				UseShellExecute = true
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static IEnumerable<InstalledApp> ReadStoreApps()
	{
		List<InstalledApp> list = new List<InstalledApp>();
		try
		{
			string text = "Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.IsResourcePackage } | Select-Object Name,PackageFullName,Publisher,Version,NonRemovable | ConvertTo-Json -Compress";
			using Process process = Process.Start(new ProcessStartInfo
			{
				FileName = "powershell.exe",
				Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + text + "\"",
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			});
			string text2 = process.StandardOutput.ReadToEnd();
			process.WaitForExit(8000);
			if (string.IsNullOrWhiteSpace(text2))
			{
				return list;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(text2);
			foreach (JsonElement item in (IEnumerable<JsonElement>)((jsonDocument.RootElement.ValueKind == JsonValueKind.Array) ? jsonDocument.RootElement.EnumerateArray().ToArray() : new JsonElement[1] { jsonDocument.RootElement }))
			{
				string text3 = Get(item, "Name");
				if (!string.IsNullOrWhiteSpace(text3))
				{
					bool flag = item.TryGetProperty("NonRemovable", out var value) && value.ValueKind == JsonValueKind.True;
					InstalledApp installedApp = new InstalledApp
					{
						Name = FriendlyStoreName(text3),
						Publisher = Get(item, "Publisher"),
						Version = Get(item, "Version"),
						PackageFullName = Get(item, "PackageFullName"),
						Source = AppSource.MicrosoftStore,
						CanUninstall = !flag
					};
					installedApp.Safety = Classify(installedApp, text3, flag);
					if (installedApp.Safety == AppSafety.Protected)
					{
						installedApp.CanUninstall = false;
					}
					list.Add(installedApp);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private static string Get(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value))
		{
			return "";
		}
		return value.ToString();
	}

	private static string FriendlyStoreName(string raw)
	{
		return raw switch
		{
			"Microsoft.GamingApp" => "Xbox", 
			"Microsoft.XboxGamingOverlay" => "Xbox Game Bar", 
			"Microsoft.MicrosoftSolitaireCollection" => "Microsoft Solitaire Collection", 
			"Microsoft.WindowsFeedbackHub" => "Feedback Hub", 
			"Microsoft.GetHelp" => "Get Help", 
			"Microsoft.Getstarted" => "Tips / Get Started", 
			"Microsoft.YourPhone" => "Phone Link", 
			"Clipchamp.Clipchamp" => "Clipchamp", 
			"Microsoft.ZuneMusic" => "Media Player / Groove Music", 
			"Microsoft.ZuneVideo" => "Movies & TV", 
			_ => raw.Replace("Microsoft.", ""), 
		};
	}

	private static void ReadHive(RegistryHive hive, RegistryView view, Dictionary<string, InstalledApp> apps)
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(hive, view);
			using RegistryKey registryKey2 = registryKey.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall");
			if (registryKey2 == null)
			{
				return;
			}
			string[] subKeyNames = registryKey2.GetSubKeyNames();
			foreach (string name in subKeyNames)
			{
				try
				{
					using RegistryKey registryKey3 = registryKey2.OpenSubKey(name);
					if (registryKey3 == null)
					{
						continue;
					}
					string text = registryKey3.GetValue("DisplayName")?.ToString() ?? "";
					if (!string.IsNullOrWhiteSpace(text))
					{
						string text2 = registryKey3.GetValue("UninstallString")?.ToString() ?? "";
						string text3 = registryKey3.GetValue("QuietUninstallString")?.ToString() ?? "";
						bool flag = Convert.ToInt32(registryKey3.GetValue("SystemComponent", 0)) == 1;
						long estimatedSizeKb = 0L;
						try
						{
							estimatedSizeKb = Convert.ToInt64(registryKey3.GetValue("EstimatedSize", 0));
						}
						catch
						{
						}
						InstalledApp installedApp = new InstalledApp
						{
							Name = text,
							Publisher = (registryKey3.GetValue("Publisher")?.ToString() ?? ""),
							Version = (registryKey3.GetValue("DisplayVersion")?.ToString() ?? ""),
							UninstallString = text2,
							QuietUninstallString = text3,
							EstimatedSizeKb = estimatedSizeKb,
							IsSystemComponent = flag,
							Source = AppSource.Desktop,
							CanUninstall = (!string.IsNullOrWhiteSpace(text2) || !string.IsNullOrWhiteSpace(text3))
						};
						installedApp.Safety = Classify(installedApp, text, flag);
						if (installedApp.Safety == AppSafety.Protected)
						{
							installedApp.CanUninstall = false;
						}
						string key = $"DESKTOP|{text}|{installedApp.Version}|{installedApp.Publisher}";
						apps[key] = installedApp;
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private static AppSafety Classify(InstalledApp app, string identity, bool protectedFlag)
	{
		string text = $"{identity} {app.Name} {app.Publisher}".ToLowerInvariant();
		string[] source = new string[10] { "windows store", "desktopappinstaller", "shellexperiencehost", "startmenuexperiencehost", "windows.search", "sechealthui", "aad.brokerplugin", "cloudexperiencehost", "lockapp", "windows security" };
		if (protectedFlag || source.Any(text.Contains))
		{
			return AppSafety.Protected;
		}
		if (new string[15]
		{
			"xbox", "clipchamp", "solitaire", "bingnews", "bingweather", "feedbackhub", "gethelp", "getstarted", "people", "zunemusic",
			"zunevideo", "yourphone", "phone link", "msteams", "teams"
		}.Any(text.Contains))
		{
			return AppSafety.Recommended;
		}
		if (app.Source == AppSource.MicrosoftStore || text.Contains("microsoft corporation"))
		{
			return AppSafety.WindowsComponent;
		}
		if (app.CanUninstall)
		{
			return AppSafety.Optional;
		}
		return AppSafety.Unknown;
	}
}
