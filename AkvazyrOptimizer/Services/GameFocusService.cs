using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace AkvazyrOptimizer.Services;

public sealed class GameFocusService : IDisposable
{
	private readonly ProcessManagerService _processes;

	private readonly ActivityService _activity;

	private readonly string _settingsFile;

	private readonly Timer _timer;

	private int? _activePid;

	private bool _disposed;

	public string TargetProcess { get; private set; } = "";

	public bool Enabled { get; private set; }

	public bool IsFocused => _activePid.HasValue;

	public string Status { get; private set; } = "Idle";

	public event EventHandler? StatusChanged;

	public GameFocusService(ProcessManagerService processes, ActivityService activity)
	{
		_processes = processes;
		_activity = activity;
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_settingsFile = Path.Combine(text, "game-focus.json");
		Load();
		_timer = new Timer((object? _) =>
		{
			Tick();
		}, null, 1500, 1500);
	}

	public void Configure(string processName, bool enabled)
	{
		TargetProcess = Normalize(processName);
		Enabled = enabled && !string.IsNullOrWhiteSpace(TargetProcess);
		if (!Enabled)
		{
			Restore();
		}
		Save();
		SetStatus(Enabled ? "Waiting" : "Idle");
	}

	public void Disable()
	{
		Enabled = false;
		Restore();
		Save();
		SetStatus("Idle");
	}

	private void Tick()
	{
		if (_disposed || !Enabled || string.IsNullOrWhiteSpace(TargetProcess))
		{
			return;
		}
		try
		{
			Process process = (from p in Process.GetProcessesByName(TargetProcess)
				orderby SafeMemory(p) descending
				select p).FirstOrDefault();
			if (process != null)
			{
				using (process)
				{
					if (_activePid != process.Id)
					{
						Restore();
						if (_processes.Focus(process.Id).ok)
						{
							_activePid = process.Id;
							_activity.Log("Game Focus", "Auto Focus", $"{TargetProcess}.exe PID {process.Id}");
							SetStatus("Focused");
						}
						else
						{
							SetStatus("Error");
						}
					}
					return;
				}
			}
			if (_activePid.HasValue)
			{
				Restore();
			}
			SetStatus("Waiting");
		}
		catch
		{
			SetStatus("Error");
		}
	}

	private void Restore()
	{
		if (_activePid.HasValue)
		{
			_processes.RestoreFocus();
			_activity.Log("Game Focus", "Restore", TargetProcess);
			_activePid = null;
		}
	}

	private void SetStatus(string status)
	{
		if (!(Status == status))
		{
			Status = status;
			StatusChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void Load()
	{
		try
		{
			if (File.Exists(_settingsFile))
			{
				Dictionary<string, string> dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_settingsFile));
				if (dictionary != null)
				{
					TargetProcess = (dictionary.TryGetValue("target", out var value) ? Normalize(value) : "");
					Enabled = dictionary.TryGetValue("enabled", out var value2) && value2.Equals("true", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(TargetProcess);
				}
			}
		}
		catch
		{
		}
	}

	private void Save()
	{
		try
		{
			File.WriteAllText(_settingsFile, JsonSerializer.Serialize(new Dictionary<string, string>
			{
				["target"] = TargetProcess,
				["enabled"] = Enabled.ToString().ToLowerInvariant()
			}, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	private static long SafeMemory(Process p)
	{
		try
		{
			return p.WorkingSet64;
		}
		catch
		{
			return 0L;
		}
	}

	private static string Normalize(string value)
	{
		string text = (value ?? "").Trim();
		if (text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text;
			text = text2.Substring(0, text2.Length - 4);
		}
		return text;
	}

	public void Dispose()
	{
		_disposed = true;
		_timer.Dispose();
		Restore();
	}
}
