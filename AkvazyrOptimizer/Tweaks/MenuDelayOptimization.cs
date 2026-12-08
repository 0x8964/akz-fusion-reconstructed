using System;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public class MenuDelayOptimization : IOptimization
{
	private const string RegistryPath = "Control Panel\\Desktop";

	private const string RegistryValue = "MenuShowDelay";

	private const string TargetValue = "20";

	private readonly RegistryBackupService _backupService;

	public string Id => "menu";

	public string Category => "Visual";

	public MenuDelayOptimization(RegistryBackupService backupService)
	{
		_backupService = backupService;
	}

	public bool IsApplied()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Control Panel\\Desktop");
			return registryKey?.GetValue("MenuShowDelay")?.ToString() == "20";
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
				return Success("Already optimized.");
			}
			if (!_backupService.BackupValue(Id, RegistryHive.CurrentUser, "Control Panel\\Desktop", "MenuShowDelay") && !_backupService.AllowUnsafeApply)
			{
				return Failure("Could not create backup. Enable Expert Override in Settings to force apply.");
			}
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Control Panel\\Desktop", writable: true);
			registryKey.SetValue("MenuShowDelay", "20", RegistryValueKind.String);
			return IsApplied() ? Success("Menu delay optimized.") : Failure("Could not verify menu delay.");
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
			return Success("Previous menu delay restored.");
		}
		if (_backupService.AllowUnsafeApply)
		{
			if (!_backupService.DeleteValue(RegistryHive.CurrentUser, "Control Panel\\Desktop", "MenuShowDelay"))
			{
				return Failure("Could not remove value.");
			}
			return Success("Expert Override: menu delay value removed without backup.");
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
