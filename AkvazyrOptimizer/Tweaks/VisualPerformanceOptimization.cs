using System;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public class VisualPerformanceOptimization : IOptimization
{
	private sealed record Setting(string BackupId, string Path, string Name, object Value, RegistryValueKind Kind);

	private readonly RegistryBackupService _backupService;

	private readonly Setting[] _settings = new Setting[6]
	{
		new Setting("visual-taskbar", "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", 0, RegistryValueKind.DWord),
		new Setting("visual-alpha", "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewAlphaSelect", 0, RegistryValueKind.DWord),
		new Setting("visual-shadow", "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewShadow", 0, RegistryValueKind.DWord),
		new Setting("visual-peek", "Software\\Microsoft\\Windows\\DWM", "EnableAeroPeek", 0, RegistryValueKind.DWord),
		new Setting("visual-transparency", "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", 0, RegistryValueKind.DWord),
		new Setting("visual-minanimate", "Control Panel\\Desktop\\WindowMetrics", "MinAnimate", "0", RegistryValueKind.String)
	};

	public string Id => "visual";

	public string Category => "Visual";

	public VisualPerformanceOptimization(RegistryBackupService backupService)
	{
		_backupService = backupService;
	}

	public bool IsApplied()
	{
		try
		{
			Setting[] settings = _settings;
			foreach (Setting setting in settings)
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(setting.Path);
				object obj = registryKey?.GetValue(setting.Name);
				if (obj == null || obj.ToString() != setting.Value.ToString())
				{
					return false;
				}
			}
			return true;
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
				return Success("Already active.");
			}
			Setting[] settings = _settings;
			foreach (Setting setting in settings)
			{
				if (!_backupService.BackupValue(setting.BackupId, RegistryHive.CurrentUser, setting.Path, setting.Name) && !_backupService.AllowUnsafeApply)
				{
					return Failure("Could not back up " + setting.Name + ". Enable Expert Override in Settings to force apply.");
				}
			}
			settings = _settings;
			foreach (Setting setting2 in settings)
			{
				using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(setting2.Path, writable: true);
				registryKey.SetValue(setting2.Name, setting2.Value, setting2.Kind);
			}
			return IsApplied() ? Success("Visual performance profile applied.") : Failure("Could not verify all visual settings.");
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
		Setting[] settings = _settings;
		foreach (Setting setting in settings)
		{
			if (_backupService.HasBackup(setting.BackupId))
			{
				flag = true;
				flag2 &= _backupService.RestoreValue(setting.BackupId);
			}
			else if (_backupService.AllowUnsafeApply)
			{
				flag2 &= _backupService.DeleteValue(RegistryHive.CurrentUser, setting.Path, setting.Name);
			}
		}
		if (!flag && _backupService.AllowUnsafeApply)
		{
			if (!flag2)
			{
				return Failure("Some values could not be removed.");
			}
			return Success("Expert Override: visual values removed without backup.");
		}
		if (!flag)
		{
			return Failure("No backup exists. Enable Expert Override to remove the values anyway.");
		}
		if (!flag2)
		{
			return Failure("Some visual settings could not be restored.");
		}
		return Success("Previous visual settings restored.");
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
