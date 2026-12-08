using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public sealed class OptimizationSessionService
{
	private readonly string _file;

	private readonly object _sync = new object();

	public OptimizationSessionService()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_file = Path.Combine(text, "optimization-sessions.json");
	}

	public void Record(string name, IEnumerable<string> optimizationIds, int scoreBefore = 0, int scoreAfter = 0)
	{
		List<string> list = optimizationIds.Where((string x) => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count == 0)
		{
			return;
		}
		lock (_sync)
		{
			List<OptimizationSession> list2 = LoadInternal();
			list2.Insert(0, new OptimizationSession
			{
				Timestamp = DateTime.Now,
				Name = name,
				OptimizationIds = list,
				ScoreBefore = scoreBefore,
				ScoreAfter = scoreAfter
			});
			if (list2.Count > 40)
			{
				list2 = list2.Take(40).ToList();
			}
			SaveInternal(list2);
		}
	}

	public OptimizationSession? GetLast()
	{
		lock (_sync)
		{
			return LoadInternal().FirstOrDefault();
		}
	}

	public List<OptimizationSession> GetRecent(int max = 20)
	{
		lock (_sync)
		{
			return LoadInternal().Take(max).ToList();
		}
	}

	public void UpdateLastScores(int before, int after)
	{
		lock (_sync)
		{
			List<OptimizationSession> list = LoadInternal();
			if (list.Count != 0)
			{
				list[0].ScoreBefore = before;
				list[0].ScoreAfter = after;
				SaveInternal(list);
			}
		}
	}

	public void RemoveLast()
	{
		lock (_sync)
		{
			List<OptimizationSession> list = LoadInternal();
			if (list.Count != 0)
			{
				list.RemoveAt(0);
				SaveInternal(list);
			}
		}
	}

	private List<OptimizationSession> LoadInternal()
	{
		try
		{
			if (!File.Exists(_file))
			{
				return new List<OptimizationSession>();
			}
			return JsonSerializer.Deserialize<List<OptimizationSession>>(File.ReadAllText(_file)) ?? new List<OptimizationSession>();
		}
		catch
		{
			return new List<OptimizationSession>();
		}
	}

	private void SaveInternal(List<OptimizationSession> sessions)
	{
		try
		{
			File.WriteAllText(_file, JsonSerializer.Serialize(sessions, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}
}
