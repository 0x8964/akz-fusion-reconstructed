using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public class ServiceManagerService
{
	private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"RpcSs", "DcomLaunch", "EventLog", "PlugPlay", "Power", "ProfSvc", "SamSs", "Schedule", "WinDefend", "SecurityHealthService",
		"LSM", "CryptSvc", "CoreMessagingRegistrar", "Appinfo"
	};

	public List<ServiceItem> GetServices()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected Obj, but got Unknown
		List<ServiceItem> list = new List<ServiceItem>();
		try
		{
			ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT Name,DisplayName,Description,State,StartMode,PathName FROM Win32_Service");
			try
			{
				System.Management.ManagementObjectCollection.ManagementObjectEnumerator enumerator = val.Get().GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						ManagementObject val2 = (ManagementObject)enumerator.Current;
						string text = ((ManagementBaseObject)val2)["Name"]?.ToString() ?? "";
						list.Add(new ServiceItem
						{
							Name = text,
							DisplayName = (((ManagementBaseObject)val2)["DisplayName"]?.ToString() ?? text),
							Description = (((ManagementBaseObject)val2)["Description"]?.ToString() ?? ""),
							State = (((ManagementBaseObject)val2)["State"]?.ToString() ?? "Unknown"),
							StartMode = (((ManagementBaseObject)val2)["StartMode"]?.ToString() ?? "Unknown"),
							PathName = (((ManagementBaseObject)val2)["PathName"]?.ToString() ?? ""),
							IsProtected = Protected.Contains(text)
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
		return list.OrderBy((ServiceItem x) => x.DisplayName).ToList();
	}

	public (bool ok, string message) Start(string name)
	{
		return Invoke(name, "StartService");
	}

	public (bool ok, string message) Stop(string name)
	{
		if (Protected.Contains(name))
		{
			return (ok: false, message: "AKZ protects this critical Windows service.");
		}
		return Invoke(name, "StopService");
	}

	public (bool ok, string message) SetStartMode(string name, string mode)
	{
		if (Protected.Contains(name))
		{
			return (ok: false, message: "AKZ protects this critical Windows service.");
		}
		switch (mode)
		{
		default:
			return (ok: false, message: "Invalid start mode.");
		case "Automatic":
		case "Manual":
		case "Disabled":
			try
			{
				ManagementObject val = Find(name);
				try
				{
					object obj = val.InvokeMethod("ChangeStartMode", new object[1] { mode });
					uint num = ((obj == null) ? 999u : Convert.ToUInt32(obj));
					return (num == 0) ? (ok: true, message: "Startup type changed to " + mode + ".") : (ok: false, message: $"Windows returned service error {num}.");
				}
				finally
				{
					((IDisposable)val)?.Dispose();
				}
			}
			catch (UnauthorizedAccessException)
			{
				return (ok: false, message: "Administrator rights are required.");
			}
			catch (Exception ex2)
			{
				return (ok: false, message: ex2.Message);
			}
		}
	}

	private static (bool ok, string message) Invoke(string name, string method)
	{
		try
		{
			ManagementObject val = Find(name);
			try
			{
				object obj = val.InvokeMethod(method, Array.Empty<object>());
				uint num = ((obj == null) ? 999u : Convert.ToUInt32(obj));
				return (num == 0 || num == 10) ? (ok: true, message: "Action accepted by Windows.") : (ok: false, message: $"Windows returned service error {num}.");
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (UnauthorizedAccessException)
		{
			return (ok: false, message: "Administrator rights are required.");
		}
		catch (Exception ex2)
		{
			return (ok: false, message: ex2.Message);
		}
	}

	private static ManagementObject Find(string name)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		string text = name.Replace("'", "''");
		ManagementObjectSearcher val = new ManagementObjectSearcher("SELECT * FROM Win32_Service WHERE Name='" + text + "'");
		try
		{
			return ((IEnumerable)val.Get()).Cast<ManagementObject>().FirstOrDefault() ?? throw new InvalidOperationException("Service no longer exists.");
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}
}
