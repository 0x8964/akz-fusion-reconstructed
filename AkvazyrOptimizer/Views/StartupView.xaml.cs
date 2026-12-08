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

public partial class StartupView : UserControl, IComponentConnector
{
	private readonly StartupManagerService _service;

	private readonly ActivityService _activity;

	private readonly BootAnalyzerService _boot;

	private readonly LanguageService _language;

	private List<StartupItem> _items = new List<StartupItem>();

	private string _mode = "Startup";

	private bool _loading;

	private bool Ro => _language.CurrentLanguage == "ro";

	public StartupView(StartupManagerService service, ActivityService activity, BootAnalyzerService boot, LanguageService language)
	{
		InitializeComponent();
		_service = service;
		_activity = activity;
		_boot = boot;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			BuildModes();
			Render();
			AnalyzeBoot();
		};
		BuildModes();
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			AnalyzeBoot();
			await LoadAsync();
		};
	}

	private void BuildModes()
	{
		ModePanel.Children.Clear();
		(string, string)[] array = new (string, string)[2]
		{
			("Startup", Ro ? "APLICATII PORNIRE" : "STARTUP APPS"),
			("Tasks", Ro ? "SARCINI PROGRAMATE" : "SCHEDULED TASKS")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			Button button = new Button
			{
				Content = tuple.Item2,
				Tag = tuple.Item1,
				Style = (Style)FindResource("FilterChip")
			};
			button.Click += Mode_Click;
			button.Background = ((_mode == tuple.Item1) ? ((Brush)FindResource("PurpleDeepBrush")) : new SolidColorBrush(Color.FromRgb(22, 18, 33)));
			button.BorderBrush = ((_mode == tuple.Item1) ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(75, 46, 128)));
			ModePanel.Children.Add(button);
		}
	}

	private async void Mode_Click(object s, RoutedEventArgs e)
	{
		_mode = (string)((Button)s).Tag;
		BuildModes();
		await LoadAsync();
	}

	private async Task LoadAsync()
	{
		if (!_loading)
		{
			_loading = true;
			RefreshButton.IsEnabled = false;
			CountText.Text = (Ro ? "Se scaneaza intrarile de pornire..." : "Scanning startup entries...");
			List<StartupItem> items = ((!(_mode == "Tasks")) ? (await Task.Run(() => _service.GetStartupItems())) : (await _service.GetScheduledTasksAsync()));
			_items = items;
			_loading = false;
			RefreshButton.IsEnabled = true;
			Render();
		}
	}

	private void Render()
	{
		ItemsPanel.Children.Clear();
		string q = SearchBox.Text?.Trim() ?? "";
		List<StartupItem> list = _items.Where((StartupItem x) => string.IsNullOrWhiteSpace(q) || x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Command.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Source.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(350).ToList();
		CountText.Text = (Ro ? $"{list.Count} intrari afisate" : $"{list.Count} entries shown");
		foreach (StartupItem item in list)
		{
			ItemsPanel.Children.Add(Card(item));
		}
	}

	private Border Card(StartupItem i)
	{
		Border border = new Border
		{
			Style = (Style)FindResource(i.IsProtected ? "AccentCardStyle" : "CardStyle"),
			Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
		};
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = GridLength.Auto
				}
			}
		};
		StackPanel stackPanel = new StackPanel();
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		stackPanel2.Children.Add(Badge(i.Kind.ToString(), (Brush)FindResource("BlueBrush")));
		UIElementCollection children = stackPanel2.Children;
		StartupView startupView = this;
		string text;
		if (i.Enabled)
		{
			text = (Ro ? "ACTIVAT" : "ENABLED");
		}
		else
		{
			text = (Ro ? "DEZACTIVAT" : "DISABLED");
		}
		children.Add(startupView.Badge(text, i.Enabled ? ((Brush)FindResource("GreenBrush")) : ((Brush)FindResource("YellowBrush"))));
		if (i.IsProtected)
		{
			stackPanel2.Children.Add(Badge(Ro ? "MICROSOFT / PROTEJAT" : "MICROSOFT / PROTECTED", (Brush)FindResource("RedBrush")));
		}
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = i.Name,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = i.Source,
			Foreground = (Brush)FindResource("PurpleSoftBrush"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = i.Command,
			Foreground = (Brush)FindResource("MutedBrush"),
			TextWrapping = TextWrapping.Wrap,
			MaxWidth = 760.0,
			Margin = new Thickness(0.0, 4.0, 20.0, 0.0)
		});
		grid.Children.Add(stackPanel);
		CheckBox checkBox = new CheckBox
		{
			Style = (Style)FindResource("ToggleSwitch"),
			IsChecked = i.Enabled,
			Tag = i,
			IsEnabled = !i.IsProtected,
			VerticalAlignment = VerticalAlignment.Center
		};
		checkBox.Checked += Toggle_On;
		checkBox.Unchecked += Toggle_Off;
		Grid.SetColumn(checkBox, 1);
		grid.Children.Add(checkBox);
		border.Child = grid;
		return border;
	}

	private Border Badge(string text, Brush b)
	{
		return new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(24, ((SolidColorBrush)b).Color.R, ((SolidColorBrush)b).Color.G, ((SolidColorBrush)b).Color.B)),
			BorderBrush = b,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			Child = new TextBlock
			{
				Text = text.ToUpperInvariant(),
				Foreground = b,
				FontSize = 10.0,
				FontWeight = FontWeights.Bold
			}
		};
	}

	private async void Toggle_On(object s, RoutedEventArgs e)
	{
		await Toggle((CheckBox)s, enabled: true);
	}

	private async void Toggle_Off(object s, RoutedEventArgs e)
	{
		await Toggle((CheckBox)s, enabled: false);
	}

	private async Task Toggle(CheckBox box, bool enabled)
	{
		if (!_loading)
		{
			box.IsEnabled = false;
			StartupItem startupItem = (StartupItem)box.Tag;
			(bool, string) tuple = _service.SetEnabled(startupItem, enabled);
			_activity.Log("Startup", enabled ? "Enable" : "Disable", startupItem.Name + ": " + tuple.Item2, tuple.Item1);
			if (!tuple.Item1)
			{
				AkzDialogService.Show("AKZ Startup", tuple.Item2, "OK", null, danger: true, Window.GetWindow((DependencyObject)(object)this));
			}
			await Task.Delay((startupItem.Kind == StartupItemKind.ScheduledTask) ? 800 : 100);
			await LoadAsync();
		}
	}

	private void AnalyzeBoot_Click(object s, RoutedEventArgs e)
	{
		AnalyzeBoot();
	}

	private void AnalyzeBoot()
	{
		BootAnalysisResult bootAnalysisResult = _boot.Analyze();
		string value = (bootAnalysisResult.BootDurationMs.HasValue ? $"{(double)bootAnalysisResult.BootDurationMs.Value / 1000.0:F1}s" : "n/a");
		string value2 = (bootAnalysisResult.MainPathBootMs.HasValue ? $"{(double)bootAnalysisResult.MainPathBootMs.Value / 1000.0:F1}s" : "n/a");
		string value3 = (bootAnalysisResult.PostBootMs.HasValue ? $"{(double)bootAnalysisResult.PostBootMs.Value / 1000.0:F1}s" : "n/a");
		string value4 = bootAnalysisResult.Quality switch
		{
			"Excellent" => Ro ? "Excelent" : "Excellent", 
			"Good" => Ro ? "Bun" : "Good", 
			"Attention" => Ro ? "Atentie" : "Attention", 
			"Slow" => Ro ? "Lent" : "Slow", 
			_ => Ro ? "Necunoscut" : "Unknown", 
		};
		BootSummaryText.Text = (Ro ? $"Ultima pornire: {value} • faza principala: {value2} • dupa desktop: {value3} • {value4}" : $"Last boot: {value} • main path: {value2} • post boot: {value3} • {value4}");
		TextBlock slowAppsText = SlowAppsText;
		string text;
		if (bootAnalysisResult.SlowApplications.Count != 0)
		{
			text = (Ro ? "Aplicatii lente recente: " : "Recent slow apps: ") + string.Join("  •  ", bootAnalysisResult.SlowApplications.Take(4));
		}
		else
		{
			text = (Ro ? "Nu am gasit aplicatii marcate recent ca lente de Windows." : "No recent startup applications were flagged as slow by Windows.");
		}
		slowAppsText.Text = text;
	}

	private void SearchBox_TextChanged(object s, TextChangedEventArgs e)
	{
		Render();
	}

	private async void Refresh_Click(object s, RoutedEventArgs e)
	{
		await LoadAsync();
	}
}
