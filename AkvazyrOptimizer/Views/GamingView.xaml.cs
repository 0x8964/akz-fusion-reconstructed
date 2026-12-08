using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using AkvazyrOptimizer.Tweaks;

namespace AkvazyrOptimizer.Views;

public partial class GamingView : UserControl, IComponentConnector
{
	private readonly OptimizationManager _manager;

	private readonly LanguageService _language;

	private readonly GameFocusService _focus;

	private bool _rendering;

	private bool Ro => _language.CurrentLanguage == "ro";

	public GamingView(OptimizationManager manager, LanguageService language, GameFocusService focus)
	{
		InitializeComponent();
		_manager = manager;
		_language = language;
		_focus = focus;
		FocusTargetBox.Text = _focus.TargetProcess;
		_focus.StatusChanged += (object? _, EventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(UpdateFocusUi), Array.Empty<object>());
		};
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
			Render();
		};
		_language.SettingsChanged += (object? _, EventArgs _) =>
		{
			Render();
		};
		ApplyLanguage();
		Render();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("gaming.title");
		SubtitleText.Text = _language.T("gaming.subtitle");
		ProfileTitle.Text = _language.T("gaming.quick");
		ProfileDesc.Text = _language.T("gaming.quick.desc");
		ApplyProfileButton.Content = _language.T("gaming.apply");
		LatencyTitle.Text = _language.T("gaming.latency");
		LatencyDesc.Text = _language.T("gaming.latency.desc");
		LatencyButton.Content = _language.T("gaming.latency.apply");
		XtremeTitle.Text = _language.T("gaming.xtreme");
		XtremeDesc.Text = _language.T("gaming.xtreme.desc");
		XtremeButton.Content = _language.T("gaming.xtreme.apply");
		XtremePlusTitle.Text = _language.T("gaming.xtremeplus");
		XtremePlusDesc.Text = _language.T("gaming.xtremeplus.desc");
		XtremePlusButton.Content = _language.T("gaming.xtremeplus.apply");
		FocusTitle.Text = _language.T("gaming.focus.title");
		FocusDesc.Text = _language.T("gaming.focus.desc");
		FocusTargetBox.ToolTip = _language.T("gaming.focus.target");
		ActiveTitle.Text = _language.T("gaming.active") + (Ro ? " • comuta individual" : " • toggle individually");
		UpdateFocusUi();
	}

	private void Render()
	{
		_rendering = true;
		GamingTweaksPanel.Children.Clear();
		foreach (IOptimization item in from x in _manager.Optimizations.Where((IOptimization x) =>
			{
				switch (x.Category)
				{
				case "Gaming":
				case "Power":
				case "Input":
				case "Visual":
				case "Graphics":
				case "Background":
					return true;
				default:
					return false;
				}
			})
			where _language.AdvancedMode || !x.IsAdvanced
			select x)
		{
			bool value = item.IsApplied();
			Border border = new Border
			{
				Style = (Style)FindResource(item.IsAdvanced ? "AccentCardStyle" : "CardStyle"),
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
			stackPanel.Children.Add(new TextBlock
			{
				Text = _language.T("opt." + item.Id + ".name"),
				FontSize = 16.0,
				FontWeight = FontWeights.SemiBold
			});
			stackPanel.Children.Add(new TextBlock
			{
				Text = _language.T("opt." + item.Id + ".desc"),
				Foreground = (Brush)FindResource("MutedBrush"),
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 4.0, 20.0, 0.0)
			});
			grid.Children.Add(stackPanel);
			CheckBox checkBox = new CheckBox
			{
				Style = (Style)FindResource("ToggleSwitch"),
				IsChecked = value,
				Tag = item.Id,
				VerticalAlignment = VerticalAlignment.Center
			};
			checkBox.Checked += On;
			checkBox.Unchecked += Off;
			Grid.SetColumn(checkBox, 1);
			grid.Children.Add(checkBox);
			border.Child = grid;
			GamingTweaksPanel.Children.Add(border);
		}
		_rendering = false;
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
			if (!optimizationExecutionResult.Success)
			{
				AkzDialogService.Show(_language.T("opt." + optimization.Id + ".name"), optimizationExecutionResult.Message, "OK", null, danger: true, Window.GetWindow((DependencyObject)(object)this));
			}
			else if (!undo && optimization.RequiresRestart)
			{
				AkzDialogService.ShowApplyResult(_language.T("opt." + optimization.Id + ".name"), 1, 0, requiresRestart: true, Ro, Window.GetWindow((DependencyObject)(object)this));
			}
			Render();
		}
	}

	private void ApplyAndShow(string profile)
	{
		bool flag = _manager.ProfileRequiresRestart(profile);
		List<OptimizationExecutionResult> list = _manager.ApplyProfile(profile);
		int num = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
		string title;
		if (profile == "xtreme")
		{
			title = "AKZ XTREME FPS";
		}
		else
		{
			title = ((profile == "xtremeplus") ? "AKZ XTREME+ FPS" : "AKZ Fusion");
		}
		AkzDialogService.ShowApplyResult(title, num, list.Count - num, flag && num > 0, Ro, Window.GetWindow((DependencyObject)(object)this));
		Render();
	}

	private void ApplyProfileButton_Click(object s, RoutedEventArgs e)
	{
		ApplyAndShow("gaming");
	}

	private void LatencyButton_Click(object s, RoutedEventArgs e)
	{
		ApplyAndShow("lowlatency");
	}

	private void XtremePlusButton_Click(object s, RoutedEventArgs e)
	{
		if (AkzDialogService.Show("AKZ XTREME+ FPS", Ro ? "XTREME+ aplica profilul maxim AKZ, inclusiv reducere agresiva a proceselor/UI de fundal si QoS pentru benchmark/gaming. Consum si temperaturi mai mari sunt normale. Windows Security ramane activ. Continui?" : "XTREME+ applies the maximum AKZ profile, including deeper background/UI suppression and benchmark/gaming QoS tuning. Higher power use and temperatures are expected. Windows Security stays enabled. Continue?", Ro ? "APLICA XTREME+" : "APPLY XTREME+", Ro ? "ANULEAZA" : "CANCEL", danger: true, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			ApplyAndShow("xtremeplus");
		}
	}

	private void FocusToggleButton_Click(object s, RoutedEventArgs e)
	{
		if (_focus.Enabled)
		{
			_focus.Disable();
		}
		else
		{
			if (string.IsNullOrWhiteSpace(FocusTargetBox.Text))
			{
				AkzDialogService.Show("AKZ Game Focus", Ro ? "Scrie numele procesului jocului, de exemplu cs2.exe." : "Enter the game process name, for example cs2.exe.", "OK", null, danger: true, Window.GetWindow((DependencyObject)(object)this));
				return;
			}
			_focus.Configure(FocusTargetBox.Text, enabled: true);
		}
		UpdateFocusUi();
	}

	private void UpdateFocusUi()
	{
		FocusToggleButton.Content = (_focus.Enabled ? _language.T("gaming.focus.disable") : _language.T("gaming.focus.enable"));
		TextBlock focusStatusText = FocusStatusText;
		focusStatusText.Text = _focus.Status switch
		{
			"Focused" => Ro ? ("ACTIV • " + _focus.TargetProcess + ".exe este prioritizat") : ("ACTIVE • " + _focus.TargetProcess + ".exe is prioritized"), 
			"Waiting" => Ro ? ("ASTEAPTA • porneste " + _focus.TargetProcess + ".exe") : ("WAITING • start " + _focus.TargetProcess + ".exe"), 
			"Error" => Ro ? "EROARE • nu am putut aplica focus" : "ERROR • could not apply focus", 
			_ => Ro ? "OPRIT" : "OFF", 
		};
		FocusTargetBox.IsEnabled = !_focus.Enabled;
	}

	private void XtremeButton_Click(object s, RoutedEventArgs e)
	{
		if (AkzDialogService.Show("AKZ XTREME FPS", Ro ? "Acest profil aplica tweak-uri Advanced si un profil de energie agresiv. Consum si temperaturi mai mari sunt normale. Windows Security ramane activ. Continui?" : "This profile applies Advanced tweaks and aggressive power tuning. Higher power use and temperatures are expected. Windows Security stays enabled. Continue?", Ro ? "APLICA XTREME" : "APPLY XTREME", Ro ? "ANULEAZA" : "CANCEL", danger: true, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			ApplyAndShow("xtreme");
		}
	}
}
