using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class RecoveryView : UserControl, IComponentConnector
{
	private readonly OptimizationManager _manager;

	private readonly LanguageService _language;

	private readonly OptimizationSessionService _sessions;

	private bool Ro => _language.CurrentLanguage == "ro";

	public RecoveryView(OptimizationManager manager, LanguageService language, OptimizationSessionService sessions)
	{
		InitializeComponent();
		_manager = manager;
		_language = language;
		_sessions = sessions;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		Loaded += (object _, RoutedEventArgs _) =>
		{
			RefreshLast();
		};
		ApplyLanguage();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("recovery.title");
		SubtitleText.Text = _language.T("recovery.subtitle");
		InfoText.Text = _language.T("recovery.info");
		UndoAllButton.Content = (Ro ? "ANULEAZA TOATE MODIFICARILE AKZ" : _language.T("recovery.undoall"));
		LastSessionTitle.Text = (Ro ? "Anuleaza Ultima Sesiune" : "Undo Last Session");
		UndoLastButton.Content = (Ro ? "ANULEAZA ULTIMA SESIUNE" : "UNDO LAST SESSION");
		RefreshLast();
	}

	private void RefreshLast()
	{
		OptimizationSession last = _sessions.GetLast();
		UndoLastButton.IsEnabled = last != null;
		TextBlock lastSessionInfo = LastSessionInfo;
		string text;
		if (last != null)
		{
			text = (Ro ? $"{last.Timestamp:dd.MM.yyyy HH:mm} • {last.Name} • {last.OptimizationIds.Count} modificari" : $"{last.Timestamp:g} • {last.Name} • {last.OptimizationIds.Count} changes");
		}
		else
		{
			text = (Ro ? "Nu exista nicio sesiune AKZ salvata." : "No saved AKZ optimization session.");
		}
		lastSessionInfo.Text = text;
	}

	private void UndoLastButton_Click(object sender, RoutedEventArgs e)
	{
		OptimizationSession last = _sessions.GetLast();
		if (last != null && AkzDialogService.Show(Ro ? "Anuleaza ultima sesiune" : "Undo last session", Ro ? $"Restaurez cele {last.OptimizationIds.Count} modificari din ultima sesiune?" : $"Restore the {last.OptimizationIds.Count} changes from the last session?", Ro ? "RESTAUREAZA" : "RESTORE", Ro ? "ANULEAZA" : "CANCEL", danger: false, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			List<OptimizationExecutionResult> list = _manager.UndoLastSession();
			int value = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
			AkzDialogService.Show("AKZ Recovery", Ro ? $"Restaurate: {value}/{list.Count}" : $"Restored: {value}/{list.Count}", "OK", null, list.Any((OptimizationExecutionResult x) => !x.Success), Window.GetWindow((DependencyObject)(object)this));
			RefreshLast();
		}
	}

	private void UndoAllButton_Click(object sender, RoutedEventArgs e)
	{
		if (AkzDialogService.Show("AKZ Recovery", Ro ? "Restaurez toate modificarile AKZ pentru care exista backup?" : "Restore all supported AKZ changes?", Ro ? "RESTAUREAZA TOT" : "RESTORE ALL", Ro ? "ANULEAZA" : "CANCEL", danger: true, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
		{
			List<OptimizationExecutionResult> list = _manager.UndoAll();
			int value = Enumerable.Count(list, (OptimizationExecutionResult x) => x.Success);
			AkzDialogService.Show("AKZ Recovery", Ro ? $"Restaurate: {value}/{list.Count}" : $"Restored: {value}/{list.Count}", "OK", null, list.Any((OptimizationExecutionResult x) => !x.Success), Window.GetWindow((DependencyObject)(object)this));
			RefreshLast();
		}
	}
}
