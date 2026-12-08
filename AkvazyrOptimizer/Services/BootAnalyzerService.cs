using System;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Xml.Linq;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public sealed class BootAnalyzerService
{
	private const string LogName = "Microsoft-Windows-Diagnostics-Performance/Operational";

	public BootAnalysisResult Analyze()
	{
		BootAnalysisResult bootAnalysisResult = new BootAnalysisResult();
		try
		{
			string query = "*[System[(EventID=100)]]";
			using EventLogReader eventLogReader = new EventLogReader(new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName, query)
			{
				ReverseDirection = true
			});
			using EventRecord eventRecord = eventLogReader.ReadEvent();
			if (eventRecord != null)
			{
				bootAnalysisResult.LastBootEvent = eventRecord.TimeCreated;
				ParseBootEvent(eventRecord.ToXml(), bootAnalysisResult);
			}
			DateTime dateTime = DateTime.Now.AddDays(-7.0);
			string query2 = "*[System[(EventID=101)]]";
			using EventLogReader eventLogReader2 = new EventLogReader(new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName, query2)
			{
				ReverseDirection = true
			});
			for (int i = 0; i < 30; i++)
			{
				using EventRecord eventRecord2 = eventLogReader2.ReadEvent();
				if (eventRecord2 == null || (eventRecord2.TimeCreated.HasValue && eventRecord2.TimeCreated.Value < dateTime))
				{
					break;
				}
				string text = ExtractData(eventRecord2.ToXml(), "FileName") ?? ExtractData(eventRecord2.ToXml(), "FriendlyName") ?? ExtractData(eventRecord2.ToXml(), "Name");
				string text2 = ExtractData(eventRecord2.ToXml(), "TotalTime");
				if (!string.IsNullOrWhiteSpace(text))
				{
					string text3 = (string.IsNullOrWhiteSpace(text2) ? text : (text + " • " + FormatMs(text2)));
					if (!bootAnalysisResult.SlowApplications.Contains(text3, StringComparer.OrdinalIgnoreCase))
					{
						bootAnalysisResult.SlowApplications.Add(text3);
					}
				}
				if (bootAnalysisResult.SlowApplications.Count >= 6)
				{
					break;
				}
				continue;
			}
		}
		catch
		{
		}
		int valueOrDefault = bootAnalysisResult.BootDurationMs.GetValueOrDefault();
		string quality;
		if (valueOrDefault < 35000)
		{
			if (valueOrDefault <= 0)
			{
				quality = "Unknown";
			}
			else
			{
				quality = ((valueOrDefault >= 20000) ? "Good" : "Excellent");
			}
		}
		else
		{
			quality = ((valueOrDefault >= 60000) ? "Slow" : "Attention");
		}
		bootAnalysisResult.Quality = quality;
		return bootAnalysisResult;
	}

	private static void ParseBootEvent(string xml, BootAnalysisResult result)
	{
		result.BootDurationMs = ParseInt(ExtractData(xml, "BootTime"));
		result.MainPathBootMs = ParseInt(ExtractData(xml, "MainPathBootTime"));
		result.PostBootMs = ParseInt(ExtractData(xml, "BootPostBootTime"));
	}

	private static string? ExtractData(string xml, string name)
	{
		try
		{
			XDocument xDocument = XDocument.Parse(xml);
			XNamespace xNamespace = "http://schemas.microsoft.com/win/2004/08/events/event";
			return xDocument.Descendants(xNamespace + "Data").FirstOrDefault((XElement x) => string.Equals((string?)x.Attribute("Name"), name, StringComparison.OrdinalIgnoreCase))?.Value;
		}
		catch
		{
			return null;
		}
	}

	private static int? ParseInt(string? value)
	{
		if (!int.TryParse(value, out var result))
		{
			return null;
		}
		return result;
	}

	private static string FormatMs(string raw)
	{
		if (!int.TryParse(raw, out var result))
		{
			return raw;
		}
		return $"{(double)result / 1000.0:F1}s";
	}
}
