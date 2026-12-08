using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class HardwareView : UserControl, IComponentConnector
{
	private readonly HardwareMonitorService _service;

	private readonly SystemHealthService _health;

	private readonly DispatcherTimer _timer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(3L)
	};

	private bool _busy;

	public HardwareView(HardwareMonitorService service, SystemHealthService health)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		InitializeComponent();
		_service = service;
		_health = health;
		_timer.Tick += async (object? _, EventArgs _) =>
		{
			await RefreshAsync(refreshHealth: false);
		};
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			_timer.Start();
			await RefreshAsync(refreshHealth: true);
		};
		Unloaded += (object _, RoutedEventArgs _) =>
		{
			_timer.Stop();
		};
	}

	private async Task RefreshAsync(bool refreshHealth)
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			HardwareSnapshot hardwareSnapshot = await Task.Run(() => _service.GetSnapshot());
			CpuLoadText.Text = $"{hardwareSnapshot.CpuLoad}%";
			CpuBar.Value = hardwareSnapshot.CpuLoad;
			CpuText.Text = hardwareSnapshot.Cpu;
			RamLoadText.Text = $"{hardwareSnapshot.RamPercent}%";
			RamBar.Value = hardwareSnapshot.RamPercent;
			RamText.Text = $"{hardwareSnapshot.RamUsedGb:F1} GB used / {hardwareSnapshot.RamTotalGb:F1} GB";
			GpuText.Text = hardwareSnapshot.Gpu + " • VRAM " + hardwareSnapshot.GpuVram;
			GpuDriverText.Text = "Driver " + hardwareSnapshot.GpuDriver;
			BoardText.Text = hardwareSnapshot.Motherboard;
			BiosText.Text = hardwareSnapshot.Bios;
			WindowsText.Text = hardwareSnapshot.Windows;
			UptimeText.Text = "Uptime " + hardwareSnapshot.Uptime;
			DriveText.Text = hardwareSnapshot.SystemDrive;
			SecureBootText.Text = hardwareSnapshot.SecureBoot;
			TpmText.Text = hardwareSnapshot.Tpm;
			PowerText.Text = hardwareSnapshot.PowerPlan;
			if (refreshHealth || StorageHealthPanel.Children.Count == 0)
			{
				IReadOnlyList<StorageHealthItem> storage = await Task.Run(() => _health.GetStorageHealth());
				RenderComponentHealth(await Task.Run(() => _health.GetComponentConditions()));
				RenderStorageHealth(storage);
			}
		}
		finally
		{
			_busy = false;
		}
	}

	private void RenderComponentHealth(IReadOnlyList<ComponentCondition> items)
	{
		ComponentHealthPanel.Children.Clear();
		foreach (ComponentCondition item in items)
		{
			Brush brush = ScoreBrush(item.Score);
			Border border = new Border
			{
				Width = 285.0,
				MinHeight = 112.0,
				Background = new SolidColorBrush(Color.FromRgb(10, 9, 16)),
				BorderBrush = brush,
				BorderThickness = new Thickness(1.0),
				CornerRadius = new CornerRadius(12.0),
				Padding = new Thickness(14.0),
				Margin = new Thickness(0.0, 0.0, 10.0, 10.0)
			};
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Name,
				Foreground = (Brush)FindResource("MutedBrush"),
				FontSize = 11.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = $"{item.Score}/100 • {item.Label}",
				Foreground = brush,
				FontSize = 21.0,
				FontWeight = FontWeights.Bold,
				Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Detail,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				FontSize = 11.0
			});
			border.Child = stackPanel;
			ComponentHealthPanel.Children.Add(border);
		}
	}

	private void RenderStorageHealth(IReadOnlyList<StorageHealthItem> items)
	{
		StorageHealthPanel.Children.Clear();
		if (items.Count == 0)
		{
			StorageHealthPanel.Children.Add(new TextBlock
			{
				Text = "Storage telemetry unavailable on this system.",
				Foreground = (Brush)FindResource("MutedBrush")
			});
			return;
		}
		foreach (StorageHealthItem item in items)
		{
			Brush foreground = ScoreBrush(item.Score);
			Border border = new Border
			{
				Style = (Style)FindResource("CardStyle"),
				Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
			};
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(165.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(150.0)
			});
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Name,
				FontSize = 15.0,
				FontWeight = FontWeights.SemiBold,
				TextWrapping = TextWrapping.Wrap
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.MediaType + " • " + item.Summary,
				Foreground = (Brush)FindResource("MutedBrush"),
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
				TextWrapping = TextWrapping.Wrap
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = $"Power-on: {(item.PowerOnHours.HasValue ? (item.PowerOnHours + " h") : "n/a")} • Temp: {(item.Temperature.HasValue ? (item.Temperature + "°C") : "n/a")} • Uncorrected R/W: {item.ReadErrors.GetValueOrDefault()}/{item.WriteErrors.GetValueOrDefault()}",
				Foreground = (Brush)FindResource("MutedBrush"),
				FontSize = 11.0,
				Margin = new Thickness(0.0, 4.0, 0.0, 0.0),
				TextWrapping = TextWrapping.Wrap
			});
			grid.Children.Add(stackPanel);
			StackPanel stackPanel2 = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel2.Children.Add(new TextBlock
			{
				Text = "HEALTH / RISK",
				Foreground = (Brush)FindResource("MutedBrush"),
				FontSize = 10.0
			});
			stackPanel2.Children.Add(new TextBlock
			{
				Text = $"{item.Score}/100",
				Foreground = foreground,
				FontSize = 20.0,
				FontWeight = FontWeights.Bold,
				Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
			});
			Grid.SetColumn(stackPanel2, 1);
			grid.Children.Add(stackPanel2);
			StackPanel stackPanel3 = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel3.Children.Add(new TextBlock
			{
				Text = "ENDURANCE LEFT",
				Foreground = (Brush)FindResource("MutedBrush"),
				FontSize = 10.0
			});
			stackPanel3.Children.Add(new TextBlock
			{
				Text = (item.EnduranceLeft.HasValue ? $"{item.EnduranceLeft}%" : "n/a"),
				Foreground = (item.EnduranceLeft.HasValue ? ((Brush)FindResource("PurpleSoftBrush")) : ((Brush)FindResource("MutedBrush"))),
				FontSize = 20.0,
				FontWeight = FontWeights.Bold,
				Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
			});
			Grid.SetColumn(stackPanel3, 2);
			grid.Children.Add(stackPanel3);
			border.Child = grid;
			StorageHealthPanel.Children.Add(border);
		}
	}

	private Brush ScoreBrush(int score)
	{
		HardwareView hardwareView = this;
		string resourceKey;
		if (score >= 85)
		{
			resourceKey = "GreenBrush";
		}
		else
		{
			resourceKey = ((score >= 65) ? "YellowBrush" : "RedBrush");
		}
		return (Brush)hardwareView.FindResource(resourceKey);
	}

	private async void Refresh_Click(object s, RoutedEventArgs e)
	{
		await RefreshAsync(refreshHealth: true);
	}
}
