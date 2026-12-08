using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public class CleanupService
{
	private sealed record Target(string Id, string Title, string Description, string Risk, bool DefaultSelected, string[] Paths, string? Pattern = null);

	private static readonly Target[] Targets;

	public List<CleanupItem> ScanDetailed()
	{
		List<CleanupItem> list = new List<CleanupItem>();
		Target[] targets = Targets;
		foreach (Target target in targets)
		{
			long num = 0L;
			string[] paths = target.Paths;
			foreach (string path in paths)
			{
				num += ((target.Pattern == null) ? GetDirectorySizeSafe(path) : GetPatternSizeSafe(path, target.Pattern));
			}
			list.Add(new CleanupItem
			{
				Id = target.Id,
				Title = target.Title,
				Description = target.Description,
				Risk = target.Risk,
				Bytes = num,
				DefaultSelected = target.DefaultSelected
			});
		}
		return list;
	}

	public long ScanTempBytes()
	{
		return ScanDetailed().Where((CleanupItem x) =>
		{
			string id = x.Id;
			return id == "userTemp" || id == "windowsTemp";
		}).Sum((CleanupItem x) => x.Bytes);
	}

	public long CleanSelected(IEnumerable<string> ids)
	{
		HashSet<string> selected = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
		long num = 0L;
		foreach (Target item in Targets.Where((Target x) => selected.Contains(x.Id)))
		{
			string[] paths = item.Paths;
			foreach (string path in paths)
			{
				num += ((item.Pattern == null) ? CleanDirectorySafe(path) : CleanPatternSafe(path, item.Pattern));
			}
		}
		return num;
	}

	public long CleanTempFiles()
	{
		return CleanSelected(new string[2] { "userTemp", "windowsTemp" });
	}

	public static string FormatBytes(long bytes)
	{
		if (bytes < 1073741824)
		{
			if (bytes < 1048576)
			{
				if (bytes < 1024)
				{
					return $"{bytes} B";
				}
				return $"{(double)bytes / 1024.0:F0} KB";
			}
			return $"{(double)bytes / 1024.0 / 1024.0:F1} MB";
		}
		return $"{(double)bytes / 1024.0 / 1024.0 / 1024.0:F2} GB";
	}

	private static long GetPatternSizeSafe(string path, string pattern)
	{
		long num = 0L;
		try
		{
			foreach (string item in Directory.EnumerateFiles(path, pattern, SearchOption.TopDirectoryOnly))
			{
				try
				{
					num += new FileInfo(item).Length;
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static long CleanPatternSafe(string path, string pattern)
	{
		long num = 0L;
		try
		{
			foreach (string item in Directory.EnumerateFiles(path, pattern, SearchOption.TopDirectoryOnly))
			{
				try
				{
					long length = new FileInfo(item).Length;
					File.Delete(item);
					num += length;
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static long GetDirectorySizeSafe(string path)
	{
		long num = 0L;
		try
		{
			foreach (string item in Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly))
			{
				try
				{
					num += new FileInfo(item).Length;
				}
				catch
				{
				}
			}
			foreach (string item2 in Directory.EnumerateDirectories(path))
			{
				try
				{
					num += GetDirectorySizeSafe(item2);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static long CleanDirectorySafe(string path)
	{
		long num = 0L;
		try
		{
			foreach (string item in Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly))
			{
				try
				{
					long length = new FileInfo(item).Length;
					File.Delete(item);
					num += length;
				}
				catch
				{
				}
			}
			foreach (string item2 in Directory.EnumerateDirectories(path))
			{
				try
				{
					num += CleanDirectorySafe(item2);
					Directory.Delete(item2, recursive: false);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return num;
	}

	static CleanupService()
	{
		Target[] array = new Target[12]
		{
			new Target("userTemp", "User temporary files", "Temporary files created by apps for the current Windows user.", "Safe", DefaultSelected: true, new string[1] { Path.GetTempPath() }),
			new Target("windowsTemp", "Windows temporary files", "Temporary operating-system files. Files currently in use are skipped.", "Safe", DefaultSelected: true, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp") }),
			new Target("crashDumps", "Application crash dumps", "Old local application crash dumps used for debugging.", "Safe", DefaultSelected: true, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps") }),
			new Target("dxShader", "DirectX shader cache", "Compiled shader cache. Games rebuild it automatically when needed.", "Rebuildable", DefaultSelected: true, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache") }),
			new Target("nvidiaCache", "NVIDIA shader cache", "NVIDIA DirectX/OpenGL caches. Only present on NVIDIA systems and rebuilt automatically.", "Rebuildable", DefaultSelected: false, new string[2]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NVIDIA", "DXCache"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NVIDIA", "GLCache")
			}),
			new Target("amdCache", "AMD shader cache", "AMD DirectX/OpenGL caches. Only present on AMD systems and rebuilt automatically.", "Rebuildable", DefaultSelected: false, new string[2]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AMD", "DxCache"),
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AMD", "GLCache")
			}),
			new Target("thumbCache", "Explorer thumbnail cache", "Thumbnail database files. Explorer recreates them as folders are browsed.", "Rebuildable", DefaultSelected: true, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Explorer") }, "thumbcache_*.db"),
			new Target("wer", "Windows error reports", "Local Windows Error Reporting data. Useful only for troubleshooting old crashes.", "Optional", DefaultSelected: false, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "WER") }),
			new Target("prefetch", "Windows Prefetch files", "Advanced/rebuildable launch traces. Windows recreates them; cleaning may temporarily make launches slower.", "Advanced", DefaultSelected: false, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch") }),
			null,
			null,
			null
		};
		string[] array2 = new string[1];
		InlineArray7<string> buffer = default;
		buffer[0] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		buffer[1] = "Microsoft";
		buffer[2] = "Edge";
		buffer[3] = "User Data";
		buffer[4] = "Default";
		buffer[5] = "Cache";
		buffer[6] = "Cache_Data";
		array2[0] = Path.Combine(buffer);
		array[9] = new Target("edgeCache", "Microsoft Edge cache", "Default-profile web cache only. AKZ does not target cookies, passwords, login data, history or browser profiles.", "Optional", DefaultSelected: false, array2);
		string[] array3 = new string[1];
		InlineArray7<string> buffer2 = default;
		buffer2[0] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		buffer2[1] = "Google";
		buffer2[2] = "Chrome";
		buffer2[3] = "User Data";
		buffer2[4] = "Default";
		buffer2[5] = "Cache";
		buffer2[6] = "Cache_Data";
		array3[0] = Path.Combine(buffer2);
		array[10] = new Target("chromeCache", "Google Chrome cache", "Default-profile web cache only. AKZ does not target cookies, passwords, login data, history or browser profiles.", "Optional", DefaultSelected: false, array3);
		array[11] = new Target("inetCache", "Windows INetCache", "Legacy Windows web/cache data. Does not target saved credentials or account profiles.", "Optional", DefaultSelected: false, new string[1] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "INetCache") });
		Targets = array;
	}
}
