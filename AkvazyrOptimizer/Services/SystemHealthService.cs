using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Text.Json;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public sealed class SystemHealthService
{
	private DateTime _cacheAt = DateTime.MinValue;

	private IReadOnlyList<StorageHealthItem> _storageCache = Array.Empty<StorageHealthItem>();

	private IReadOnlyList<ComponentCondition> _componentCache = Array.Empty<ComponentCondition>();

	public IReadOnlyList<StorageHealthItem> GetStorageHealth()
	{
		RefreshCacheIfNeeded();
		return _storageCache;
	}

	public IReadOnlyList<ComponentCondition> GetComponentConditions()
	{
		RefreshCacheIfNeeded();
		return _componentCache;
	}

	private void RefreshCacheIfNeeded()
	{
		if (!((DateTime.UtcNow - _cacheAt).TotalSeconds < 45.0))
		{
			_storageCache = ReadStorageHealth();
			_componentCache = ReadComponentConditions();
			_cacheAt = DateTime.UtcNow;
		}
	}

	private static IReadOnlyList<StorageHealthItem> ReadStorageHealth()
	{
		try
		{
			string text = RunPowerShell("$ErrorActionPreference='SilentlyContinue';$x=Get-PhysicalDisk | ForEach-Object {$d=$_;$r=$d|Get-StorageReliabilityCounter;[pscustomobject]@{Name=$d.FriendlyName;MediaType=[string]$d.MediaType;HealthStatus=[string]$d.HealthStatus;OperationalStatus=([string]::Join(',',@($d.OperationalStatus)));Wear=if($r){$r.Wear}else{$null};PowerOnHours=if($r){$r.PowerOnHours}else{$null};Temperature=if($r){$r.Temperature}else{$null};ReadErrors=if($r){$r.ReadErrorsUncorrected}else{$null};WriteErrors=if($r){$r.WriteErrorsUncorrected}else{$null}}};$x|ConvertTo-Json -Compress", 7000);
			if (string.IsNullOrWhiteSpace(text))
			{
				return ReadBasicDiskHealth();
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(text);
			List<JsonElement> obj = ((jsonDocument.RootElement.ValueKind == JsonValueKind.Array) ? jsonDocument.RootElement.EnumerateArray().ToList() : new List<JsonElement> { jsonDocument.RootElement });
			List<StorageHealthItem> list = new List<StorageHealthItem>();
			foreach (JsonElement item in obj)
			{
				string name = GetString(item, "Name") ?? "Physical disk";
				string text2 = GetString(item, "MediaType") ?? "Unknown";
				string text3 = GetString(item, "HealthStatus") ?? "Unknown";
				int? num = GetInt(item, "Wear");
				long? num2 = GetLong(item, "PowerOnHours");
				int? num3 = GetInt(item, "Temperature");
				long? readErrors = GetLong(item, "ReadErrors");
				long? writeErrors = GetLong(item, "WriteErrors");
				int num4;
				if (text3.Equals("Healthy", StringComparison.OrdinalIgnoreCase))
				{
					num4 = 100;
				}
				else if (text3.Contains("Warning", StringComparison.OrdinalIgnoreCase))
				{
					num4 = 68;
				}
				else
				{
					num4 = (text3.Contains("Unhealthy", StringComparison.OrdinalIgnoreCase) ? 35 : 82);
				}
				int? num5 = null;
				if (num.HasValue)
				{
					int valueOrDefault = num.GetValueOrDefault();
					if (valueOrDefault >= 0 && valueOrDefault <= 100)
					{
						num5 = Math.Clamp(100 - num.Value, 0, 100);
						num4 = Math.Min(num4, Math.Max(20, num5.Value));
					}
				}
				if (readErrors.GetValueOrDefault() > 0 || writeErrors.GetValueOrDefault() > 0)
				{
					num4 -= 22;
				}
				if (num3 >= 60)
				{
					num4 -= 18;
				}
				else if (num3 >= 52)
				{
					num4 -= 8;
				}
				if (text2.Contains("HDD", StringComparison.OrdinalIgnoreCase) && num2 >= 60000)
				{
					num4 -= 18;
				}
				else if (text2.Contains("HDD", StringComparison.OrdinalIgnoreCase) && num2 >= 40000)
				{
					num4 -= 9;
				}
				num4 = Math.Clamp(num4, 0, 100);
				bool flag = num.HasValue || num2.HasValue || num3.HasValue || readErrors.HasValue || writeErrors.HasValue;
				string summary = (num5.HasValue ? $"SSD endurance {num5}% • {text3}" : (text3 + " • " + (flag ? "reliability counters available" : "limited counters")));
				list.Add(new StorageHealthItem
				{
					Name = name,
					MediaType = text2,
					HealthStatus = text3,
					Score = num4,
					EnduranceLeft = num5,
					PowerOnHours = num2,
					Temperature = num3,
					ReadErrors = readErrors,
					WriteErrors = writeErrors,
					Confidence = (flag ? "High" : "Medium"),
					Summary = summary
				});
			}
			IReadOnlyList<StorageHealthItem> result;
			if (list.Count <= 0)
			{
				result = ReadBasicDiskHealth();
			}
			else
			{
				IReadOnlyList<StorageHealthItem> readOnlyList = list;
				result = readOnlyList;
			}
			return result;
		}
		catch
		{
			return ReadBasicDiskHealth();
		}
	}

	private static IReadOnlyList<StorageHealthItem> ReadBasicDiskHealth()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected Obj, but got Unknown
		List<StorageHealthItem> list = new List<StorageHealthItem>();
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Model,MediaType,Status FROM Win32_DiskDrive");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						ManagementObject val2 = (ManagementObject)enumerator.Current;
						string text = ((ManagementBaseObject)val2)["Status"]?.ToString() ?? "Unknown";
						list.Add(new StorageHealthItem
						{
							Name = (((ManagementBaseObject)val2)["Model"]?.ToString() ?? "Disk"),
							MediaType = (((ManagementBaseObject)val2)["MediaType"]?.ToString() ?? "Unknown"),
							HealthStatus = text,
							Score = (text.Equals("OK", StringComparison.OrdinalIgnoreCase) ? 90 : 60),
							Confidence = "Low",
							Summary = (text.Equals("OK", StringComparison.OrdinalIgnoreCase) ? "SMART/WMI reports OK" : ("WMI status: " + text))
						});
					}
				}
				finally
				{
					((IDisposable)enumerator)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch
		{
		}
		return list;
	}

	private static IReadOnlyList<ComponentCondition> ReadComponentConditions()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		int num = CountRecentSystemEvents("Microsoft-Windows-WHEA-Logger", 7);
		int num2 = CountRecentSystemEvents("Display", 7, 4101);
		int num3 = 0;
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
			try
			{
				num3 = val.Get().Count;
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch
		{
		}
		int score = Math.Clamp(100 - Math.Min(45, num * 8), 0, 100);
		int score2 = Math.Clamp(100 - Math.Min(45, num2 * 10), 0, 100);
		int score3 = Math.Clamp(100 - Math.Min(35, num3 * 4) - Math.Min(20, num * 3), 0, 100);
		return new ComponentCondition[3]
		{
			Condition("CPU", score, (num == 0) ? "No WHEA hardware errors in the last 7 days" : $"{num} WHEA event(s) in the last 7 days"),
			Condition("GPU", score2, (num2 == 0) ? "No recent display-driver reset events" : $"{num2} display-driver reset event(s) in the last 7 days"),
			Condition("MOTHERBOARD / DEVICES", score3, (num3 == 0) ? "No Device Manager errors detected" : $"{num3} device error(s) reported by Windows")
		};
	}

	private static ComponentCondition Condition(string name, int score, string detail)
	{
		return new ComponentCondition
		{
			Name = name,
			Score = score,
			Label = ((score >= 90) ? "Excellent" : ((score >= 75) ? "Good" : ((score >= 55) ? "Attention" : "Poor"))),
			Detail = detail
		};
	}

	private static int CountRecentSystemEvents(string provider, int days, int? eventId = null)
	{
		try
		{
			using EventLog eventLog = new EventLog("System");
			DateTime dateTime = DateTime.Now.AddDays(-days);
			int num = 0;
			int num2 = 0;
			int num3 = eventLog.Entries.Count - 1;
			while (num3 >= 0 && num2 < 5000)
			{
				EventLogEntry eventLogEntry = eventLog.Entries[num3];
				if (eventLogEntry.TimeGenerated < dateTime)
				{
					break;
				}
				if ((provider.Contains("WHEA", StringComparison.OrdinalIgnoreCase) ? eventLogEntry.Source.Contains("WHEA", StringComparison.OrdinalIgnoreCase) : eventLogEntry.Source.Equals(provider, StringComparison.OrdinalIgnoreCase)) && (!eventId.HasValue || ((int)eventLogEntry.InstanceId & 0xFFFF) == eventId.Value))
				{
					num++;
					if (num >= 20)
					{
						break;
					}
				}
				num3--;
				num2++;
			}
			return num;
		}
		catch
		{
			return 0;
		}
	}

	private static string RunPowerShell(string command, int timeoutMs)
	{
		using Process process = Process.Start(new ProcessStartInfo("powershell.exe")
		{
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", command }
		});
		string text = process.StandardOutput.ReadToEnd();
		if (!process.WaitForExit(timeoutMs))
		{
			try
			{
				process.Kill(entireProcessTree: true);
			}
			catch
			{
			}
			return "";
		}
		return text.Trim();
	}

	private static string? GetString(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
		{
			return null;
		}
		return value.ToString();
	}

	private static int? GetInt(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var value2))
		{
			return null;
		}
		return value2;
	}

	private static long? GetLong(JsonElement e, string name)
	{
		if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var value2))
		{
			return null;
		}
		return value2;
	}
}
