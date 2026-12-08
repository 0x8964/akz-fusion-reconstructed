using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using AkvazyrOptimizer.Tweaks;

namespace AkvazyrOptimizer.Views;

public partial class PrivacyView : UserControl, IComponentConnector
{
	private readonly OptimizationManager _manager;

	private readonly LanguageService _language;

	private readonly ActivityService _activity;

	private bool _rendering;

	public PrivacyView(OptimizationManager manager, LanguageService language, ActivityService activity)
	{
		InitializeComponent();
		_manager = manager;
		_language = language;
		_activity = activity;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			Render();
		};
		_language.SettingsChanged += (object? _, EventArgs _) =>
		{
			Render();
		};
		Render();
	}

	private void Render()
	{
		_rendering = true;
		ItemsPanel.Children.Clear();
		foreach (IOptimization item in from x in _manager.Optimizations.Where((IOptimization x) =>
			{
				bool flag = x.Category == "Privacy";
				if (!flag)
				{
					bool flag2;
					switch (x.Id)
					{
					case "windowsSuggestions":
					case "setupSuggestions":
					case "feedback":
					case "silentApps":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = flag2;
				}
				return flag;
			})
			where _language.AdvancedMode || !x.IsAdvanced
			select x)
		{
			ItemsPanel.Children.Add(Card(item));
		}
		_rendering = false;
	}

	private Border Card(IOptimization o)
	{
		bool value = o.IsApplied();
		Border border = new Border
		{
			Style = (Style)FindResource(o.IsAdvanced ? "AccentCardStyle" : "CardStyle"),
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
		StackPanel stackPanel = new StackPanel
		{
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = _language.T("opt." + o.Id + ".name"),
					FontSize = 17.0,
					FontWeight = FontWeights.SemiBold
				},
				(UIElement)new TextBlock
				{
					Text = _language.T("opt." + o.Id + ".desc"),
					Foreground = (Brush)FindResource("MutedBrush"),
					TextWrapping = TextWrapping.Wrap,
					MaxWidth = 760.0,
					Margin = new Thickness(0.0, 5.0, 20.0, 0.0)
				}
			}
		};
		if (o.IsAdvanced)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = "ADVANCED • ADMIN MAY BE REQUIRED",
				Foreground = (Brush)FindResource("RedBrush"),
				FontSize = 10.0,
				FontWeight = FontWeights.Bold,
				Margin = new Thickness(0.0, 7.0, 0.0, 0.0)
			});
		}
		grid.Children.Add(stackPanel);
		CheckBox checkBox = new CheckBox
		{
			Style = (Style)FindResource("ToggleSwitch"),
			IsChecked = value,
			Tag = o.Id,
			VerticalAlignment = VerticalAlignment.Center
		};
		checkBox.Checked += On;
		checkBox.Unchecked += Off;
		Grid.SetColumn(checkBox, 1);
		grid.Children.Add(checkBox);
		border.Child = grid;
		return border;
	}

	private void On(object s, RoutedEventArgs e)
	{
		if (!_rendering)
		{
			Toggle((CheckBox)s, undo: false);
		}
	}

	private void Off(object s, RoutedEventArgs e)
	{
		if (!_rendering)
		{
			Toggle((CheckBox)s, undo: true);
		}
	}

	private void Toggle(CheckBox b, bool undo)
	{
		IOptimization optimization = _manager.Find((string)b.Tag);
		if (optimization != null)
		{
			OptimizationExecutionResult optimizationExecutionResult = (undo ? optimization.Undo() : optimization.Apply());
			_activity.Log("Privacy", undo ? "OFF" : "ON", optimization.Id + ": " + optimizationExecutionResult.Message, optimizationExecutionResult.Success);
			if (!optimizationExecutionResult.Success)
			{
				MessageBox.Show(optimizationExecutionResult.Message, "AKZ Privacy", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
			Render();
		}
	}
}
