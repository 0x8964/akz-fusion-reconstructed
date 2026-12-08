using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using AkvazyrOptimizer.Tweaks;

namespace AkvazyrOptimizer.Views;

public partial class RegistryView : UserControl, IComponentConnector
{
	private readonly OptimizationManager _manager;

	private readonly LanguageService _language;

	private readonly ActivityService _activity;

	private string _selectedCategory = "All";

	private bool _rendering;

	public RegistryView(OptimizationManager manager, LanguageService language, ActivityService activity)
	{
		InitializeComponent();
		_manager = manager;
		_language = language;
		_activity = activity;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
			BuildCategories();
			Render();
		};
		_language.SettingsChanged += (object? _, EventArgs _) =>
		{
			BuildCategories();
			Render();
		};
		ApplyLanguage();
		BuildCategories();
		Render();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("registry.title");
		SubtitleText.Text = _language.T("registry.subtitle");
		SearchBox.ToolTip = _language.T("registry.search");
		RecommendedButton.Content = _language.T("registry.applyrecommended");
		AppliedLabel.Text = _language.T("registry.applied").ToUpperInvariant();
		AvailableLabel.Text = _language.T("registry.notapplied").ToUpperInvariant();
		TextBlock noteText = NoteText;
		string text;
		if (_language.ExpertMode)
		{
			text = ((_language.CurrentLanguage == "ro") ? "EXPERT OVERRIDE ON: AKZ incearca backup, dar nu blocheaza tweak-ul daca backup-ul esueaza." : "EXPERT OVERRIDE ON: AKZ attempts a backup but will not block the tweak if backup fails.");
		}
		else
		{
			text = _language.T("registry.note");
		}
		noteText.Text = text;
		TextBlock note2Text = Note2Text;
		string text2 = _language.T("registry.note2");
		string text3;
		if (_language.ExpertMode)
		{
			text3 = "  • EXPERT OVERRIDE ON";
		}
		else
		{
			text3 = (_language.AdvancedMode ? "  • ADVANCED MODE ON" : "  • SAFE MODE ON");
		}
		note2Text.Text = text2 + text3;
	}

	private void BuildCategories()
	{
		if (CategoryChipsPanel != null)
		{
			CategoryChipsPanel.Children.Clear();
			string[] array = new string[10] { "All", "Gaming", "Input", "Startup", "Visual", "Background", "Explorer", "Power", "Privacy", "Graphics" };
			foreach (string text in array)
			{
				Button button = new Button
				{
					Content = ((text == "All") ? _language.T("common.all").ToUpperInvariant() : _language.T("group." + text.ToLowerInvariant()).ToUpperInvariant()),
					Tag = text,
					Style = (Style)FindResource("FilterChip")
				};
				button.Click += Category_Click;
				SetChipState(button, text == _selectedCategory);
				CategoryChipsPanel.Children.Add(button);
			}
		}
	}

	private void Category_Click(object sender, RoutedEventArgs e)
	{
		_selectedCategory = (string)((Button)sender).Tag;
		BuildCategories();
		Render();
	}

	private void SetChipState(Button b, bool active)
	{
		b.Background = (active ? ((Brush)FindResource("PurpleDeepBrush")) : new SolidColorBrush(Color.FromRgb(22, 18, 33)));
		b.BorderBrush = (active ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(75, 46, 128)));
		b.Foreground = Brushes.White;
	}

	private void Render()
	{
		if (TweaksPanel == null)
		{
			return;
		}
		_rendering = true;
		TweaksPanel.Children.Clear();
		string query = SearchBox?.Text?.Trim() ?? "";
		List<IOptimization> list = _manager.Optimizations.Where((IOptimization x) => _language.AdvancedMode || !x.IsAdvanced).ToList();
		TotalText.Text = list.Count.ToString();
		AppliedText.Text = Enumerable.Count(list, (IOptimization x) => x.IsApplied()).ToString();
		AvailableText.Text = Enumerable.Count(list, (IOptimization x) => !x.IsApplied()).ToString();
		AdvancedText.Text = Enumerable.Count(_manager.Optimizations, (IOptimization x) => x.IsAdvanced).ToString();
		List<IOptimization> list2 = list.Where((IOptimization x) =>
		{
			string text = _language.T("opt." + x.Id + ".name");
			string text2 = _language.T("opt." + x.Id + ".desc");
			bool num = _selectedCategory == "All" || x.Category.Equals(_selectedCategory, StringComparison.OrdinalIgnoreCase);
			bool flag = string.IsNullOrWhiteSpace(query) || text.Contains(query, StringComparison.OrdinalIgnoreCase) || text2.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Category.Contains(query, StringComparison.OrdinalIgnoreCase);
			return num & flag;
		}).ToList();
		foreach (IOptimization item in list2)
		{
			TweaksPanel.Children.Add(BuildCard(item));
		}
		if (list2.Count == 0)
		{
			TweaksPanel.Children.Add(new TextBlock
			{
				Text = _language.T("registry.noresults"),
				Foreground = (Brush)FindResource("MutedBrush"),
				Margin = new Thickness(5.0, 20.0, 0.0, 0.0)
			});
		}
		_rendering = false;
	}

	private Border BuildCard(IOptimization optimization)
	{
		bool flag = optimization.IsApplied();
		Border border = new Border
		{
			Style = (Style)FindResource(optimization.IsAdvanced ? "AccentCardStyle" : "CardStyle"),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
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
			Margin = new Thickness(0.0, 0.0, 0.0, 7.0)
		};
		stackPanel2.Children.Add(Badge(_language.T("group." + optimization.Category.ToLowerInvariant()), (Brush)FindResource("PurpleBrush")));
		UIElementCollection children = stackPanel2.Children;
		RegistryView registryView = this;
		string text = optimization.Risk.ToUpperInvariant();
		Brush color;
		if (optimization.Risk == "Advanced")
		{
			color = (Brush)FindResource("RedBrush");
		}
		else
		{
			color = ((optimization.Risk == "Optional") ? ((Brush)FindResource("YellowBrush")) : ((Brush)FindResource("GreenBrush")));
		}
		children.Add(registryView.Badge(text, color));
		if (optimization.RequiresRestart)
		{
			stackPanel2.Children.Add(Badge(_language.T("registry.restart"), (Brush)FindResource("BlueBrush")));
		}
		string text2;
		switch (optimization.Id)
		{
		case "mmcssGames":
		case "powerThrottling":
		case "userPresenceQos":
		case "power":
		case "gameMode":
		case "gameDvr":
		case "mmcssResponsiveness":
		case "hags":
			text2 = ((_language.CurrentLanguage == "ro") ? "IMPACT RIDICAT" : "HIGH IMPACT");
			break;
		case "mouseAccel":
		case "chromeBackground":
		case "keyboardResponse":
		case "backgroundApps":
		case "edgeBackground":
		case "startupDelay":
			text2 = ((_language.CurrentLanguage == "ro") ? "IMPACT MEDIU" : "MEDIUM IMPACT");
			break;
		default:
			text2 = ((_language.CurrentLanguage == "ro") ? "IMPACT REDUS" : "LOW IMPACT");
			break;
		}
		string text3 = text2;
		stackPanel2.Children.Add(Badge(text3, (Brush)FindResource("BlueBrush")));
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = _language.T("opt." + optimization.Id + ".name"),
			FontSize = 17.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = _language.T("opt." + optimization.Id + ".desc"),
			Foreground = (Brush)FindResource("MutedBrush"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 5.0, 24.0, 0.0),
			MaxWidth = 760.0
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = (flag ? _language.T("registry.applied") : _language.T("registry.notapplied")),
			Foreground = (flag ? ((Brush)FindResource("GreenBrush")) : ((Brush)FindResource("YellowBrush"))),
			FontSize = 11.0,
			FontWeight = FontWeights.Bold,
			Margin = new Thickness(0.0, 9.0, 0.0, 0.0)
		});
		grid.Children.Add(stackPanel);
		CheckBox checkBox = new CheckBox
		{
			Style = (Style)FindResource("ToggleSwitch"),
			IsChecked = flag,
			Tag = optimization.Id,
			VerticalAlignment = VerticalAlignment.Center,
			ToolTip = ((!(_language.CurrentLanguage == "ro")) ? (flag ? "Turn OFF / restore previous value" : "Turn ON / apply tweak") : (flag ? "Opreste / restaureaza valoarea anterioara" : "Porneste / aplica tweak-ul"))
		};
		checkBox.Checked += Toggle_Checked;
		checkBox.Unchecked += Toggle_Unchecked;
		Grid.SetColumn(checkBox, 1);
		grid.Children.Add(checkBox);
		border.Child = grid;
		return border;
	}

	private Border Badge(string text, Brush color)
	{
		return new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(28, ((SolidColorBrush)color).Color.R, ((SolidColorBrush)color).Color.G, ((SolidColorBrush)color).Color.B)),
			BorderBrush = color,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(7.0, 3.0, 7.0, 3.0),
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0),
			Child = new TextBlock
			{
				Text = text,
				Foreground = color,
				FontSize = 10.0,
				FontWeight = FontWeights.Bold
			}
		};
	}

	private void Toggle_Checked(object sender, RoutedEventArgs e)
	{
		if (!_rendering)
		{
			ExecuteToggle((CheckBox)sender, undo: false);
		}
	}

	private void Toggle_Unchecked(object sender, RoutedEventArgs e)
	{
		if (!_rendering)
		{
			ExecuteToggle((CheckBox)sender, undo: true);
		}
	}

	private void ExecuteToggle(CheckBox toggle, bool undo)
	{
		string text = (string)toggle.Tag;
		IOptimization optimization = _manager.Find(text);
		if (optimization != null)
		{
			toggle.IsEnabled = false;
			OptimizationExecutionResult optimizationExecutionResult = (undo ? optimization.Undo() : optimization.Apply());
			_activity.Log("Registry", undo ? "OFF" : "ON", text + ": " + optimizationExecutionResult.Message, optimizationExecutionResult.Success);
			if (!optimizationExecutionResult.Success)
			{
				AkzDialogService.Show(_language.T("opt." + text + ".name"), optimizationExecutionResult.Message, "OK", null, danger: true, Window.GetWindow((DependencyObject)(object)this));
			}
			else if (!undo && optimization.RequiresRestart)
			{
				AkzDialogService.ShowApplyResult(_language.T("opt." + text + ".name"), 1, 0, requiresRestart: true, _language.CurrentLanguage == "ro", Window.GetWindow((DependencyObject)(object)this));
			}
			Render();
		}
	}

	private void RecommendedButton_Click(object sender, RoutedEventArgs e)
	{
		List<OptimizationExecutionResult> list = _manager.ApplyRecommended();
		int num = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
		bool flag = _manager.AnyRequiresRestart(list);
		_activity.Log("Registry", "Recommended profile", $"{num}/{list.Count} applied", list.All((OptimizationExecutionResult x) => x.Success));
		AkzDialogService.ShowApplyResult("AKZ FUSION", num, list.Count - num, flag && num > 0, _language.CurrentLanguage == "ro", Window.GetWindow((DependencyObject)(object)this));
		Render();
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		Render();
	}
}
