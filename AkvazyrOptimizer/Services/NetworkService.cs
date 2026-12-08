using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public class NetworkService
{
	public List<NetworkAdapterInfo> GetAdapters()
	{
		List<NetworkAdapterInfo> list = new List<NetworkAdapterInfo>();
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			try
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				{
					IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
					UnicastIPAddressInformation unicastIPAddressInformation = iPProperties.UnicastAddresses.FirstOrDefault((UnicastIPAddressInformation x) => x.Address.AddressFamily == AddressFamily.InterNetwork);
					list.Add(new NetworkAdapterInfo
					{
						Name = networkInterface.Name,
						Description = networkInterface.Description,
						Type = networkInterface.NetworkInterfaceType.ToString(),
						Speed = ((networkInterface.Speed > 0) ? $"{(double)networkInterface.Speed / 1000000.0:F0} Mbps" : "Unknown"),
						Ip = (unicastIPAddressInformation?.Address.ToString() ?? "No IPv4"),
						Dns = string.Join(", ", iPProperties.DnsAddresses.Where((IPAddress x) => x.AddressFamily == AddressFamily.InterNetwork)),
						InterfaceIndex = (iPProperties.GetIPv4Properties()?.Index ?? 0)
					});
				}
			}
			catch
			{
			}
		}
		return list;
	}

	public async Task<(bool ok, long ms, string message)> PingAsync(string host)
	{
		try
		{
			using Ping p = new Ping();
			PingReply pingReply = await p.SendPingAsync(host, 2500);
			return (pingReply.Status == IPStatus.Success) ? (ok: true, ms: pingReply.RoundtripTime, message: $"{pingReply.RoundtripTime} ms") : (ok: false, ms: 0L, message: pingReply.Status.ToString());
		}
		catch (Exception ex)
		{
			return (ok: false, ms: 0L, message: ex.Message);
		}
	}

	public (bool ok, string message) SetDns(string preset)
	{
		string command;
		if (preset == "cloudflare")
		{
			command = "Get-NetAdapter | Where-Object Status -eq 'Up' | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ServerAddresses ('1.1.1.1','1.0.0.1') }";
		}
		else
		{
			command = ((!(preset == "google")) ? "Get-NetAdapter | Where-Object Status -eq 'Up' | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ResetServerAddresses }" : "Get-NetAdapter | Where-Object Status -eq 'Up' | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ServerAddresses ('8.8.8.8','8.8.4.4') }");
		}
		return RunPowerShell(command);
	}

	public string GetMtuText()
	{
		try
		{
			using Process process = Process.Start(new ProcessStartInfo("netsh", "interface ipv4 show subinterfaces")
			{
				UseShellExecute = false,
				RedirectStandardOutput = true,
				CreateNoWindow = true
			});
			string text = process.StandardOutput.ReadToEnd();
			process.WaitForExit(3000);
			return text.Trim();
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	private static (bool ok, string message) RunPowerShell(string command)
	{
		try
		{
			string text = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
			Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + text)
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			});
			return (ok: true, message: "Windows accepted the DNS change request. Administrator approval may appear.");
		}
		catch (Exception ex)
		{
			return (ok: false, message: ex.Message);
		}
	}
}
