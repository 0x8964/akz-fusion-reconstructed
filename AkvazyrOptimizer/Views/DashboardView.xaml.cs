using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class DashboardView : UserControl, IComponentConnector
{
	private readonly SystemInfoService _systemInfo;

	private readonly SystemScanService _scanService;

	private readonly OptimizationManager _optimizationManager;

	private readonly LanguageService _language;

	private readonly OptimizationSessionService _sessions;

	private List<ScanResult> _results = new List<ScanResult>();

	private bool Ro => _language.CurrentLanguage == "ro";

	public DashboardView(SystemInfoService systemInfo, SystemScanService scanService, OptimizationManager optimizationManager, LanguageService language, OptimizationSessionService sessions)
	{
		InitializeComponent();
		_systemInfo = systemInfo;
		_scanService = scanService;
		_optimizationManager = optimizationManager;
		_language = language;
		_sessions = sessions;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		ApplyLanguage();
		RefreshAll();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("dashboard.title");
		SubtitleText.Text = _language.T("dashboard.subtitle");
		ScoreLabel.Text = _language.T("dashboard.score");
		QuickTitle.Text = _language.T("dashboard.quick");
		QuickDesc.Text = _language.T("dashboard.quick.desc");
		QuickProfileText.Text = (Ro ? "PROFIL AKZ BLACK + GAMING" : "AKZ BLACK + GAMING PROFILE");
		QuickFlowText.Text = (Ro ? "Backup → Aplicare → Verificare → Undo" : "Backup → Apply → Verify → Undo");
		OptimizeButton.Content = _language.T("dashboard.optimize");
		RescanButton.Content = _language.T("dashboard.rescan");
		DetailsButton.Content = _language.T("dashboard.details");
		PointsTitle.Text = _language.T("dashboard.points");
		HardwareTitle.Text = _language.T("dashboard.hardware");
		DetailsHeaderText.Text = _language.T("dashboard.details");
		DriveLabel.Text = (Ro ? "DISK SISTEM" : "SYSTEM DRIVE");
		StartupAppsLabel.Text = (Ro ? "APLICATII PORNIRE" : "STARTUP APPS");
		LastOptimizationTitle.Text = (Ro ? "Ultima optimizare" : "Last optimization");
		StartupLabel.Text = _language.T("cat.startup");
		StorageLabel.Text = _language.T("cat.storage");
		GamingLabel.Text = _language.T("cat.gaming");
		InputLabel.Text = _language.T("cat.input");
		PowerLabel.Text = _language.T("cat.power");
		VisualLabel.Text = _language.T("cat.visual");
		BackgroundLabel.Text = _language.T("cat.background");
		MaintenanceLabel.Text = _language.T("cat.maintenance");
		RenderResults();
	}

	private void RefreshAll()
	{
		CpuText.Text = _systemInfo.GetCpuName();
		GpuText.Text = _systemInfo.GetGpuName();
		RamText.Text = _systemInfo.GetRamInfo();
		WindowsText.Text = _systemInfo.GetWindowsVersion();
		DriveText.Text = _systemInfo.GetSystemDriveInfo();
		UptimeText.Text = _systemInfo.GetUptime();
		StartupAppsText.Text = _systemInfo.GetStartupAppCount().ToString();
		_results = _scanService.Scan();
		int num = _scanService.CalculateScore(_results);
		ScoreBreakdown breakdown = _scanService.CalculateBreakdown(_results);
		ScoreText.Text = num.ToString();
		int num2 = Enumerable.Count(_results, (ScanResult x) => x.Severity != ScanSeverity.Good);
		TextBlock issuesText = IssuesText;
		issuesText.Text = num2 switch
		{
			0 => _language.T("dashboard.noissues"), 
			1 => _language.T("dashboard.oneissue"), 
			_ => string.Format(_language.T("dashboard.issues"), num2), 
		};
		TextBlock statusText = StatusText;
		string text;
		if (num >= 75)
		{
			text = ((num < 90) ? _language.T("dashboard.canopt") : _language.T("dashboard.great"));
		}
		else
		{
			text = ((num < 50) ? _language.T("dashboard.attention") : _language.T("dashboard.recommended"));
		}
		statusText.Text = text;
		SetBreakdown(breakdown);
		RenderResults();
	}

	private void SetBreakdown(ScoreBreakdown b)
	{
		StartupScoreText.Text = $"{b.Startup}/10";
		StorageScoreText.Text = $"{b.Storage}/15";
		GamingScoreText.Text = $"{b.Gaming}/20";
		InputScoreText.Text = $"{b.Input}/10";
		PowerScoreText.Text = $"{b.Power}/15";
		VisualScoreText.Text = $"{b.Visual}/10";
		BackgroundScoreText.Text = $"{b.Background}/10";
		MaintenanceScoreText.Text = $"{b.Maintenance}/10";
		StartupProgress.Value = b.Startup;
		StorageProgress.Value = b.Storage;
		GamingProgress.Value = b.Gaming;
		InputProgress.Value = b.Input;
		PowerProgress.Value = b.Power;
		VisualProgress.Value = b.Visual;
		BackgroundProgress.Value = b.Background;
		MaintenanceProgress.Value = b.Maintenance;
	}

	private void RenderResults()
	{
		if (ResultsPanel == null)
		{
			return;
		}
		ResultsPanel.Children.Clear();
		foreach (ScanResult result in _results)
		{
			SolidColorBrush solidColorBrush = result.Severity switch
			{
				ScanSeverity.Good => (SolidColorBrush)FindResource("GreenBrush"), 
				ScanSeverity.Warning => (SolidColorBrush)FindResource("YellowBrush"), 
				_ => (SolidColorBrush)FindResource("RedBrush"), 
			};
			string text = result.Severity switch
			{
				ScanSeverity.Good => Ro ? "BUN" : "GOOD", 
				ScanSeverity.Warning => Ro ? "ATENTIE" : "WARNING", 
				_ => Ro ? "CRITIC" : "CRITICAL", 
			};
			Border border = new Border
			{
				Background = new SolidColorBrush(Color.FromRgb(21, 24, 36)),
				BorderBrush = (Brush)FindResource("BorderBrush"),
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(10.0),
				Padding = new Thickness(16.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
			};
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(5.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(14.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			Border element = new Border
			{
				Background = solidColorBrush,
				CornerRadius = new CornerRadius(4.0)
			};
			Grid.SetColumn(element, 0);
			grid.Children.Add(element);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = result.Title,
				FontSize = 14.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = result.Description,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
			});
			Grid.SetColumn(stackPanel, 2);
			grid.Children.Add(stackPanel);
			StackPanel stackPanel2 = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center,
				HorizontalAlignment = HorizontalAlignment.Right
			};
			stackPanel2.Children.Add(new TextBlock
			{
				Text = text,
				Foreground = solidColorBrush,
				FontSize = 11.0,
				FontWeight = FontWeights.Bold,
				HorizontalAlignment = HorizontalAlignment.Right
			});
			stackPanel2.Children.Add(new TextBlock
			{
				Text = ((result.ScorePenalty == 0) ? (Ro ? "0 pct" : "0 pts") : $"-{result.ScorePenalty} {(Ro ? "pct" : "pts")}"),
				Foreground = (Brush)FindResource("MutedBrush"),
				FontSize = 11.0,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
				HorizontalAlignment = HorizontalAlignment.Right
			});
			Grid.SetColumn(stackPanel2, 3);
			grid.Children.Add(stackPanel2);
			border.Child = grid;
			ResultsPanel.Children.Add(border);
		}
	}

	private async void OptimizeButton_Click(object sender, RoutedEventArgs e)
	{
		OptimizeButton.IsEnabled = false;
		try
		{
			await Task.Delay(150);
			int before = _scanService.CalculateScore(_scanService.Scan());
			List<OptimizationExecutionResult> list = _optimizationManager.ApplyRecommended();
			bool flag = _optimizationManager.AnyRequiresRestart(list);
			RefreshAll();
			int after = _scanService.CalculateScore(_scanService.Scan());
			_sessions.UpdateLastScores(before, after);
			ShowLastOptimization(before, after);
			int num = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
			int failed = list.Count - num;
			AkzDialogService.ShowApplyResult("AKZ QUICK OPTIMIZE", num, failed, flag && num > 0, Ro, Window.GetWindow((DependencyObject)(object)this));
		}
		finally
		{
			OptimizeButton.IsEnabled = true;
		}
	}

	private void ShowLastOptimization(int before, int after)
	{
		LastOptimizationCard.Visibility = Visibility.Visible;
		LastOptimizationText.Text = (Ro ? $"Scor: {before} → {after}" : $"Score: {before} → {after}");
		int num = after - before;
		LastOptimizationDelta.Text = ((num >= 0) ? $"+{num}" : num.ToString());
		LastOptimizationDelta.Foreground = (Brush)FindResource((num >= 0) ? "GreenBrush" : "RedBrush");
	}

	private void RescanButton_Click(object sender, RoutedEventArgs e)
	{
		RefreshAll();
	}

	private void DetailsButton_Click(object sender, RoutedEventArgs e)
	{
		DetailsContainer.Visibility = ((DetailsContainer.Visibility == Visibility.Visible) ? Visibility.Collapsed : Visibility.Visible);
	}
}
