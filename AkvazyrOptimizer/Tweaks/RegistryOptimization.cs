using System;
using System.Collections.Generic;
using System.Linq;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public sealed class RegistryOptimization : IOptimization
{
	private readonly RegistryBackupService _backup;

	private readonly RegistrySetting[] _settings;

	private readonly bool _recommended;

	public string Id { get; }

	public string Category { get; }

	public string Risk { get; }

	public bool RequiresRestart { get; }

	public bool IsAdvanced { get; }

	public RegistryOptimization(RegistryBackupService backup, string id, string category, IEnumerable<RegistrySetting> settings, bool recommended = true, string risk = "Safe", bool requiresRestart = false, bool advanced = false)
	{
		_backup = backup;
		Id = id;
		Category = category;
		_settings = settings.ToArray();
		_recommended = recommended;
		Risk = risk;
		RequiresRestart = requiresRestart;
		IsAdvanced = advanced;
	}

	public bool IsApplied()
	{
		try
		{
			RegistrySetting[] settings = _settings;
			foreach (RegistrySetting registrySetting in settings)
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey(registrySetting.Hive, RegistryView.Default);
				using RegistryKey registryKey2 = registryKey.OpenSubKey(registrySetting.Path);
				if (!ValuesEqual(registryKey2?.GetValue(registrySetting.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames), registrySetting.Value, registrySetting.Kind))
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
		if (_recommended)
		{
			return !IsApplied();
		}
		return false;
	}

	public OptimizationExecutionResult Apply()
	{
		try
		{
			if (IsApplied())
			{
				return Success("Already applied.");
			}
			bool flag = false;
			for (int i = 0; i < _settings.Length; i++)
			{
				RegistrySetting registrySetting = _settings[i];
				if (!_backup.BackupValue($"{Id}-{i}", registrySetting.Hive, registrySetting.Path, registrySetting.Name))
				{
					flag = true;
					if (!_backup.AllowUnsafeApply)
					{
						return Failure("Could not back up " + registrySetting.Name + ". Enable Expert Override in Settings to force apply without backup.");
					}
				}
			}
			RegistrySetting[] settings = _settings;
			foreach (RegistrySetting registrySetting2 in settings)
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey(registrySetting2.Hive, RegistryView.Default);
				using RegistryKey registryKey2 = registryKey.CreateSubKey(registrySetting2.Path, writable: true);
				registryKey2.SetValue(registrySetting2.Name, registrySetting2.Value, registrySetting2.Kind);
			}
			if (!IsApplied())
			{
				return Failure("Windows did not accept one or more values.");
			}
			string text = (RequiresRestart ? "Applied. Restart/sign-out may be required." : "Applied successfully.");
			if (flag)
			{
				text += " Expert Override: one or more original values could not be backed up.";
			}
			return Success(text);
		}
		catch (UnauthorizedAccessException)
		{
			return Failure("Administrator rights are required for this tweak.");
		}
		catch (Exception ex2)
		{
			return Failure(ex2.Message);
		}
	}

	public OptimizationExecutionResult Undo()
	{
		bool flag = false;
		bool flag2 = true;
		for (int num = _settings.Length - 1; num >= 0; num--)
		{
			string tweakId = $"{Id}-{num}";
			if (_backup.HasBackup(tweakId))
			{
				flag = true;
				flag2 &= _backup.RestoreValue(tweakId);
			}
			else if (_backup.AllowUnsafeApply)
			{
				RegistrySetting registrySetting = _settings[num];
				flag2 &= _backup.DeleteValue(registrySetting.Hive, registrySetting.Path, registrySetting.Name);
			}
		}
		if (!flag && !_backup.AllowUnsafeApply)
		{
			return Failure("No backup exists for this tweak. Enable Expert Override to remove the AKZ value anyway.");
		}
		if (!flag2)
		{
			return Failure("One or more values could not be restored/removed.");
		}
		return Success(flag ? "Previous value(s) restored." : "Expert Override: AKZ value(s) removed without a backup.");
	}

	private static bool ValuesEqual(object? current, object wanted, RegistryValueKind kind)
	{
		if (current == null)
		{
			return false;
		}
		try
		{
			return kind switch
			{
				RegistryValueKind.DWord => Convert.ToInt32(current) == Convert.ToInt32(wanted), 
				RegistryValueKind.QWord => Convert.ToInt64(current) == Convert.ToInt64(wanted), 
				_ => string.Equals(current.ToString(), wanted.ToString(), StringComparison.OrdinalIgnoreCase), 
			};
		}
		catch
		{
			return false;
		}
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
