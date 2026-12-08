using System;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Services;

public static class StartupCounter
{
	public static int Count()
	{
		int num = 0;
		num += CountRegistryValues(Registry.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		num += CountRegistryValues(Registry.LocalMachine, "Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
		try
		{
			num += (Directory.Exists(folderPath) ? Directory.EnumerateFiles(folderPath).Count() : 0);
		}
		catch
		{
		}
		return num;
	}

	private static int CountRegistryValues(RegistryKey root, string path)
	{
		try
		{
			using RegistryKey registryKey = root.OpenSubKey(path);
			return registryKey?.GetValueNames().Length ?? 0;
		}
		catch
		{
			return 0;
		}
	}
}
