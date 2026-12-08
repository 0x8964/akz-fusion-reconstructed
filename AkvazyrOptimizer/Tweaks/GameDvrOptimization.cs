using System;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public class GameDvrOptimization : IOptimization
{
	private readonly RegistryBackupService _backupService;

	private const string Path1 = "System\\GameConfigStore";

	private const string Name1 = "GameDVR_Enabled";

	private const string Path2 = "Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR";

	private const string Name2 = "AppCaptureEnabled";

	public string Id => "gameDvr";

	public string Category => "Gaming";

	public GameDvrOptimization(RegistryBackupService backupService)
	{
		_backupService = backupService;
	}

	public bool IsApplied()
	{
		if (GetDword("System\\GameConfigStore", "GameDVR_Enabled") == 0)
		{
			return GetDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled") == 0;
		}
		return false;
	}

	public bool IsRecommended()
	{
		return !IsApplied();
	}

	public OptimizationExecutionResult Apply()
	{
		try
		{
			if (IsApplied())
			{
				return Success("Already disabled.");
			}
			bool flag = _backupService.BackupValue(Id + "-1", RegistryHive.CurrentUser, "System\\GameConfigStore", "GameDVR_Enabled");
			bool flag2 = _backupService.BackupValue(Id + "-2", RegistryHive.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled");
			if ((!flag || !flag2) && !_backupService.AllowUnsafeApply)
			{
				return Failure("Could not create backup. Enable Expert Override in Settings to force apply.");
			}
			SetDword("System\\GameConfigStore", "GameDVR_Enabled", 0);
			SetDword("Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", 0);
			return IsApplied() ? Success("Game DVR background capture disabled.") : Failure("Could not verify Game DVR settings.");
		}
		catch (Exception ex)
		{
			return Failure(ex.Message);
		}
	}

	public OptimizationExecutionResult Undo()
	{
		bool flag = false;
		bool flag2 = true;
		(string, string, string)[] array = new (string, string, string)[2]
		{
			(Id + "-1", "System\\GameConfigStore", "GameDVR_Enabled"),
			(Id + "-2", "Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			if (_backupService.HasBackup(tuple.Item1))
			{
				flag = true;
				flag2 &= _backupService.RestoreValue(tuple.Item1);
			}
			else if (_backupService.AllowUnsafeApply)
			{
				flag2 &= _backupService.DeleteValue(RegistryHive.CurrentUser, tuple.Item2, tuple.Item3);
			}
		}
		if (!flag && _backupService.AllowUnsafeApply)
		{
			if (!flag2)
			{
				return Failure("Could not remove one or more values.");
			}
			return Success("Expert Override: Game DVR values removed without backup.");
		}
		if (!flag)
		{
			return Failure("No backup exists. Enable Expert Override to remove the values anyway.");
		}
		if (!flag2)
		{
			return Failure("Restore failed.");
		}
		return Success("Previous Game DVR settings restored.");
	}

	private static int? GetDword(string path, string name)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(path);
			object obj = registryKey?.GetValue(name);
			return (obj == null) ? ((int?)null) : new int?(Convert.ToInt32(obj));
		}
		catch
		{
			return null;
		}
	}

	private static void SetDword(string path, string name, int value)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(path, writable: true);
		registryKey.SetValue(name, value, RegistryValueKind.DWord);
	}

	private OptimizationExecutionResult Success(string message)
	{
		return new OptimizationExecutionResult
		{
			Id = Id,
			Name = Id,
			Success = true,
			Message = message
		};
	}

	private OptimizationExecutionResult Failure(string message)
	{
		return new OptimizationExecutionResult
		{
			Id = Id,
			Name = Id,
			Success = false,
			Message = message
		};
	}
}
