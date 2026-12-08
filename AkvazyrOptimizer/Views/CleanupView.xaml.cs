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

public partial class CleanupView : UserControl, IComponentConnector
{
	private readonly CleanupService _cleanup;

	private readonly LanguageService _language;

	private List<CleanupItem> _items = new List<CleanupItem>();

	private readonly Dictionary<string, CheckBox> _checks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);

	private bool _firstScan = true;

	public CleanupView(CleanupService cleanup, LanguageService language)
	{
		InitializeComponent();
		_cleanup = cleanup;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
			Render();
		};
		ApplyLanguage();
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			if (_firstScan)
			{
				await ScanAsync();
			}
		};
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("cleanup.title");
		SubtitleText.Text = _language.T("cleanup.subtitle");
		PrivacyTitle.Text = _language.T("cleanup.privacy.title");
		PrivacyText.Text = _language.T("cleanup.privacy.desc");
		TotalLabel.Text = _language.T("cleanup.total");
		ScanButton.Content = _language.T("cleanup.scan");
		CleanButton.Content = _language.T("cleanup.cleanselected");
	}

	private async Task ScanAsync()
	{
		ScanButton.IsEnabled = false;
		CleanButton.IsEnabled = false;
		TotalText.Text = "...";
		try
		{
			_items = await Task.Run(() => _cleanup.ScanDetailed());
			_firstScan = false;
			TotalText.Text = CleanupService.FormatBytes(_items.Sum((CleanupItem x) => x.Bytes));
			Render();
		}
		finally
		{
			ScanButton.IsEnabled = true;
			CleanButton.IsEnabled = true;
		}
	}

	private void Render()
	{
		if (CleanupPanel == null || _items.Count == 0)
		{
			return;
		}
		Dictionary<string, bool> dictionary = _checks.ToDictionary((KeyValuePair<string, CheckBox> x) => x.Key, (KeyValuePair<string, CheckBox> x) => x.Value.IsChecked == true, StringComparer.OrdinalIgnoreCase);
		_checks.Clear();
		CleanupPanel.Children.Clear();
		foreach (CleanupItem item in _items)
		{
			Border border = new Border
			{
				Style = (Style)FindResource("CardStyle"),
				Margin = new Thickness(0.0, 0.0, 0.0, 9.0)
			};
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(34.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			CheckBox checkBox = new CheckBox
			{
				IsChecked = (dictionary.TryGetValue(item.Id, out var value) ? value : item.DefaultSelected),
				VerticalAlignment = VerticalAlignment.Center
			};
			_checks[item.Id] = checkBox;
			grid.Children.Add(checkBox);
			StackPanel stackPanel = new StackPanel();
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			stackPanel2.Children.Add(new TextBlock
			{
				Text = item.Title,
				FontSize = 16.0,
				FontWeight = FontWeights.SemiBold
			});
			UIElementCollection children = stackPanel2.Children;
			CleanupView cleanupView = this;
			string text = item.Risk.ToUpperInvariant();
			Brush brush;
			if (item.Risk == "Safe")
			{
				brush = (Brush)FindResource("GreenBrush");
			}
			else
			{
				brush = ((item.Risk == "Rebuildable") ? ((Brush)FindResource("BlueBrush")) : ((Brush)FindResource("YellowBrush")));
			}
			children.Add(cleanupView.Badge(text, brush));
			stackPanel.Children.Add(stackPanel2);
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Description,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 5.0, 15.0, 0.0)
			});
			Grid.SetColumn(stackPanel, 1);
			grid.Children.Add(stackPanel);
			TextBlock element = new TextBlock
			{
				Text = CleanupService.FormatBytes(item.Bytes),
				Foreground = (Brush)FindResource("PurpleBrush"),
				FontSize = 16.0,
				FontWeight = FontWeights.Bold,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(element, 2);
			grid.Children.Add(element);
			border.Child = grid;
			CleanupPanel.Children.Add(border);
		}
	}

	private Border Badge(string text, Brush brush)
	{
		return new Border
		{
			BorderBrush = brush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(6.0, 2.0, 6.0, 2.0),
			Margin = new Thickness(9.0, 0.0, 0.0, 0.0),
			Child = new TextBlock
			{
				Text = text,
				Foreground = brush,
				FontSize = 9.0,
				FontWeight = FontWeights.Bold
			}
		};
	}

	private async void ScanButton_Click(object sender, RoutedEventArgs e)
	{
		await ScanAsync();
	}

	private async void CleanButton_Click(object sender, RoutedEventArgs e)
	{
		string[] ids = (from x in _checks
			where x.Value.IsChecked == true
			select x.Key).ToArray();
		if (ids.Length != 0 && MessageBox.Show(_language.T("cleanup.confirm"), "AKZ Fusion", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
		{
			CleanButton.IsEnabled = false;
			long bytes = await Task.Run(() => _cleanup.CleanSelected(ids));
			MessageBox.Show(string.Format(_language.T("cleanup.done"), CleanupService.FormatBytes(bytes)), "AKZ Fusion", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			await ScanAsync();
		}
	}
}
