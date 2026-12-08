using System;
using System.IO;
using System.Text;

namespace AkvazyrOptimizer.Services;

public static class AppDiagnostics
{
	private static readonly object Sync = new object();

	public static string LogPath
	{
		get
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
			Directory.CreateDirectory(text);
			return Path.Combine(text, "akz-crash.log");
		}
	}

	public static void Log(string message, Exception? ex = null)
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("============================================================");
			stringBuilder.AppendLine(DateTimeOffset.Now.ToString("O"));
			stringBuilder.AppendLine(message);
			if (ex != null)
			{
				stringBuilder.AppendLine(ex.ToString());
			}
			lock (Sync)
			{
				File.AppendAllText(LogPath, stringBuilder.ToString(), Encoding.UTF8);
			}
		}
		catch
		{
		}
	}
}
