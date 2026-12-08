using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public class ProcessManagerService
{
	private readonly Dictionary<int, ProcessPriorityClass> _focusBackup = new Dictionary<int, ProcessPriorityClass>();

	private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"System", "Idle", "Registry", "smss", "csrss", "wininit", "services", "lsass", "winlogon", "svchost",
		"dwm", "explorer", "fontdrvhost", "sihost"
	};

	private static readonly HashSet<string> BackgroundCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"discord", "chrome", "msedge", "steamwebhelper", "spotify", "onedrive", "teams", "telegram", "epicgameslauncher", "upc",
		"battle.net"
	};

	public List<ProcessItem> GetProcesses()
	{
		List<ProcessItem> list = new List<ProcessItem>();
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				string processName = process.ProcessName;
				list.Add(new ProcessItem
				{
					Pid = process.Id,
					Name = processName,
					WindowTitle = (process.MainWindowTitle ?? ""),
					MemoryMb = Math.Round((double)process.WorkingSet64 / 1024.0 / 1024.0, 1),
					Priority = SafePriority(process),
					IsProtected = Protected.Contains(processName)
				});
			}
			catch
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		return list.OrderByDescending((ProcessItem x) => x.MemoryMb).ToList();
	}

	public (bool ok, string message) SetPriority(int pid, string priority)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			if (Protected.Contains(process.ProcessName))
			{
				return (ok: false, message: "AKZ protects this Windows process.");
			}
			Process process2 = process;
			process2.PriorityClass = priority switch
			{
				"High" => ProcessPriorityClass.High, 
				"AboveNormal" => ProcessPriorityClass.AboveNormal, 
				"BelowNormal" => ProcessPriorityClass.BelowNormal, 
				_ => ProcessPriorityClass.Normal, 
			};
			return (ok: true, message: $"Priority set to {process.PriorityClass}.");
		}
		catch (Exception ex)
		{
			return (ok: false, message: ex.Message);
		}
	}

	public (bool ok, string message) Focus(int pid)
	{
		try
		{
			RestoreFocus();
			Process[] processes = Process.GetProcesses();
			foreach (Process process in processes)
			{
				try
				{
					if (process.Id == pid)
					{
						_focusBackup[process.Id] = process.PriorityClass;
						process.PriorityClass = ProcessPriorityClass.High;
					}
					else if (BackgroundCandidates.Contains(process.ProcessName) && !Protected.Contains(process.ProcessName))
					{
						_focusBackup[process.Id] = process.PriorityClass;
						process.PriorityClass = ProcessPriorityClass.BelowNormal;
					}
				}
				catch
				{
				}
				finally
				{
					process.Dispose();
				}
			}
			return (ok: true, message: "Game Focus enabled: target=High, selected background apps=BelowNormal.");
		}
		catch (Exception ex)
		{
			return (ok: false, message: ex.Message);
		}
	}

	public (bool ok, string message) RestoreFocus()
	{
		int num = 0;
		foreach (KeyValuePair<int, ProcessPriorityClass> item in _focusBackup.ToList())
		{
			try
			{
				using Process process = Process.GetProcessById(item.Key);
				process.PriorityClass = item.Value;
				num++;
			}
			catch
			{
			}
		}
		_focusBackup.Clear();
		return (ok: true, message: $"Restored {num} process priorities.");
	}

	public (bool ok, string message) Kill(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			if (Protected.Contains(process.ProcessName))
			{
				return (ok: false, message: "AKZ protects this Windows process.");
			}
			process.Kill(entireProcessTree: true);
			return (ok: true, message: "Process terminated.");
		}
		catch (Exception ex)
		{
			return (ok: false, message: ex.Message);
		}
	}

	private static string SafePriority(Process p)
	{
		try
		{
			return p.PriorityClass.ToString();
		}
		catch
		{
			return "Unknown";
		}
	}
}
