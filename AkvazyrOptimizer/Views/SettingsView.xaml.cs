using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class SettingsView : UserControl, IComponentConnector
{
	private readonly LanguageService _language;


	private bool _updatingAdvanced;

	private bool _updatingExpert;


	private bool Ro => _language.CurrentLanguage == "ro";

	public SettingsView(LanguageService language)
	{
		InitializeComponent();
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		ApplyLanguage();
	}

	private void ApplyLanguage()
	{
		TitleText.Text = _language.T("settings.title");
		SubtitleText.Text = _language.T("settings.subtitle");
		LanguageTitle.Text = _language.T("settings.language");
		LanguageDesc.Text = _language.T("settings.language.desc");
		AboutTitle.Text = _language.T("settings.about");
		VersionText.Text = (Ro ? ("Versiunea " + AppVersion.Current + " • Windows 10/11 • x64") : ("Version " + AppVersion.Current + " • Windows 10/11 • x64"));
		SafetyTitle.Text = _language.T("settings.safety");
		SafetyDesc.Text = _language.T("settings.safety.desc");
		ModeTitleText.Text = (Ro ? "MOD SAFE / ADVANCED" : "SAFE / ADVANCED MODE");
		ModeDescText.Text = (Ro ? "Safe ascunde controalele Advanced de registry/policy. Advanced expune HAGS, power throttling si controale pe baza de policy cu avertismente." : "Safe hides Advanced registry/policy controls. Advanced exposes HAGS, power throttling and policy-based controls with warnings.");
		ExpertTitleText.Text = (Ro ? "EXPERT OVERRIDE" : "EXPERT OVERRIDE");
		ExpertDescText.Text = (Ro ? "Permite aplicarea si eliminarea tweak-urilor chiar daca AKZ nu poate crea/gasi backup-ul registry. Advanced Mode este activat automat." : "Allows tweaks to be applied or removed even when AKZ cannot create/find the registry backup. Advanced Mode is enabled automatically.");
		ExpertWarningText.Text = (Ro ? "ATENTIE: fara backup, revenirea exacta la valoarea anterioara nu poate fi garantata. AKZ va elimina valoarea gestionata cand dai OFF." : "WARNING: without a backup, exact restoration cannot be guaranteed. AKZ will remove its managed value when you turn the tweak OFF.");
		ThemeTitleText.Text = (Ro ? "TEMA" : "THEME");
		ThemeDescText.Text = (Ro ? "AKZ Black Edition activa: fundal foarte inchis, contrast mai bun si accent mov mai clar pentru lizibilitate." : "AKZ Black Edition active: full dark background, deeper contrast and stronger purple accent for better readability.");
		UpdateButtons();
		_updatingAdvanced = true;
		AdvancedToggle.IsChecked = _language.AdvancedMode;
		_updatingAdvanced = false;
		_updatingExpert = true;
		ExpertToggle.IsChecked = _language.ExpertMode;
		_updatingExpert = false;
	}





	private void UpdateButtons()
	{
		EnglishButton.Background = ((_language.CurrentLanguage == "en") ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(37, 42, 60)));
		RomanianButton.Background = ((_language.CurrentLanguage == "ro") ? ((Brush)FindResource("PurpleBrush")) : new SolidColorBrush(Color.FromRgb(37, 42, 60)));
		EnglishButton.Foreground = Brushes.White;
		RomanianButton.Foreground = Brushes.White;
	}

	private void AdvancedToggle_Checked(object sender, RoutedEventArgs e)
	{
		if (!_updatingAdvanced && _language != null)
		{
			_language.SetAdvancedMode(enabled: true);
		}
	}

	private void AdvancedToggle_Unchecked(object sender, RoutedEventArgs e)
	{
		if (!_updatingAdvanced && _language != null)
		{
			if (_language.ExpertMode)
			{
				_updatingAdvanced = true;
				AdvancedToggle.IsChecked = true;
				_updatingAdvanced = false;
			}
			else
			{
				_language.SetAdvancedMode(enabled: false);
			}
		}
	}

	private void ExpertToggle_Checked(object sender, RoutedEventArgs e)
	{
		if (!_updatingExpert && _language != null)
		{
			_language.SetExpertMode(enabled: true);
			_updatingAdvanced = true;
			AdvancedToggle.IsChecked = true;
			_updatingAdvanced = false;
		}
	}

	private void ExpertToggle_Unchecked(object sender, RoutedEventArgs e)
	{
		if (!_updatingExpert && _language != null)
		{
			_language.SetExpertMode(enabled: false);
		}
	}

	private void EnglishButton_Click(object sender, RoutedEventArgs e)
	{
		_language.SetLanguage("en");
	}

	private void RomanianButton_Click(object sender, RoutedEventArgs e)
	{
		_language.SetLanguage("ro");
	}
}
