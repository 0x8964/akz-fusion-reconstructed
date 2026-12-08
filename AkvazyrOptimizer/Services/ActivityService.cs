using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public class ActivityService
{
	private readonly string _file;

	private readonly object _sync = new object();

	public ActivityService()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_file = Path.Combine(text, "activity.jsonl");
	}

	public void Log(string area, string action, string details, bool success = true)
	{
		try
		{
			string text = JsonSerializer.Serialize(new ActivityEntry
			{
				Timestamp = DateTime.Now,
				Area = area,
				Action = action,
				Details = details,
				Success = success
			});
			lock (_sync)
			{
				File.AppendAllText(_file, text + Environment.NewLine);
			}
		}
		catch
		{
		}
	}

	public List<ActivityEntry> GetRecent(int max = 250)
	{
		try
		{
			lock (_sync)
			{
				if (!File.Exists(_file))
				{
					return new List<ActivityEntry>();
				}
				return (from x in File.ReadAllLines(_file).Reverse().Take(max)
						.Select((string line) =>
						{
							try
							{
								return JsonSerializer.Deserialize<ActivityEntry>(line);
							}
							catch
							{
								return (ActivityEntry)null;
							}
						})
					where x != null
					select x).Cast<ActivityEntry>().ToList();
			}
		}
		catch
		{
			return new List<ActivityEntry>();
		}
	}

	public void Clear()
	{
		try
		{
			lock (_sync)
			{
				File.WriteAllText(_file, string.Empty);
			}
		}
		catch
		{
		}
	}
}
