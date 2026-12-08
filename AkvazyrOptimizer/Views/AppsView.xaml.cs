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

public partial class AppsView : UserControl, IComponentConnector
{
	private readonly InstalledAppsService _appsService;

	private readonly LanguageService _language;

	private readonly ActivityService _activity;

	private List<InstalledApp> _apps = new List<InstalledApp>();

	private bool _loading = true;

	private string _selectedFilter = "All";

	public AppsView(InstalledAppsService appsService, LanguageService language, ActivityService activity)
	{
		InitializeComponent();
		_appsService = appsService;
		_language = language;
		_activity = activity;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
			BuildFilters();
			Render();
		};
		ApplyLanguage();
		BuildFilters();
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			if (_loading)
			{
				await LoadAppsAsync();
			}
		};
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("apps.title");
		SubtitleText.Text = _language.T("apps.subtitle");
		InfoText.Text = _language.T("apps.info");
		SearchBox.ToolTip = _language.T("apps.search");
		RefreshButton.Content = _language.T("apps.refresh");
	}

	private void BuildFilters()
	{
		FilterChipsPanel.Children.Clear();
		(string, string)[] array = new (string, string)[5]
		{
			("All", "common.all"),
			("Recommended", "apps.recommended"),
			("Optional", "apps.optional"),
			("WindowsComponent", "apps.windows"),
			("Protected", "apps.protected")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			Button button = new Button
			{
				Tag = tuple.Item1,
				Content = _language.T(tuple.Item2).ToUpperInvariant(),
				Style = (Style)FindResource("FilterChip")
			};
			button.Click += Filter_Click;
			SetChip(button, _selectedFilter == tuple.Item1);
			FilterChipsPanel.Children.Add(button);
		}
	}

	private void Filter_Click(object sender, RoutedEventArgs e)
	{
		_selectedFilter = (string)((Button)sender).Tag;
		BuildFilters();
		Render();
	}

	private void SetChip(Button b, bool active)
	{
		b.Background = (active ? ((Brush)FindResource("PurpleDeepBrush")) : new SolidColorBrush(Color.FromRgb(22, 18, 33)));
		b.BorderBrush = (active ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(75, 46, 128)));
		b.Foreground = Brushes.White;
	}

	private async Task LoadAppsAsync()
	{
		_loading = true;
		CountText.Text = _language.T("apps.loading");
		RefreshButton.IsEnabled = false;
		try
		{
			_apps = await Task.Run(() => _appsService.GetInstalledApps());
		}
		finally
		{
			_loading = false;
			RefreshButton.IsEnabled = true;
			Render();
		}
	}

	private void Render()
	{
		if (AppsPanel == null || _loading)
		{
			return;
		}
		AppsPanel.Children.Clear();
		string q = SearchBox?.Text?.Trim() ?? "";
		List<InstalledApp> list = _apps.Where((InstalledApp x) => (string.IsNullOrWhiteSpace(q) || x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Publisher.Contains(q, StringComparison.OrdinalIgnoreCase)) && (_selectedFilter == "All" || x.Safety.ToString() == _selectedFilter)).ToList();
		CountText.Text = string.Format(_language.T("apps.count"), list.Count, _apps.Count);
		foreach (InstalledApp item in list)
		{
			AppsPanel.Children.Add(BuildCard(item));
		}
	}

	private Border BuildCard(InstalledApp app)
	{
		Border border = new Border
		{
			Style = (Style)FindResource((app.Safety == AppSafety.Protected) ? "AccentCardStyle" : "CardStyle"),
			Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
		};
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel();
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		stackPanel2.Children.Add(Badge((app.Source == AppSource.MicrosoftStore) ? "STORE / APPX" : "DESKTOP", (Brush)FindResource("BlueBrush")));
		stackPanel2.Children.Add(Badge(SafetyText(app.Safety), SafetyBrush(app.Safety)));
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = app.Name,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = string.Join(" • ", new string[3] { app.Publisher, app.Version, app.SizeText }.Where((string x) => !string.IsNullOrWhiteSpace(x))),
			Foreground = (Brush)FindResource("MutedBrush"),
			Margin = new Thickness(0.0, 4.0, 15.0, 0.0),
			TextWrapping = TextWrapping.Wrap
		});
		grid.Children.Add(stackPanel);
		Button button = new Button
		{
			Content = ((app.CanUninstall && app.Safety != AppSafety.Protected) ? _language.T("apps.uninstall") : _language.T("apps.locked")),
			Style = (Style)FindResource((app.Safety == AppSafety.Recommended) ? "PrimaryButton" : "SecondaryButton"),
			Width = 145.0,
			Height = 40.0,
			Tag = app,
			IsEnabled = (app.CanUninstall && app.Safety != AppSafety.Protected)
		};
		button.Click += Uninstall_Click;
		Grid.SetColumn(button, 1);
		grid.Children.Add(button);
		border.Child = grid;
		return border;
	}

	private Border Badge(string text, Brush brush)
	{
		return new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(25, ((SolidColorBrush)brush).Color.R, ((SolidColorBrush)brush).Color.G, ((SolidColorBrush)brush).Color.B)),
			BorderBrush = brush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			Child = new TextBlock
			{
				Text = text,
				Foreground = brush,
				FontSize = 10.0,
				FontWeight = FontWeights.Bold
			}
		};
	}

	private Brush SafetyBrush(AppSafety s)
	{
		return s switch
		{
			AppSafety.Recommended => (Brush)FindResource("GreenBrush"), 
			AppSafety.Optional => (Brush)FindResource("YellowBrush"), 
			AppSafety.WindowsComponent => (Brush)FindResource("BlueBrush"), 
			AppSafety.Protected => (Brush)FindResource("RedBrush"), 
			_ => (Brush)FindResource("MutedBrush"), 
		};
	}

	private string SafetyText(AppSafety s)
	{
		return s switch
		{
			AppSafety.Recommended => _language.T("apps.recommended").ToUpperInvariant(), 
			AppSafety.Optional => _language.T("apps.optional").ToUpperInvariant(), 
			AppSafety.WindowsComponent => _language.T("apps.windows").ToUpperInvariant(), 
			AppSafety.Protected => _language.T("apps.protected").ToUpperInvariant(), 
			_ => "UNKNOWN", 
		};
	}

	private void Uninstall_Click(object sender, RoutedEventArgs e)
	{
		InstalledApp installedApp = (InstalledApp)((Button)sender).Tag;
		string text = ((installedApp.Safety == AppSafety.WindowsComponent) ? ("\n\n" + _language.T("apps.windowswarning")) : "");
		if (MessageBox.Show(string.Format(_language.T("apps.confirm"), installedApp.Name) + text, "AKZ Fusion", MessageBoxButton.YesNo, MessageBoxImage.Exclamation) == MessageBoxResult.Yes)
		{
			bool flag = _appsService.StartUninstall(installedApp);
			_activity.Log("Apps", "Uninstall", installedApp.Name, flag);
			if (!flag)
			{
				MessageBox.Show(_language.T("apps.failed"), "AKZ Fusion", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		Render();
	}

	private async void RefreshButton_Click(object sender, RoutedEventArgs e)
	{
		await LoadAppsAsync();
	}
}
