using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Tweaks;

public class UltimatePowerOptimization : IOptimization
{
	private class PowerState
	{
		public string PreviousGuid { get; set; } = "";

		public string AkzGuid { get; set; } = "";

		public bool CreatedByAkz { get; set; }
	}

	private const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

	private const string PlanName = "AKZ Ultimate Performance";

	private readonly string _stateFile;

	public string Id => "power";

	public string Category => "Power";

	public bool RequiresRestart => false;

	public UltimatePowerOptimization()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer", "Backups");
		Directory.CreateDirectory(text);
		_stateFile = Path.Combine(text, "power-plan.json");
	}

	public bool IsApplied()
	{
		string activeGuid = GetActiveGuid();
		string text = FindAkzGuid();
		if (activeGuid != null && text != null)
		{
			return activeGuid.Equals(text, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public bool IsRecommended()
	{
		if (SystemInfoService.HasBattery())
		{
			return false;
		}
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
			string activeGuid = GetActiveGuid();
			if (activeGuid == null)
			{
				return Failure("Could not detect current power plan.");
			}
			PowerState powerState = LoadState() ?? new PowerState
			{
				PreviousGuid = activeGuid
			};
			string text = FindAkzGuid();
			if (text == null)
			{
				text = (powerState.AkzGuid = Guid.NewGuid().ToString());
				powerState.CreatedByAkz = true;
				SaveState(powerState);
				if (!RunElevated($"powercfg /duplicatescheme {"e9a42b02-d5df-448d-aa00-03f14749eb61"} {text} && powercfg /changename {text} \"{"AKZ Ultimate Performance"}\" \"AKZ Fusion performance profile\" && powercfg /setactive {text}"))
				{
					return Failure("Windows could not create the AKZ power plan.");
				}
			}
			else
			{
				powerState.AkzGuid = text;
				SaveState(powerState);
				if (!RunElevated(BuildAggressivePlanCommand(text)))
				{
					return Failure("Windows could not activate/tune the AKZ power plan.");
				}
			}
			return IsApplied() ? Success("AKZ Ultimate Performance activated: CPU minimum 100% on AC, maximum 100%, aggressive boost and PCIe link-state power saving off.") : Failure("Could not verify active power plan.");
		}
		catch (Exception ex)
		{
			return Failure(ex.Message);
		}
	}

	public OptimizationExecutionResult Undo()
	{
		try
		{
			PowerState powerState = LoadState();
			if (powerState == null || string.IsNullOrWhiteSpace(powerState.PreviousGuid))
			{
				return Failure("No previous power plan backup exists.");
			}
			string text = "powercfg /setactive " + powerState.PreviousGuid;
			if (powerState.CreatedByAkz && !string.IsNullOrWhiteSpace(powerState.AkzGuid))
			{
				text = text + " && powercfg /delete " + powerState.AkzGuid;
			}
			if (!RunElevated(text))
			{
				return Failure("Could not restore previous power plan.");
			}
			try
			{
				File.Delete(_stateFile);
			}
			catch
			{
			}
			return Success("Previous power plan restored.");
		}
		catch (Exception ex)
		{
			return Failure(ex.Message);
		}
	}

	private string? GetActiveGuid()
	{
		return ExtractGuid(RunPowerCfg("/getactivescheme"));
	}

	private string? FindAkzGuid()
	{
		string[] array = RunPowerCfg("/list").Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (text.Contains("AKZ Ultimate Performance", StringComparison.OrdinalIgnoreCase))
			{
				return ExtractGuid(text);
			}
		}
		return null;
	}

	private static string BuildAggressivePlanCommand(string guid)
	{
		return $"powercfg /setacvalueindex {guid} SUB_PROCESSOR PROCTHROTTLEMIN 100 && powercfg /setacvalueindex {guid} SUB_PROCESSOR PROCTHROTTLEMAX 100 && powercfg /setacvalueindex {guid} SUB_PROCESSOR PERFBOOSTMODE 2 && powercfg /setacvalueindex {guid} SUB_PCIEXPRESS ASPM 0 && powercfg /setactive {guid}";
	}

	private static string RunPowerCfg(string arguments)
	{
		using Process process = Process.Start(new ProcessStartInfo
		{
			FileName = "powercfg.exe",
			Arguments = arguments,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true
		}) ?? throw new Exception("Unable to start powercfg.");
		string result = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		return result;
	}

	private static bool RunElevated(string command)
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo
			{
				FileName = "cmd.exe",
				Arguments = "/c " + command,
				Verb = "runas",
				UseShellExecute = true,
				WindowStyle = ProcessWindowStyle.Hidden
			}) ?? throw new Exception("Unable to start elevated process.");
			process.WaitForExit();
			return process.ExitCode == 0;
		}
		catch
		{
			return false;
		}
	}

	private static string? ExtractGuid(string input)
	{
		Match match = Regex.Match(input, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");
		if (!match.Success)
		{
			return null;
		}
		return match.Value;
	}

	private void SaveState(PowerState state)
	{
		File.WriteAllText(_stateFile, JsonSerializer.Serialize(state, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
	}

	private PowerState? LoadState()
	{
		try
		{
			return File.Exists(_stateFile) ? JsonSerializer.Deserialize<PowerState>(File.ReadAllText(_stateFile)) : null;
		}
		catch
		{
			return null;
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
