using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class ProcessesView : UserControl, IComponentConnector
{
	private readonly ProcessManagerService _service;

	private readonly ActivityService _activity;

	private List<ProcessItem> _items = new List<ProcessItem>();

	public ProcessesView(ProcessManagerService service, ActivityService activity)
	{
		InitializeComponent();
		_service = service;
		_activity = activity;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			Load();
		};
	}

	private void Load()
	{
		_items = _service.GetProcesses();
		Render();
	}

	private void Render()
	{
		ProcessPanel.Children.Clear();
		string q = SearchBox.Text?.Trim() ?? "";
		List<ProcessItem> list = _items.Where((ProcessItem x) => string.IsNullOrWhiteSpace(q) || x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Pid.ToString().Contains(q)).Take(200).ToList();
		CountText.Text = $"{list.Count} processes shown • sorted by RAM";
		foreach (ProcessItem item in list)
		{
			ProcessPanel.Children.Add(Card(item));
		}
	}

	private Border Card(ProcessItem p)
	{
		Border border = new Border
		{
			Style = (Style)FindResource(p.IsProtected ? "AccentCardStyle" : "CardStyle"),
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
		stackPanel2.Children.Add(Badge($"PID {p.Pid}", (Brush)FindResource("BlueBrush")));
		stackPanel2.Children.Add(Badge($"{p.MemoryMb:F1} MB", (Brush)FindResource("PurpleBrush")));
		stackPanel2.Children.Add(Badge(p.Priority, (Brush)FindResource("YellowBrush")));
		if (p.IsProtected)
		{
			stackPanel2.Children.Add(Badge("PROTECTED", (Brush)FindResource("RedBrush")));
		}
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = p.Name,
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		if (!string.IsNullOrWhiteSpace(p.WindowTitle))
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = p.WindowTitle,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				MaxWidth = 650.0,
				Margin = new Thickness(0.0, 4.0, 20.0, 0.0)
			});
		}
		grid.Children.Add(stackPanel);
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		Button element = B("NORMAL", "Normal", p);
		Button element2 = B("HIGH", "High", p);
		Button element3 = B("GAME FOCUS", "Focus", p, 120.0);
		Button button = B("END", "Kill", p, 70.0);
		button.Style = (Style)FindResource("DangerButton");
		stackPanel3.Children.Add(element);
		stackPanel3.Children.Add(element2);
		stackPanel3.Children.Add(element3);
		stackPanel3.Children.Add(button);
		Grid.SetColumn(stackPanel3, 1);
		grid.Children.Add(stackPanel3);
		border.Child = grid;
		return border;
	}

	private Button B(string text, string action, ProcessItem p, double width = 82.0)
	{
		Button button = new Button();
		button.Content = text;
		button.Tag = (action, p);
		button.Style = (Style)FindResource("SecondaryButton");
		button.Width = width;
		button.Height = 36.0;
		button.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		button.IsEnabled = !p.IsProtected;
		button.Click += Action_Click;
		return button;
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

	private void Action_Click(object s, RoutedEventArgs e)
	{
		(string, ProcessItem) tuple = ((string, ProcessItem))((Button)s).Tag;
		(bool, string) tuple2 = tuple.Item1 switch
		{
			"Normal" => _service.SetPriority(tuple.Item2.Pid, "Normal"), 
			"High" => _service.SetPriority(tuple.Item2.Pid, "High"), 
			"Focus" => _service.Focus(tuple.Item2.Pid), 
			"Kill" => (MessageBox.Show("End " + tuple.Item2.Name + "?", "AKZ Processes", MessageBoxButton.YesNo, MessageBoxImage.Exclamation) == MessageBoxResult.Yes) ? _service.Kill(tuple.Item2.Pid) : (false, "Cancelled"), 
			_ => (false, "Unknown"), 
		};
		_activity.Log("Processes", tuple.Item1, $"{tuple.Item2.Name} ({tuple.Item2.Pid}): {tuple2.Item2}", tuple2.Item1);
		if (!tuple2.Item1 && tuple2.Item2 != "Cancelled")
		{
			MessageBox.Show(tuple2.Item2, "AKZ Processes", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		Load();
	}

	private void RestoreFocus_Click(object s, RoutedEventArgs e)
	{
		(bool, string) tuple = _service.RestoreFocus();
		_activity.Log("Processes", "Restore focus", tuple.Item2, tuple.Item1);
		Load();
	}

	private void SearchBox_TextChanged(object s, TextChangedEventArgs e)
	{
		Render();
	}

	private void Refresh_Click(object s, RoutedEventArgs e)
	{
		Load();
	}
}
