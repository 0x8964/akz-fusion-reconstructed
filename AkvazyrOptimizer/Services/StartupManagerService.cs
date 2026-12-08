using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AkvazyrOptimizer.Models;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public class StartupManagerService
{
	private sealed class DisabledRecord
	{
		public string Id { get; set; } = "";

		public string Kind { get; set; } = "";

		public string Name { get; set; } = "";

		public string Command { get; set; } = "";

		public string Source { get; set; } = "";

		public string Hive { get; set; } = "";

		public string Path { get; set; } = "";

		public string ValueName { get; set; } = "";

		public string OriginalFile { get; set; } = "";

		public string StoredFile { get; set; } = "";
	}

	private readonly string _disabledFile;

	private readonly string _disabledFolder;

	public StartupManagerService()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_disabledFile = Path.Combine(text, "disabled-startup.json");
		_disabledFolder = Path.Combine(text, "DisabledStartupFiles");
		Directory.CreateDirectory(_disabledFolder);
	}

	public List<StartupItem> GetStartupItems()
	{
		List<StartupItem> list = new List<StartupItem>();
		AddRegistry(list, RegistryHive.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\Run", "HKCU Run");
		AddRegistry(list, RegistryHive.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce", "HKCU RunOnce");
		AddRegistry(list, RegistryHive.LocalMachine, "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", "HKLM Run");
		AddRegistry(list, RegistryHive.LocalMachine, "SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Run", "HKLM Run (32-bit)");
		AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "User Startup folder");
		AddFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Common Startup folder");
		foreach (DisabledRecord item in LoadDisabled())
		{
			list.Add(new StartupItem
			{
				Id = item.Id,
				Name = item.Name,
				Command = item.Command,
				Source = item.Source + " • disabled by AKZ",
				Enabled = false,
				Kind = ((!(item.Kind == "Registry")) ? StartupItemKind.Folder : StartupItemKind.Registry),
				RegistryHive = item.Hive,
				RegistryPath = item.Path,
				RegistryValueName = item.ValueName,
				FilePath = item.OriginalFile
			});
		}
		return list.OrderBy((StartupItem x) => x.Name).ToList();
	}

	public async Task<List<StartupItem>> GetScheduledTasksAsync()
	{
		string text = await RunCapturePowerShellAsync("Get-ScheduledTask | Select-Object TaskName,TaskPath,State | ConvertTo-Json -Compress");
		List<StartupItem> list = new List<StartupItem>();
		if (string.IsNullOrWhiteSpace(text))
		{
			return list;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(text);
			foreach (JsonElement item in (jsonDocument.RootElement.ValueKind == JsonValueKind.Array) ? jsonDocument.RootElement.EnumerateArray().ToList() : new List<JsonElement> { jsonDocument.RootElement })
			{
				string text2 = (item.TryGetProperty("TaskName", out var value) ? (value.GetString() ?? "") : "");
				string text3 = (item.TryGetProperty("TaskPath", out var value2) ? (value2.GetString() ?? "\\") : "\\");
				string text4 = (item.TryGetProperty("State", out var value3) ? value3.ToString() : "Unknown");
				bool flag = text3.StartsWith("\\Microsoft\\", StringComparison.OrdinalIgnoreCase);
				list.Add(new StartupItem
				{
					Id = "task|" + text3 + text2,
					Name = text2,
					Command = text3,
					Source = (flag ? "Microsoft scheduled task" : "Scheduled task"),
					Kind = StartupItemKind.ScheduledTask,
					Enabled = !text4.Equals("Disabled", StringComparison.OrdinalIgnoreCase),
					IsProtected = flag,
					TaskName = text2,
					TaskPath = text3
				});
			}
		}
		catch
		{
		}
		return (from x in list
			orderby x.IsProtected, x.Name
			select x).ToList();
	}

	public (bool ok, string message) SetEnabled(StartupItem item, bool enabled)
	{
		if (item.Kind == StartupItemKind.ScheduledTask)
		{
			return SetTaskEnabled(item, enabled);
		}
		if (!enabled)
		{
			return Disable(item);
		}
		return Enable(item);
	}

	private (bool ok, string message) Disable(StartupItem item)
	{
		if (!item.Enabled)
		{
			return (ok: true, message: "Already disabled.");
		}
		try
		{
			List<DisabledRecord> list = LoadDisabled();
			if (item.Kind == StartupItemKind.Registry)
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey((item.RegistryHive == "HKLM") ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Default);
				using RegistryKey registryKey2 = registryKey.OpenSubKey(item.RegistryPath, writable: true);
				object obj = registryKey2?.GetValue(item.RegistryValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
				if (obj == null)
				{
					return (ok: false, message: "Startup value no longer exists.");
				}
				list.RemoveAll((DisabledRecord x) => x.Id == item.Id);
				list.Add(new DisabledRecord
				{
					Id = item.Id,
					Kind = "Registry",
					Name = item.Name,
					Command = (obj.ToString() ?? item.Command),
					Source = item.Source,
					Hive = item.RegistryHive,
					Path = item.RegistryPath,
					ValueName = item.RegistryValueName
				});
				registryKey2.DeleteValue(item.RegistryValueName, throwOnMissingValue: false);
			}
			else
			{
				if (!File.Exists(item.FilePath))
				{
					return (ok: false, message: "Startup file no longer exists.");
				}
				string text = Path.Combine(_disabledFolder, $"{Guid.NewGuid():N}_{Path.GetFileName(item.FilePath)}");
				File.Move(item.FilePath, text);
				list.RemoveAll((DisabledRecord x) => x.Id == item.Id);
				list.Add(new DisabledRecord
				{
					Id = item.Id,
					Kind = "Folder",
					Name = item.Name,
					Command = item.Command,
					Source = item.Source,
					OriginalFile = item.FilePath,
					StoredFile = text
				});
			}
			SaveDisabled(list);
			return (ok: true, message: "Startup item disabled and saved for restore.");
		}
		catch (UnauthorizedAccessException)
		{
			return (ok: false, message: "Administrator rights are required for this startup item.");
		}
		catch (Exception ex2)
		{
			return (ok: false, message: ex2.Message);
		}
	}

	private (bool ok, string message) Enable(StartupItem item)
	{
		try
		{
			List<DisabledRecord> list = LoadDisabled();
			DisabledRecord disabledRecord = list.FirstOrDefault((DisabledRecord x) => x.Id == item.Id);
			if (disabledRecord == null)
			{
				return (ok: false, message: "AKZ has no disabled backup for this item.");
			}
			if (disabledRecord.Kind == "Registry")
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey((disabledRecord.Hive == "HKLM") ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Default);
				using RegistryKey registryKey2 = registryKey.CreateSubKey(disabledRecord.Path, writable: true);
				registryKey2.SetValue(disabledRecord.ValueName, disabledRecord.Command, RegistryValueKind.String);
			}
			else
			{
				Directory.CreateDirectory(Path.GetDirectoryName(disabledRecord.OriginalFile));
				if (File.Exists(disabledRecord.OriginalFile))
				{
					return (ok: false, message: "A file already exists at the original Startup location.");
				}
				File.Move(disabledRecord.StoredFile, disabledRecord.OriginalFile);
			}
			list.Remove(disabledRecord);
			SaveDisabled(list);
			return (ok: true, message: "Startup item restored.");
		}
		catch (UnauthorizedAccessException)
		{
			return (ok: false, message: "Administrator rights are required for this startup item.");
		}
		catch (Exception ex2)
		{
			return (ok: false, message: ex2.Message);
		}
	}

	private (bool ok, string message) SetTaskEnabled(StartupItem item, bool enabled)
	{
		if (item.IsProtected)
		{
			return (ok: false, message: "Microsoft scheduled tasks are protected in AKZ. Use Task Scheduler manually if you know exactly what you are changing.");
		}
		string value = Ps(item.TaskName);
		string value2 = Ps(item.TaskPath);
		string s = (enabled ? $"Enable-ScheduledTask -TaskName '{value}' -TaskPath '{value2}'" : $"Disable-ScheduledTask -TaskName '{value}' -TaskPath '{value2}'");
		try
		{
			string text = Convert.ToBase64String(Encoding.Unicode.GetBytes(s));
			Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + text)
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			});
			return (ok: true, message: enabled ? "Enable request sent." : "Disable request sent.");
		}
		catch (Exception ex)
		{
			return (ok: false, message: ex.Message);
		}
	}

	private void AddRegistry(List<StartupItem> result, RegistryHive hive, string path, string source)
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path);
			if (registryKey2 != null)
			{
				string[] valueNames = registryKey2.GetValueNames();
				foreach (string text in valueNames)
				{
					string command = registryKey2.GetValue(text, "")?.ToString() ?? "";
					string text2 = ((hive == RegistryHive.LocalMachine) ? "HKLM" : "HKCU");
					result.Add(new StartupItem
					{
						Id = $"reg|{text2}|{path}|{text}",
						Name = text,
						Command = command,
						Source = source,
						Kind = StartupItemKind.Registry,
						Enabled = true,
						RegistryHive = text2,
						RegistryPath = path,
						RegistryValueName = text
					});
				}
			}
		}
		catch
		{
		}
	}

	private static void AddFolder(List<StartupItem> result, string folder, string source)
	{
		try
		{
			if (!Directory.Exists(folder))
			{
				return;
			}
			foreach (string item in Directory.EnumerateFiles(folder))
			{
				result.Add(new StartupItem
				{
					Id = "file|" + item.ToLowerInvariant(),
					Name = Path.GetFileNameWithoutExtension(item),
					Command = item,
					Source = source,
					Kind = StartupItemKind.Folder,
					Enabled = true,
					FilePath = item
				});
			}
		}
		catch
		{
		}
	}

	private List<DisabledRecord> LoadDisabled()
	{
		try
		{
			return File.Exists(_disabledFile) ? (JsonSerializer.Deserialize<List<DisabledRecord>>(File.ReadAllText(_disabledFile)) ?? new List<DisabledRecord>()) : new List<DisabledRecord>();
		}
		catch
		{
			return new List<DisabledRecord>();
		}
	}

	private void SaveDisabled(List<DisabledRecord> records)
	{
		try
		{
			File.WriteAllText(_disabledFile, JsonSerializer.Serialize(records, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	private static string Ps(string value)
	{
		return value.Replace("'", "''");
	}

	private static async Task<string> RunCapturePowerShellAsync(string script)
	{
		_ = 1;
		try
		{
			string text = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
			ProcessStartInfo startInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + text)
			{
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			};
			using Process p = Process.Start(startInfo);
			string output = await p.StandardOutput.ReadToEndAsync();
			await p.WaitForExitAsync();
			return output;
		}
		catch
		{
			return "";
		}
	}
}
