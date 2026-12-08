using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;

namespace AkvazyrOptimizer.Services;

public class SystemInfoService
{
	public string GetCpuName()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						return CleanHardwareName(((ManagementBaseObject)(ManagementObject)enumerator.Current)["Name"]?.ToString() ?? "Unknown CPU");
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
		return "Unknown CPU";
	}

	public string GetGpuName()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
			try
			{
				List<string> list = (from ManagementObject x in (IEnumerable)val.Get()
					select ((ManagementBaseObject)x)["Name"]?.ToString() into x
					where !string.IsNullOrWhiteSpace(x) && !x.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase)
					select x).ToList();
				if (list.Count > 0)
				{
					return CleanHardwareName(list[0]);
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
		return "Unknown GPU";
	}

	public string GetRamInfo()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected Obj, but got Unknown
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						ManagementObject val2 = (ManagementObject)enumerator.Current;
						if (((ManagementBaseObject)val2)["TotalPhysicalMemory"] != null)
						{
							double num = Convert.ToDouble(((ManagementBaseObject)val2)["TotalPhysicalMemory"]);
							return $"{Math.Round(num / 1024.0 / 1024.0 / 1024.0)} GB";
						}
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
		return "Unknown";
	}

	public string GetWindowsVersion()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Caption, Version FROM Win32_OperatingSystem");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val2 = (ManagementObject)enumerator.Current;
						string text = ((ManagementBaseObject)val2)["Caption"]?.ToString() ?? "Windows";
						string text2 = ((ManagementBaseObject)val2)["Version"]?.ToString() ?? "";
						return text.Replace("Microsoft ", "") + " (" + text2 + ")";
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
		return "Unknown Windows";
	}

	public string GetSystemDriveInfo()
	{
		try
		{
			DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\");
			double a = (double)driveInfo.TotalSize / 1024.0 / 1024.0 / 1024.0;
			double a2 = (double)driveInfo.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
			return $"{Math.Round(a2)} GB free / {Math.Round(a)} GB";
		}
		catch
		{
			return "Unknown";
		}
	}

	public string GetUptime()
	{
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
		if (timeSpan.TotalDays >= 1.0)
		{
			return $"{(int)timeSpan.TotalDays}d {timeSpan.Hours}h {timeSpan.Minutes}m";
		}
		return $"{timeSpan.Hours}h {timeSpan.Minutes}m";
	}

	public int GetStartupAppCount()
	{
		return StartupCounter.Count();
	}

	public static bool HasBattery()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT * FROM Win32_Battery");
			try
			{
				ManagementObjectCollection val2 = val.Get();
				try
				{
					return val2.Count > 0;
				}
				finally
				{
					((IDisposable)val2)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch
		{
			return false;
		}
	}

	private static string CleanHardwareName(string name)
	{
		return name.Replace("(R)", "").Replace("(TM)", "").Replace("CPU", "")
			.Replace("  ", " ")
			.Trim();
	}
}
