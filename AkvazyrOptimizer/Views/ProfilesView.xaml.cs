using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;
using AkvazyrOptimizer.Tweaks;
using Microsoft.Win32;

namespace AkvazyrOptimizer.Views;

public partial class ProfilesView : UserControl, IComponentConnector
{
	private readonly OptimizationManager _manager;

	private readonly ActivityService _activity;

	private readonly LanguageService _language;

	private bool Ro => _language.CurrentLanguage == "ro";

	public ProfilesView(OptimizationManager manager, ActivityService activity, LanguageService language)
	{
		InitializeComponent();
		_manager = manager;
		_activity = activity;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			Build();
		};
		Build();
	}

	private void Build()
	{
		ProfilesPanel.Children.Clear();
		Add(Ro ? "SIGUR / RECOMANDAT" : "SAFE / RECOMMENDED", Ro ? "Doar tweak-uri AKZ recomandate si reversibile." : "Recommended reversible AKZ tweaks only.", "recommended", advanced: false);
		Add("GAMING", Ro ? "Game Mode, control captura, performanta UI si profil de energie AKZ." : "Game Mode, capture control, UI performance and AKZ power profile.", "gaming", advanced: false);
		Add(Ro ? "LATENTA REDUSA" : "LOW LATENCY", Ro ? "Gaming plus raspuns mouse/tastatura si timpi UI mai rapizi." : "Gaming plus mouse/keyboard response and faster UI timing.", "lowlatency", advanced: false);
		Add(Ro ? "COMPETITIV" : "COMPETITIVE", Ro ? "Profil agresiv cu grafica, energie si background Advanced." : "Aggressive profile including Advanced graphics/power/background controls.", "competitive", advanced: true);
		Add("AKZ XTREME FPS", Ro ? "Performanta maxima AKZ: competitive + MMCSS + reducere background + power agresiv." : "Maximum AKZ performance profile: competitive + MMCSS gaming scheduling + background suppression + aggressive power tuning.", "xtreme", advanced: true);
		Add("AKZ XTREME+ FPS", Ro ? "Nivel maxim: XTREME plus UI/background extra si QoS pentru benchmark/gaming." : "Maximum level: XTREME plus deeper UI/background suppression and benchmark/gaming QoS.", "xtremeplus", advanced: true);
		Add("STREAMING", Ro ? "Gaming agresiv, dar mai conservator cu aplicatiile folosite la streaming." : "Gaming-focused setup that stays conservative around background apps used for streaming.", "streaming", advanced: false);
		Add(Ro ? "CONFIDENTIALITATE" : "PRIVACY", Ro ? "Reduce ID-ul de reclame, experientele personalizate si sugestiile Windows." : "Reduces advertising ID, tailored experiences and Windows suggestion noise.", "privacy", advanced: false);
		Add(Ro ? "WINDOWS / ECHILIBRAT" : "WINDOWS / BALANCED", Ro ? "Restaureaza toate valorile tweak-urilor pentru care AKZ are backup." : "Restores all tweak values for which AKZ has a backup.", "balanced", advanced: true);
	}

	private void Add(string title, string desc, string id, bool advanced)
	{
		Border border = new Border
		{
			Style = (Style)FindResource(advanced ? "AccentCardStyle" : "CardStyle"),
			Width = 365.0,
			MinHeight = 170.0,
			Margin = new Thickness(0.0, 0.0, 12.0, 12.0)
		};
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(new TextBlock
		{
			Text = title,
			FontSize = 18.0,
			FontWeight = FontWeights.Bold,
			Foreground = (Brush)FindResource(advanced ? "PurpleSoftBrush" : "TextBrush")
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = desc,
			Foreground = (Brush)FindResource("MutedBrush"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 7.0, 0.0, 14.0)
		});
		Button button = new Button
		{
			Content = ((!(id == "balanced")) ? (Ro ? "APLICA PROFIL" : "APPLY PROFILE") : (Ro ? "RESTAUREAZA" : "RESTORE")),
			Style = (Style)FindResource((id == "balanced") ? "SecondaryButton" : "PrimaryButton"),
			Height = 40.0,
			Tag = id
		};
		button.Click += Apply_Click;
		stackPanel.Children.Add(button);
		border.Child = stackPanel;
		ProfilesPanel.Children.Add(border);
	}

	private void Apply_Click(object sender, RoutedEventArgs e)
	{
		string text = (string)((Button)sender).Tag;
		bool flag;
		switch (text)
		{
		case "competitive":
		case "xtreme":
		case "xtremeplus":
		case "balanced":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag || AkzDialogService.Show("AKZ Profiles", text switch
		{
			"xtreme" => Ro ? "AKZ XTREME FPS aplica tweak-uri Advanced si power agresiv pe AC. Consum si temperaturi mai mari sunt normale. Windows Security ramane activ. Continui?" : "AKZ XTREME FPS applies Advanced performance tweaks and aggressive AC power tuning. Higher heat/power use is expected. Windows Security remains enabled. Continue?", 
			"xtremeplus" => Ro ? "AKZ XTREME+ aplica nivelul maxim de optimizare, inclusiv QoS si reducere extinsa a background-ului. Windows Security ramane activ. Continui?" : "AKZ XTREME+ applies the maximum optimization level, including QoS and deeper background suppression. Windows Security stays enabled. Continue?", 
			"competitive" => Ro ? "Profilul Competitiv aplica tweak-uri Advanced si poate necesita drepturi de administrator/restart. Continui?" : "Competitive applies Advanced tweaks and may require administrator rights/restart. Continue?", 
			_ => Ro ? "Restaurez toate valorile tweak-urilor pentru care AKZ are backup?" : "Restore all AKZ-backed tweak values?", 
		}, (!(text == "balanced")) ? (Ro ? "CONTINUA" : "CONTINUE") : (Ro ? "RESTAUREAZA" : "RESTORE"), Ro ? "ANULEAZA" : "CANCEL", text != "balanced", Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			bool flag2 = text != "balanced" && _manager.ProfileRequiresRestart(text);
			List<OptimizationExecutionResult> list = ((text == "balanced") ? _manager.UndoAll() : _manager.ApplyProfile(text));
			int num = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
			_activity.Log("Profiles", text, $"{num}/{list.Count}", list.All((OptimizationExecutionResult x) => x.Success));
			AkzDialogService.ShowApplyResult(Ro ? "Profiluri AKZ" : "AKZ Profiles", num, list.Count - num, flag2 && num > 0, Ro, Window.GetWindow((DependencyObject)(object)this));
		}
	}

	private void Export_Click(object s, RoutedEventArgs e)
	{
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Filter = "AKZ Profile (*.akzprofile)|*.akzprofile",
			FileName = "AKZ-Custom.akzprofile"
		};
		if (saveFileDialog.ShowDialog() == true)
		{
			Dictionary<string, bool> value = _manager.Optimizations.ToDictionary((IOptimization x) => x.Id, (IOptimization x) => x.IsApplied());
			File.WriteAllText(saveFileDialog.FileName, JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			_activity.Log("Profiles", "Export", saveFileDialog.FileName);
		}
	}

	private void Import_Click(object s, RoutedEventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = "AKZ Profile (*.akzprofile)|*.akzprofile"
		};
		if (openFileDialog.ShowDialog() != true)
		{
			return;
		}
		try
		{
			Dictionary<string, bool> dictionary = JsonSerializer.Deserialize<Dictionary<string, bool>>(File.ReadAllText(openFileDialog.FileName)) ?? new Dictionary<string, bool>();
			int num = 0;
			foreach (KeyValuePair<string, bool> item in dictionary)
			{
				IOptimization optimization = _manager.Find(item.Key);
				if (optimization != null)
				{
					OptimizationExecutionResult optimizationExecutionResult;
					if (item.Value)
					{
						optimizationExecutionResult = (optimization.IsApplied() ? null : optimization.Apply());
					}
					else
					{
						optimizationExecutionResult = (optimization.IsApplied() ? optimization.Undo() : null);
					}
					if (optimizationExecutionResult == null || optimizationExecutionResult.Success)
					{
						num++;
					}
				}
			}
			_activity.Log("Profiles", "Import", $"{openFileDialog.FileName}: {num}/{dictionary.Count}");
			AkzDialogService.Show(Ro ? "Profiluri AKZ" : "AKZ Profiles", Ro ? $"Profil importat. {num}/{dictionary.Count} intrari procesate." : $"Profile imported. {num}/{dictionary.Count} entries processed.", "OK", null, danger: false, Window.GetWindow((DependencyObject)(object)this));
		}
		catch (Exception ex)
		{
			_activity.Log("Profiles", "Import", ex.Message, success: false);
			AkzDialogService.Show("AKZ Profiles", ex.Message, "OK", null, danger: true, Window.GetWindow((DependencyObject)(object)this));
		}
	}
}
