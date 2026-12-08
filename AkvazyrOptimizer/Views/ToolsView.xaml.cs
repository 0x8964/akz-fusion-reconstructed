using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class ToolsView : UserControl, IComponentConnector
{
	private readonly SystemToolsService _tools;

	private readonly LanguageService _language;

	public ToolsView(SystemToolsService tools, LanguageService language)
	{
		InitializeComponent();
		_tools = tools;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		ApplyLanguage();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("tools.title");
		SubtitleText.Text = _language.T("tools.subtitle");
		NetworkTitle.Text = _language.T("tools.network");
		RepairTitle.Text = _language.T("tools.repair");
		ShortcutsTitle.Text = _language.T("tools.shortcuts");
		FlushDnsButton.Content = _language.T("tools.flushdns");
		WinsockButton.Content = _language.T("tools.winsock");
		TcpButton.Content = _language.T("tools.tcp");
		SfcButton.Content = _language.T("tools.sfc");
		DismButton.Content = _language.T("tools.dism");
		ExplorerButton.Content = _language.T("tools.explorer");
		TaskManagerButton.Content = _language.T("tools.taskmgr");
		StartupButton.Content = _language.T("tools.startup");
		GraphicsButton.Content = _language.T("tools.graphics");
		GameModeButton.Content = _language.T("tools.gamemode");
		TempButton.Content = _language.T("tools.temp");
		AdminNote.Text = _language.T("tools.adminnote");
	}

	private void Result(bool ok)
	{
		if (!ok)
		{
			MessageBox.Show(_language.T("tools.failed"), "AKZ Fusion", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void FlushDns_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.FlushDns());
	}

	private void Winsock_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.ResetWinsock());
	}

	private void Tcp_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.ResetTcpIp());
	}

	private void Sfc_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.RunSfc());
	}

	private void Dism_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.RunDism());
	}

	private void Explorer_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.RestartExplorer());
	}

	private void TaskManager_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenTaskManager());
	}

	private void Startup_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenStartupSettings());
	}

	private void Graphics_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenGraphicsSettings());
	}

	private void GameMode_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenGameModeSettings());
	}

	private void Temp_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenTempFolder());
	}

	private void DeviceManager_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenDeviceManager());
	}

	private void Services_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenServices());
	}

	private void TaskScheduler_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenTaskScheduler());
	}

	private void NetworkConnections_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenNetworkConnections());
	}

	private void PowerOptions_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenPowerOptions());
	}

	private void WindowsUpdate_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenWindowsUpdate());
	}

	private void Storage_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenStorageSettings());
	}

	private void EventViewer_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenEventViewer());
	}

	private void ResourceMonitor_Click(object sender, RoutedEventArgs e)
	{
		Result(_tools.OpenResourceMonitor());
	}
}
