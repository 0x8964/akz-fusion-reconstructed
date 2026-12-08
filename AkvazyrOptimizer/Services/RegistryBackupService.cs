using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public class RegistryBackupService
{
	private class RegistryBackupData
	{
		public string TweakId { get; set; } = "";

		public string Hive { get; set; } = "";

		public string Path { get; set; } = "";

		public string ValueName { get; set; } = "";

		public bool ValueExisted { get; set; }

		public string? ValueKind { get; set; }

		public string? Value { get; set; }

		public DateTime CreatedAt { get; set; }
	}

	private readonly string _backupDirectory;

	public string BackupDirectory => _backupDirectory;

	public bool AllowUnsafeApply { get; set; }

	public RegistryBackupService()
	{
		_backupDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer", "Backups");
		Directory.CreateDirectory(_backupDirectory);
	}

	public bool DeleteValue(RegistryHive hive, string path, string valueName)
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
			using RegistryKey registryKey2 = registryKey.CreateSubKey(path, writable: true);
			registryKey2.DeleteValue(valueName, throwOnMissingValue: false);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool BackupValue(string tweakId, RegistryHive hive, string path, string valueName)
	{
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
			using RegistryKey registryKey2 = registryKey.OpenSubKey(path);
			bool flag = registryKey2?.GetValue(valueName) != null;
			string value = null;
			RegistryValueKind? registryValueKind = null;
			if (flag && registryKey2 != null)
			{
				object? value2 = registryKey2.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
				registryValueKind = registryKey2.GetValueKind(valueName);
				value = SerializeRegistryValue(value2, registryValueKind.Value);
			}
			RegistryBackupData value3 = new RegistryBackupData
			{
				TweakId = tweakId,
				Hive = hive.ToString(),
				Path = path,
				ValueName = valueName,
				ValueExisted = flag,
				ValueKind = registryValueKind?.ToString(),
				Value = value,
				CreatedAt = DateTime.UtcNow
			};
			File.WriteAllText(GetBackupPath(tweakId), JsonSerializer.Serialize(value3, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool RestoreValue(string tweakId)
	{
		try
		{
			string backupPath = GetBackupPath(tweakId);
			if (!File.Exists(backupPath))
			{
				return false;
			}
			RegistryBackupData registryBackupData = JsonSerializer.Deserialize<RegistryBackupData>(File.ReadAllText(backupPath));
			if (registryBackupData == null)
			{
				return false;
			}
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(Enum.Parse<RegistryHive>(registryBackupData.Hive), RegistryView.Default);
			using RegistryKey registryKey2 = registryKey.CreateSubKey(registryBackupData.Path, writable: true);
			if (!registryBackupData.ValueExisted)
			{
				registryKey2.DeleteValue(registryBackupData.ValueName, throwOnMissingValue: false);
				return true;
			}
			if (registryBackupData.ValueKind == null)
			{
				return false;
			}
			RegistryValueKind registryValueKind = Enum.Parse<RegistryValueKind>(registryBackupData.ValueKind);
			registryKey2.SetValue(registryBackupData.ValueName, DeserializeRegistryValue(registryBackupData.Value, registryValueKind), registryValueKind);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool HasBackup(string tweakId)
	{
		return File.Exists(GetBackupPath(tweakId));
	}

	private string GetBackupPath(string tweakId)
	{
		string text = string.Concat(tweakId.Where((char c) => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
		return Path.Combine(_backupDirectory, text + ".json");
	}

	private static string? SerializeRegistryValue(object? value, RegistryValueKind kind)
	{
		if (value == null)
		{
			return null;
		}
		return kind switch
		{
			RegistryValueKind.Binary => Convert.ToBase64String((byte[])value), 
			RegistryValueKind.MultiString => JsonSerializer.Serialize((string[])value), 
			_ => value.ToString(), 
		};
	}

	private static object DeserializeRegistryValue(string? value, RegistryValueKind kind)
	{
		if (value == null)
		{
			value = "";
		}
		return kind switch
		{
			RegistryValueKind.DWord => (object)int.Parse(value), 
			RegistryValueKind.QWord => long.Parse(value), 
			RegistryValueKind.Binary => Convert.FromBase64String(value), 
			RegistryValueKind.MultiString => JsonSerializer.Deserialize<string[]>(value) ?? Array.Empty<string>(), 
			_ => value, 
		};
	}
}
