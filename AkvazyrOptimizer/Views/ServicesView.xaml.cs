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

public partial class ServicesView : UserControl, IComponentConnector
{
	private readonly ServiceManagerService _service;

	private readonly ActivityService _activity;

	private List<ServiceItem> _items = new List<ServiceItem>();

	private string _filter = "All";

	private bool _loaded;

	public ServicesView(ServiceManagerService service, ActivityService activity)
	{
		InitializeComponent();
		_service = service;
		_activity = activity;
		BuildFilters();
		Loaded += async (object _, RoutedEventArgs _) =>
		{
			if (!_loaded)
			{
				await LoadAsync();
			}
		};
	}

	private void BuildFilters()
	{
		FilterPanel.Children.Clear();
		string[] array = new string[5] { "All", "Running", "Stopped", "Disabled", "Protected" };
		foreach (string text in array)
		{
			Button button = new Button
			{
				Content = text.ToUpperInvariant(),
				Tag = text,
				Style = (Style)FindResource("FilterChip")
			};
			button.Click += Filter_Click;
			SetChip(button, text == _filter);
			FilterPanel.Children.Add(button);
		}
	}

	private void SetChip(Button b, bool active)
	{
		b.Background = (active ? ((Brush)FindResource("PurpleDeepBrush")) : new SolidColorBrush(Color.FromRgb(22, 18, 33)));
		b.BorderBrush = (active ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(75, 46, 128)));
	}

	private void Filter_Click(object sender, RoutedEventArgs e)
	{
		_filter = (string)((Button)sender).Tag;
		BuildFilters();
		Render();
	}

	private async Task LoadAsync()
	{
		_loaded = true;
		RefreshButton.IsEnabled = false;
		CountText.Text = "Scanning Windows services...";
		_items = await Task.Run(() => _service.GetServices());
		RefreshButton.IsEnabled = true;
		Render();
	}

	private void Render()
	{
		ServicesPanel.Children.Clear();
		string q = SearchBox.Text?.Trim() ?? "";
		List<ServiceItem> list = _items.Where((ServiceItem x) => (string.IsNullOrWhiteSpace(q) || x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Description.Contains(q, StringComparison.OrdinalIgnoreCase)) && (_filter == "All" || (_filter == "Running" && x.State.Equals("Running", StringComparison.OrdinalIgnoreCase)) || (_filter == "Stopped" && x.State.Equals("Stopped", StringComparison.OrdinalIgnoreCase)) || (_filter == "Disabled" && x.StartMode.Equals("Disabled", StringComparison.OrdinalIgnoreCase)) || (_filter == "Protected" && x.IsProtected))).Take(300).ToList();
		CountText.Text = $"Showing {list.Count} of {_items.Count} services";
		foreach (ServiceItem item in list)
		{
			ServicesPanel.Children.Add(Card(item));
		}
	}

	private Border Card(ServiceItem item)
	{
		Border border = new Border
		{
			Style = (Style)FindResource(item.IsProtected ? "AccentCardStyle" : "CardStyle"),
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
		stackPanel2.Children.Add(Badge(item.State, (item.State == "Running") ? ((Brush)FindResource("GreenBrush")) : ((Brush)FindResource("YellowBrush"))));
		stackPanel2.Children.Add(Badge(item.StartMode.ToUpperInvariant(), (Brush)FindResource("BlueBrush")));
		if (item.IsProtected)
		{
			stackPanel2.Children.Add(Badge("PROTECTED", (Brush)FindResource("RedBrush")));
		}
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = item.DisplayName,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = item.Name,
			Foreground = (Brush)FindResource("PurpleSoftBrush"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
		});
		if (!string.IsNullOrWhiteSpace(item.Description))
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Description,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				MaxWidth = 690.0,
				Margin = new Thickness(0.0, 4.0, 20.0, 0.0)
			});
		}
		grid.Children.Add(stackPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		Button button = new Button
		{
			Content = ((item.State == "Running") ? "STOP" : "START"),
			Style = (Style)FindResource((item.State == "Running") ? "SecondaryButton" : "PrimaryButton"),
			Width = 100.0,
			Height = 36.0,
			Tag = item,
			IsEnabled = (!item.IsProtected || item.State != "Running")
		};
		button.Click += StartStop_Click;
		stackPanel3.Children.Add(button);
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 7.0, 0.0, 0.0)
		};
		string[] array = new string[3] { "Automatic", "Manual", "Disabled" };
		foreach (string text in array)
		{
			Button button2 = new Button
			{
				Content = ((text == "Automatic") ? "AUTO" : text.ToUpperInvariant()),
				Style = (Style)FindResource("FilterChip"),
				MinWidth = 66.0,
				Height = 30.0,
				Padding = new Thickness(8.0, 3.0, 8.0, 3.0),
				Tag = (item, text),
				IsEnabled = !item.IsProtected
			};
			if (item.StartMode.Equals(text, StringComparison.OrdinalIgnoreCase))
			{
				button2.Background = (Brush)FindResource("PurpleDeepBrush");
				button2.BorderBrush = (Brush)FindResource("PurpleBrush");
			}
			button2.Click += Mode_Click;
			stackPanel4.Children.Add(button2);
		}
		stackPanel3.Children.Add(stackPanel4);
		Grid.SetColumn(stackPanel3, 1);
		grid.Children.Add(stackPanel3);
		border.Child = grid;
		return border;
	}

	private Border Badge(string text, Brush brush)
	{
		return new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(24, ((SolidColorBrush)brush).Color.R, ((SolidColorBrush)brush).Color.G, ((SolidColorBrush)brush).Color.B)),
			BorderBrush = brush,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			Child = new TextBlock
			{
				Text = text.ToUpperInvariant(),
				Foreground = brush,
				FontSize = 10.0,
				FontWeight = FontWeights.Bold
			}
		};
	}

	private async void StartStop_Click(object sender, RoutedEventArgs e)
	{
		ServiceItem serviceItem = (ServiceItem)((Button)sender).Tag;
		(bool, string) tuple = ((serviceItem.State == "Running") ? _service.Stop(serviceItem.Name) : _service.Start(serviceItem.Name));
		_activity.Log("Services", (serviceItem.State == "Running") ? "Stop" : "Start", serviceItem.Name + ": " + tuple.Item2, tuple.Item1);
		if (!tuple.Item1)
		{
			MessageBox.Show(tuple.Item2, "AKZ Services", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		await LoadAsync();
	}

	private async void Mode_Click(object sender, RoutedEventArgs e)
	{
		(ServiceItem, string) tuple = ((ServiceItem, string))((Button)sender).Tag;
		(bool, string) tuple2 = _service.SetStartMode(tuple.Item1.Name, tuple.Item2);
		_activity.Log("Services", "Startup type", $"{tuple.Item1.Name} -> {tuple.Item2}: {tuple2.Item2}", tuple2.Item1);
		if (!tuple2.Item1)
		{
			MessageBox.Show(tuple2.Item2, "AKZ Services", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		await LoadAsync();
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		Render();
	}

	private async void Refresh_Click(object sender, RoutedEventArgs e)
	{
		await LoadAsync();
	}
}
