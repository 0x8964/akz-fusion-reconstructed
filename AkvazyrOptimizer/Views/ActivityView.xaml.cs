using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class ActivityView : UserControl, IComponentConnector
{
	private readonly ActivityService _service;

	private readonly LanguageService _language;

	private bool Ro => _language.CurrentLanguage == "ro";

	public ActivityView(ActivityService service, LanguageService language)
	{
		InitializeComponent();
		_service = service;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
			Render();
		};
		Loaded += (object _, RoutedEventArgs _) =>
		{
			ApplyLanguage();
			Render();
		};
	}

	private void ApplyLanguage()
	{
		TitleText.Text = (Ro ? "Cronologie Optimizare" : "Optimization Timeline");
		SubtitleText.Text = (Ro ? "Actiuni recente efectuate prin AKZ. Sunt stocate local in profilul Windows." : "Recent actions performed through AKZ. Stored locally in your Windows profile.");
		RefreshButton.Content = (Ro ? "REIMPROSPATEAZA" : "REFRESH");
		ClearButton.Content = (Ro ? "STERGE" : "CLEAR");
	}

	private void Render()
	{
		ItemsPanel.Children.Clear();
		List<ActivityEntry> recent = _service.GetRecent();
		CountText.Text = (Ro ? $"{recent.Count} actiuni recente" : $"{recent.Count} recent actions");
		foreach (ActivityEntry item in recent)
		{
			Brush foreground = (item.Success ? ((Brush)FindResource("GreenBrush")) : ((Brush)FindResource("RedBrush")));
			Border border = new Border
			{
				Style = (Style)FindResource("CardStyle"),
				Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
			};
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(150.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(160.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.Children.Add(new TextBlock
			{
				Text = item.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
				Foreground = (Brush)FindResource("MutedBrush")
			});
			TextBlock element = new TextBlock
			{
				Text = item.Area,
				Foreground = (Brush)FindResource("PurpleSoftBrush"),
				FontWeight = FontWeights.SemiBold
			};
			Grid.SetColumn(element, 1);
			grid.Children.Add(element);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Action,
				FontWeight = FontWeights.SemiBold,
				Foreground = foreground
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = item.Details,
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
			});
			Grid.SetColumn(stackPanel, 2);
			grid.Children.Add(stackPanel);
			border.Child = grid;
			ItemsPanel.Children.Add(border);
		}
	}

	private void Refresh_Click(object s, RoutedEventArgs e)
	{
		Render();
	}

	private void Clear_Click(object s, RoutedEventArgs e)
	{
		if (AkzDialogService.Show("AKZ Activity", Ro ? "Sterg istoricul local AKZ?" : "Clear local AKZ activity history?", Ro ? "STERGE" : "CLEAR", Ro ? "ANULEAZA" : "CANCEL", danger: true, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			_service.Clear();
			Render();
		}
	}
}
