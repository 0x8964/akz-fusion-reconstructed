using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using AkvazyrOptimizer.Models;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public class HardwareMonitorService
{
	public HardwareSnapshot GetSnapshot()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected Obj, but got Unknown
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Expected Obj, but got Unknown
		//IL_0362: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Expected Obj, but got Unknown
		//IL_0401: Unknown result type (might be due to invalid IL or missing references)
		//IL_0408: Expected Obj, but got Unknown
		//IL_067c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0681: Unknown result type (might be due to invalid IL or missing references)
		//IL_068c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0696: Expected Obj, but got Unknown
		//IL_0696: Expected Obj, but got Unknown
		//IL_0691: Unknown result type (might be due to invalid IL or missing references)
		//IL_0698: Expected Obj, but got Unknown
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Expected Obj, but got Unknown
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Expected Obj, but got Unknown
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Expected Obj, but got Unknown
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Expected Obj, but got Unknown
		//IL_041d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Expected Obj, but got Unknown
		//IL_06ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b4: Expected Obj, but got Unknown
		HardwareSnapshot hardwareSnapshot = new HardwareSnapshot();
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Name,LoadPercentage FROM Win32_Processor");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val2 = (ManagementObject)enumerator.Current;
						hardwareSnapshot.Cpu = Clean(((ManagementBaseObject)val2)["Name"]?.ToString() ?? "Unknown CPU");
						hardwareSnapshot.CpuLoad = Convert.ToInt32(((ManagementBaseObject)val2)["LoadPercentage"] ?? ((object)0));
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
		try
		{
			ManagementObjectSearcher val3 = new ManagementObjectSearcher("SELECT Name,DriverVersion,AdapterRAM FROM Win32_VideoController");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val3.Get().GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						ManagementObject val4 = (ManagementObject)enumerator.Current;
						string text = ((ManagementBaseObject)val4)["Name"]?.ToString() ?? "";
						if (!text.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase))
						{
							hardwareSnapshot.Gpu = Clean(text);
							hardwareSnapshot.GpuDriver = ((ManagementBaseObject)val4)["DriverVersion"]?.ToString() ?? "Unknown";
							if (((ManagementBaseObject)val4)["AdapterRAM"] != null)
							{
								hardwareSnapshot.GpuVram = $"{Math.Max(0.0, (double)Convert.ToInt64(((ManagementBaseObject)val4)["AdapterRAM"]) / 1024.0 / 1024.0 / 1024.0):F1} GB";
							}
							break;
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
				((IDisposable)val3)?.Dispose();
			}
		}
		catch
		{
		}
		try
		{
			ManagementObjectSearcher val5 = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory,Caption,Version FROM Win32_OperatingSystem");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val5.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val6 = (ManagementObject)enumerator.Current;
						double num = Convert.ToDouble(((ManagementBaseObject)val6)["TotalVisibleMemorySize"] ?? ((object)0));
						double num2 = Convert.ToDouble(((ManagementBaseObject)val6)["FreePhysicalMemory"] ?? ((object)0));
						hardwareSnapshot.RamTotalGb = num / 1024.0 / 1024.0;
						hardwareSnapshot.RamUsedGb = Math.Max(0.0, (num - num2) / 1024.0 / 1024.0);
						hardwareSnapshot.RamPercent = ((!(num <= 0.0)) ? ((int)Math.Round((num - num2) * 100.0 / num)) : 0);
						hardwareSnapshot.Windows = $"{(((ManagementBaseObject)val6)["Caption"]?.ToString() ?? "Windows").Replace("Microsoft ", "")} ({((ManagementBaseObject)val6)["Version"]})";
					}
				}
				finally
				{
					((IDisposable)enumerator)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val5)?.Dispose();
			}
		}
		catch
		{
		}
		try
		{
			ManagementObjectSearcher val7 = new ManagementObjectSearcher("SELECT Manufacturer,Product FROM Win32_BaseBoard");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val7.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val8 = (ManagementObject)enumerator.Current;
						hardwareSnapshot.Motherboard = $"{((ManagementBaseObject)val8)["Manufacturer"]} {((ManagementBaseObject)val8)["Product"]}".Trim();
					}
				}
				finally
				{
					((IDisposable)enumerator)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val7)?.Dispose();
			}
		}
		catch
		{
		}
		try
		{
			ManagementObjectSearcher val9 = new ManagementObjectSearcher("SELECT Manufacturer,SMBIOSBIOSVersion FROM Win32_BIOS");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val9.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val10 = (ManagementObject)enumerator.Current;
						hardwareSnapshot.Bios = $"{((ManagementBaseObject)val10)["Manufacturer"]} {((ManagementBaseObject)val10)["SMBIOSBIOSVersion"]}".Trim();
					}
				}
				finally
				{
					((IDisposable)enumerator)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val9)?.Dispose();
			}
		}
		catch
		{
		}
		try
		{
			DriveInfo driveInfo = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\");
			hardwareSnapshot.SystemDrive = $"{Math.Round((double)driveInfo.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0)} GB free / {Math.Round((double)driveInfo.TotalSize / 1024.0 / 1024.0 / 1024.0)} GB";
		}
		catch
		{
		}
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
		hardwareSnapshot.Uptime = ((timeSpan.TotalDays >= 1.0) ? $"{(int)timeSpan.TotalDays}d {timeSpan.Hours}h {timeSpan.Minutes}m" : $"{timeSpan.Hours}h {timeSpan.Minutes}m");
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\SecureBoot\\State");
			hardwareSnapshot.SecureBoot = ((Convert.ToInt32(registryKey?.GetValue("UEFISecureBootEnabled", 0) ?? ((object)0)) == 1) ? "Enabled" : "Disabled / unavailable");
		}
		catch
		{
		}
		try
		{
			ManagementScope val11 = new ManagementScope("\\\\.\\root\\CIMV2\\Security\\MicrosoftTpm");
			val11.Connect();
			ManagementObjectSearcher val12 = new ManagementObjectSearcher(val11, new ObjectQuery("SELECT IsEnabled_InitialValue,SpecVersion FROM Win32_Tpm"));
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val12.Get().GetEnumerator();
				try
				{
					if (enumerator.MoveNext())
					{
						ManagementObject val13 = (ManagementObject)enumerator.Current;
						bool flag = Convert.ToBoolean(((ManagementBaseObject)val13)["IsEnabled_InitialValue"] ?? ((object)false));
						hardwareSnapshot.Tpm = (flag ? $"Enabled ({((ManagementBaseObject)val13)["SpecVersion"]})" : "Present but disabled");
					}
				}
				finally
				{
					((IDisposable)enumerator)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val12)?.Dispose();
			}
		}
		catch
		{
			hardwareSnapshot.Tpm = "Unavailable / unknown";
		}
		hardwareSnapshot.PowerPlan = GetPowerPlan();
		return hardwareSnapshot;
	}

	private static string GetPowerPlan()
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("powercfg", "/getactivescheme")
			{
				UseShellExecute = false,
				RedirectStandardOutput = true,
				CreateNoWindow = true
			});
			string text = process.StandardOutput.ReadToEnd();
			process.WaitForExit(2500);
			int num = text.IndexOf('(');
			int num2 = text.LastIndexOf(')');
			string result;
			if (num < 0 || num2 <= num)
			{
				result = text.Trim();
			}
			else
			{
				int num3 = num + 1;
				result = text.Substring(num3, num2 - num3);
			}
			return result;
		}
		catch
		{
			return "Unknown";
		}
	}

	private static string Clean(string name)
	{
		return name.Replace("(R)", "").Replace("(TM)", "").Replace("CPU", "")
			.Replace("  ", " ")
			.Trim();
	}
}
