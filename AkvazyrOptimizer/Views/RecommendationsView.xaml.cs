using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class RecommendationsView : UserControl, IComponentConnector
{
	private readonly RecommendationService _service;

	private readonly OptimizationManager _manager;

	private readonly CleanupService _cleanup;

	private readonly ActivityService _activity;

	public RecommendationsView(RecommendationService service, OptimizationManager manager, CleanupService cleanup, ActivityService activity)
	{
		InitializeComponent();
		_service = service;
		_manager = manager;
		_cleanup = cleanup;
		_activity = activity;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			Render();
		};
	}

	private void Render()
	{
		ItemsPanel.Children.Clear();
		foreach (RecommendationItem item in _service.Build())
		{
			ItemsPanel.Children.Add(Card(item));
		}
	}

	private Border Card(RecommendationItem r)
	{
		Brush borderBrush;
		if (r.Severity == "Good")
		{
			borderBrush = (Brush)FindResource("GreenBrush");
		}
		else
		{
			borderBrush = ((r.Severity == "Warning") ? ((Brush)FindResource("YellowBrush")) : ((Brush)FindResource("BlueBrush")));
		}
		Border border = new Border
		{
			Style = (Style)FindResource("CardStyle"),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0),
			BorderBrush = borderBrush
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
		StackPanel element = new StackPanel
		{
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = r.Title,
					FontSize = 17.0,
					FontWeight = FontWeights.SemiBold
				},
				(UIElement)new TextBlock
				{
					Text = r.Description,
					Foreground = (Brush)FindResource("MutedBrush"),
					TextWrapping = TextWrapping.Wrap,
					Margin = new Thickness(0.0, 5.0, 20.0, 0.0),
					MaxWidth = 760.0
				}
			}
		};
		grid.Children.Add(element);
		Button button = new Button
		{
			Content = r.ActionLabel,
			Style = (Style)FindResource((r.Action == "") ? "SecondaryButton" : "PrimaryButton"),
			Width = 115.0,
			Height = 38.0,
			Tag = r,
			IsEnabled = (r.Action != "")
		};
		button.Click += Action_Click;
		Grid.SetColumn(button, 1);
		grid.Children.Add(button);
		border.Child = grid;
		return border;
	}

	private void Action_Click(object s, RoutedEventArgs e)
	{
		RecommendationItem recommendationItem = (RecommendationItem)((Button)s).Tag;
		bool flag = true;
		string text = "";
		if (recommendationItem.Action == "recommended")
		{
			List<OptimizationExecutionResult> list = _manager.ApplyRecommended();
			flag = list.All((OptimizationExecutionResult y) => y.Success);
			text = $"{Enumerable.Count(list, (OptimizationExecutionResult y) => y.Success)}/{list.Count}";
		}
		else if (recommendationItem.Action.StartsWith("apply:"))
		{
			OptimizationExecutionResult optimizationExecutionResult = _manager.Find(recommendationItem.Action.Substring(6))?.Apply();
			flag = optimizationExecutionResult?.Success ?? false;
			text = optimizationExecutionResult?.Message ?? "Not found";
		}
		else if (recommendationItem.Action == "cleanup")
		{
			IEnumerable<string> ids = from x in _cleanup.ScanDetailed()
				where x.DefaultSelected
				select x.Id;
			text = CleanupService.FormatBytes(_cleanup.CleanSelected(ids)) + " removed";
		}
		else if (recommendationItem.Action == "review-startup")
		{
			MessageBox.Show("Open Startup Manager from the AKZ sidebar and review entries you do not need at logon.", "AKZ Recommendations");
			return;
		}
		_activity.Log("Recommendations", recommendationItem.Title, text, flag);
		if (!flag)
		{
			MessageBox.Show(text, "AKZ Recommendations", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		Render();
	}

	private void Refresh_Click(object s, RoutedEventArgs e)
	{
		Render();
	}
}
