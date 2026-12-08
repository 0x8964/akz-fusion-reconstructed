using System.Diagnostics;
using System.IO;

namespace AkvazyrOptimizer.Services;

public class SystemToolsService
{
	public bool FlushDns()
	{
		return Run("ipconfig.exe", "/flushdns", admin: false);
	}

	public bool ResetWinsock()
	{
		return Run("netsh.exe", "winsock reset", admin: true);
	}

	public bool ResetTcpIp()
	{
		return Run("netsh.exe", "int ip reset", admin: true);
	}

	public bool RunSfc()
	{
		return Run("cmd.exe", "/k sfc /scannow", admin: true);
	}

	public bool RunDism()
	{
		return Run("cmd.exe", "/k DISM /Online /Cleanup-Image /RestoreHealth", admin: true);
	}

	public bool OpenTaskManager()
	{
		return Run("taskmgr.exe", "", admin: false);
	}

	public bool OpenStartupSettings()
	{
		return Run("ms-settings:startupapps", "", admin: false);
	}

	public bool OpenGraphicsSettings()
	{
		return Run("ms-settings:display-advancedgraphics", "", admin: false);
	}

	public bool OpenGameModeSettings()
	{
		return Run("ms-settings:gaming-gamemode", "", admin: false);
	}

	public bool OpenTempFolder()
	{
		return Run("explorer.exe", "\"" + Path.GetTempPath() + "\"", admin: false);
	}

	public bool OpenDeviceManager()
	{
		return Run("devmgmt.msc", "", admin: false);
	}

	public bool OpenServices()
	{
		return Run("services.msc", "", admin: false);
	}

	public bool OpenTaskScheduler()
	{
		return Run("taskschd.msc", "", admin: false);
	}

	public bool OpenNetworkConnections()
	{
		return Run("ncpa.cpl", "", admin: false);
	}

	public bool OpenPowerOptions()
	{
		return Run("powercfg.cpl", "", admin: false);
	}

	public bool OpenWindowsUpdate()
	{
		return Run("ms-settings:windowsupdate", "", admin: false);
	}

	public bool OpenStorageSettings()
	{
		return Run("ms-settings:storagesense", "", admin: false);
	}

	public bool OpenEventViewer()
	{
		return Run("eventvwr.msc", "", admin: false);
	}

	public bool OpenResourceMonitor()
	{
		return Run("resmon.exe", "", admin: false);
	}

	public bool RestartExplorer()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("explorer");
			foreach (Process process in processesByName)
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
			Process.Start(new ProcessStartInfo
			{
				FileName = "explorer.exe",
				UseShellExecute = true
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool Run(string file, string args, bool admin)
	{
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = file,
				Arguments = args,
				UseShellExecute = true,
				Verb = (admin ? "runas" : ""),
				WindowStyle = (admin ? ProcessWindowStyle.Normal : ProcessWindowStyle.Normal)
			});
			return true;
		}
		catch
		{
			return false;
		}
	}
}
