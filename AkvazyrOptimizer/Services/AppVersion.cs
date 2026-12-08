using System;
using System.Reflection;

namespace AkvazyrOptimizer.Services;

public static class AppVersion
{
	public static string Current
	{
		get
		{
			string text = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
			if (!string.IsNullOrWhiteSpace(text))
			{
				int num = text.IndexOf('+');
				if (num < 0)
				{
					return text;
				}
				return text.Substring(0, num);
			}
			Version version = Assembly.GetExecutingAssembly().GetName().Version;
			if (version == null)
			{
				return "DEV";
			}
			return $"{version.Major}.{version.Minor}.{Math.Max(0, version.Build)}";
		}
	}
}
