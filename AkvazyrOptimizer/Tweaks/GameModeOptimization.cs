using System;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public class GameModeOptimization : IOptimization
{
	private const string RegistryPath = "Software\\Microsoft\\GameBar";

	private const string RegistryValue = "AutoGameModeEnabled";

	private readonly RegistryBackupService _backupService;

	public string Id => "gameMode";

	public string Category => "Gaming";

	public GameModeOptimization(RegistryBackupService backupService)
	{
		_backupService = backupService;
	}

	public bool IsApplied()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\GameBar");
			object obj = registryKey?.GetValue("AutoGameModeEnabled");
			return obj != null && Convert.ToInt32(obj) == 1;
		}
		catch
		{
			return false;
		}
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
				return Success("Already enabled.");
			}
			if (!_backupService.BackupValue(Id, RegistryHive.CurrentUser, "Software\\Microsoft\\GameBar", "AutoGameModeEnabled") && !_backupService.AllowUnsafeApply)
			{
				return Failure("Could not create backup. Enable Expert Override in Settings to force apply.");
			}
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\GameBar", writable: true);
			registryKey.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
			return IsApplied() ? Success("Game Mode enabled.") : Failure("Could not verify Game Mode.");
		}
		catch (Exception ex)
		{
			return Failure(ex.Message);
		}
	}

	public OptimizationExecutionResult Undo()
	{
		if (_backupService.HasBackup(Id))
		{
			if (!_backupService.RestoreValue(Id))
			{
				return Failure("Restore failed.");
			}
			return Success("Previous value restored.");
		}
		if (_backupService.AllowUnsafeApply)
		{
			if (!_backupService.DeleteValue(RegistryHive.CurrentUser, "Software\\Microsoft\\GameBar", "AutoGameModeEnabled"))
			{
				return Failure("Could not remove value.");
			}
			return Success("Expert Override: value removed without backup.");
		}
		return Failure("No backup exists. Enable Expert Override to remove the value anyway.");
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
