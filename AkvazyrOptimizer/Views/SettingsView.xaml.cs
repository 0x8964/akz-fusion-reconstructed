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

	private readonly UpdateService _updates;

	private bool _updatingAdvanced;

	private bool _updatingExpert;

	private bool _updateBusy;

	private bool Ro => _language.CurrentLanguage == "ro";

	public SettingsView(LanguageService language, UpdateService updates)
	{
		InitializeComponent();
		_language = language;
		_updates = updates;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		ApplyLanguage();
		ResetUpdateUi();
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
		UpdateTitleText.Text = (Ro ? "ACTUALIZARI AKZ" : "AKZ UPDATES");
		UpdateDescText.Text = (Ro ? "AKZ verifica automat la pornire daca exista o versiune noua. Poti verifica si manual; update-ul se descarca, se instaleaza si AKZ reporneste automat." : "AKZ automatically checks for a new version at startup. You can also check manually; the update downloads, installs and AKZ restarts automatically.");
		CurrentVersionLabel.Text = (Ro ? "VERSIUNE CURENTA" : "CURRENT VERSION");
		LatestVersionLabel.Text = (Ro ? "ULTIMA VERSIUNE" : "LATEST VERSION");
		CheckUpdateButton.Content = (Ro ? "VERIFICA UPDATE" : "CHECK FOR UPDATES");
		InstallUpdateButton.Content = (Ro ? "DESCARCA + ACTUALIZEAZA" : "DOWNLOAD + UPDATE");
		CurrentVersionValue.Text = _updates.CurrentVersion;
		if (!_updateBusy && InstallUpdateButton.Visibility != Visibility.Visible)
		{
			TextBlock updateStatusText = UpdateStatusText;
			string text;
			if (_updates.IsInstalled)
			{
				text = (Ro ? "Gata pentru verificare." : "Ready to check for updates.");
			}
			else
			{
				text = (Ro ? "Updater-ul functioneaza dupa instalarea AKZ prin Setup.exe. Build-urile pornite direct din Visual Studio nu se pot actualiza." : "Updater works after AKZ is installed through Setup.exe. Builds launched directly from Visual Studio cannot self-update.");
			}
			updateStatusText.Text = text;
		}
		UpdateButtons();
		_updatingAdvanced = true;
		AdvancedToggle.IsChecked = _language.AdvancedMode;
		_updatingAdvanced = false;
		_updatingExpert = true;
		ExpertToggle.IsChecked = _language.ExpertMode;
		_updatingExpert = false;
	}

	private void ResetUpdateUi()
	{
		CurrentVersionValue.Text = _updates.CurrentVersion;
		LatestVersionValue.Text = "—";
		UpdateProgress.Visibility = Visibility.Collapsed;
		UpdateProgress.Value = 0.0;
		InstallUpdateButton.Visibility = Visibility.Collapsed;
		CheckUpdateButton.IsEnabled = true;
		UpdateStateBadge.Text = (_updates.IsInstalled ? "READY" : "DEV");
		UpdateStateBadge.Foreground = (Brush)FindResource("PurpleSoftBrush");
		TextBlock updateStatusText = UpdateStatusText;
		string text;
		if (_updates.IsInstalled)
		{
			text = (Ro ? "Gata pentru verificare." : "Ready to check for updates.");
		}
		else
		{
			text = (Ro ? "Instaleaza mai intai AKZ cu Setup.exe pentru a testa update-urile reale." : "Install AKZ with Setup.exe first to test real updates.");
		}
		updateStatusText.Text = text;
	}

	public void ShowStartupUpdate(AkzUpdateCheckResult result)
	{
		if (result.State == AkzUpdateState.UpdateAvailable)
		{
			CurrentVersionValue.Text = result.CurrentVersion;
			LatestVersionValue.Text = result.LatestVersion ?? "—";
			UpdateStateBadge.Text = (Ro ? "UPDATE DISPONIBIL" : "NEW UPDATE");
			UpdateStateBadge.Foreground = (Brush)FindResource("PurpleSoftBrush");
			UpdateStatusText.Text = (Ro ? ("AKZ " + result.LatestVersion + " este disponibil. Il poti descarca si instala direct de aici.") : ("AKZ " + result.LatestVersion + " is available. Download and install it directly from here."));
			InstallUpdateButton.Visibility = Visibility.Visible;
			InstallUpdateButton.IsEnabled = true;
		}
	}

	private async void CheckUpdateButton_Click(object sender, RoutedEventArgs e)
	{
		if (!_updateBusy)
		{
			_updateBusy = true;
			CheckUpdateButton.IsEnabled = false;
			InstallUpdateButton.Visibility = Visibility.Collapsed;
			UpdateProgress.Visibility = Visibility.Collapsed;
			UpdateStateBadge.Text = (Ro ? "VERIFIC" : "CHECKING");
			UpdateStatusText.Text = (Ro ? "Verific updates.akvazyr.ro..." : "Checking updates.akvazyr.ro...");
			AkzUpdateCheckResult akzUpdateCheckResult = await _updates.CheckForUpdatesAsync();
			CurrentVersionValue.Text = akzUpdateCheckResult.CurrentVersion;
			LatestVersionValue.Text = akzUpdateCheckResult.LatestVersion ?? "—";
			switch (akzUpdateCheckResult.State)
			{
			case AkzUpdateState.DevelopmentBuild:
				UpdateStateBadge.Text = "DEV";
				UpdateStatusText.Text = (Ro ? "Acesta este un build de dezvoltare. Instaleaza AKZ prin Setup.exe; Velopack nu permite self-update direct din bin/Debug." : "This is a development build. Install AKZ through Setup.exe; Velopack does not self-update directly from bin/Debug.");
				break;
			case AkzUpdateState.UpToDate:
				UpdateStateBadge.Text = (Ro ? "LA ZI" : "UP TO DATE");
				UpdateStateBadge.Foreground = (Brush)FindResource("GreenBrush");
				UpdateStatusText.Text = (Ro ? ("AKZ " + akzUpdateCheckResult.CurrentVersion + " este ultima versiune publicata.") : ("AKZ " + akzUpdateCheckResult.CurrentVersion + " is the latest published version."));
				break;
			case AkzUpdateState.UpdateAvailable:
				UpdateStateBadge.Text = (Ro ? "UPDATE DISPONIBIL" : "UPDATE AVAILABLE");
				UpdateStateBadge.Foreground = (Brush)FindResource("PurpleSoftBrush");
				InstallUpdateButton.Visibility = Visibility.Visible;
				UpdateStatusText.Text = (Ro ? ("Versiunea " + akzUpdateCheckResult.LatestVersion + " este disponibila. Apasa butonul de update pentru descarcare si instalare.") : ("Version " + akzUpdateCheckResult.LatestVersion + " is available. Press update to download and install it."));
				break;
			case AkzUpdateState.Error:
				UpdateStateBadge.Text = "ERROR";
				UpdateStateBadge.Foreground = (Brush)FindResource("RedBrush");
				UpdateStatusText.Text = (Ro ? ("Nu am putut verifica update-ul. " + akzUpdateCheckResult.ErrorMessage) : ("Could not check for updates. " + akzUpdateCheckResult.ErrorMessage));
				break;
			}
			_updateBusy = false;
			CheckUpdateButton.IsEnabled = true;
		}
	}

	private async void InstallUpdateButton_Click(object sender, RoutedEventArgs e)
	{
		if (_updateBusy)
		{
			return;
		}
		_updateBusy = true;
		CheckUpdateButton.IsEnabled = false;
		InstallUpdateButton.IsEnabled = false;
		UpdateProgress.Value = 0.0;
		UpdateProgress.Visibility = Visibility.Visible;
		UpdateStateBadge.Text = (Ro ? "DESCARC" : "DOWNLOADING");
		UpdateStatusText.Text = (Ro ? "Descarcare update AKZ... 0%" : "Downloading AKZ update... 0%");
		try
		{
			await _updates.DownloadAvailableUpdateAsync((int progress) =>
			{
				((DispatcherObject)this).Dispatcher.Invoke((Action)(() =>
				{
					UpdateProgress.Value = progress;
					UpdateStatusText.Text = (Ro ? $"Descarcare update AKZ... {progress}%" : $"Downloading AKZ update... {progress}%");
				}));
			});
			UpdateProgress.Value = 100.0;
			UpdateStateBadge.Text = (Ro ? "INSTALARE" : "INSTALLING");
			UpdateStatusText.Text = (Ro ? "Update descarcat si verificat. AKZ se va inchide, actualiza si reporni automat." : "Update downloaded and verified. AKZ will close, update and restart automatically.");
			_updates.ApplyAvailableUpdateAndRestart();
		}
		catch (Exception ex)
		{
			UpdateStateBadge.Text = "ERROR";
			UpdateStateBadge.Foreground = (Brush)FindResource("RedBrush");
			UpdateStatusText.Text = (Ro ? ("Update-ul nu a putut fi instalat. " + ex.Message) : ("The update could not be installed. " + ex.Message));
			_updateBusy = false;
			CheckUpdateButton.IsEnabled = true;
			InstallUpdateButton.IsEnabled = true;
		}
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
