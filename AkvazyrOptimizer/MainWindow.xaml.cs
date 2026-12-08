using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using AkvazyrOptimizer.Services;
using AkvazyrOptimizer.Views;

namespace AkvazyrOptimizer;

public partial class MainWindow : Window, IComponentConnector
{
	private readonly LanguageService _language;

	private readonly DashboardView _dashboardView;

	private readonly RegistryView _registryView;

	private readonly AppsView _appsView;

	private readonly GamingView _gamingView;

	private readonly CleanupView _cleanupView;

	private readonly ToolsView _toolsView;

	private readonly RecoveryView _recoveryView;

	private readonly SettingsView _settingsView;

	private readonly ServicesView _servicesView;

	private readonly StartupView _startupView;

	private readonly ProcessesView _processesView;

	private readonly HardwareView _hardwareView;

	private readonly NetworkView _networkView;

	private readonly ProfilesView _profilesView;

	private readonly PrivacyView _privacyView;

	private readonly RecommendationsView _recommendView;

	private readonly ActivityView _activityView;

	private readonly AccountView _accountView;

	private readonly AdminView _adminView;

	private readonly SupabaseAuthService _auth;

	private readonly AkzAdminService _adminService;

	private readonly UpdateService _updates;

	private string? _startupUpdateVersion;

	private bool _premiumUnlocked;

	private bool _isAdmin;

	private bool _adminCheckInProgress;

	private Button[] NavButtons => new Button[19]
	{
		DashboardButton, RecommendButton, ProfilesButton, RegistryButton, GamingButton, PrivacyButton, CleanupButton, AppsButton, StartupButton, ServicesButton,
		ProcessesButton, NetworkButton, HardwareButton, ToolsButton, ActivityButton, RecoveryButton, AccountButton, AdminButton, SettingsButton
	};

	private Button[] PremiumButtons => new Button[16]
	{
		DashboardButton, RecommendButton, ProfilesButton, RegistryButton, GamingButton, PrivacyButton, CleanupButton, AppsButton, StartupButton, ServicesButton,
		ProcessesButton, NetworkButton, HardwareButton, ToolsButton, ActivityButton, RecoveryButton
	};

	public MainWindow()
	{
		InitializeComponent();
		_language = new LanguageService();
		ActivityService activityService = new ActivityService();
		OptimizationSessionService sessions = new OptimizationSessionService();
		RegistryBackupService backup = new RegistryBackupService();
		backup.AllowUnsafeApply = _language.ExpertMode;
		_language.SettingsChanged += (object? _, EventArgs _) =>
		{
			backup.AllowUnsafeApply = _language.ExpertMode;
		};
		OptimizationManager optimizationManager = new OptimizationManager(backup, sessions);
		CleanupService cleanupService = new CleanupService();
		SystemInfoService systemInfo = new SystemInfoService();
		StartupManagerService startupManagerService = new StartupManagerService();
		SystemScanService scanService = new SystemScanService(optimizationManager, cleanupService, startupManagerService, _language);
		InstalledAppsService appsService = new InstalledAppsService();
		SystemToolsService tools = new SystemToolsService();
		_updates = new UpdateService();
		ServiceManagerService service = new ServiceManagerService();
		ProcessManagerService processManagerService = new ProcessManagerService();
		GameFocusService gameFocus = new GameFocusService(processManagerService, activityService);
		BootAnalyzerService boot = new BootAnalyzerService();
		HardwareMonitorService service2 = new HardwareMonitorService();
		SystemHealthService health = new SystemHealthService();
		NetworkService service3 = new NetworkService();
		RecommendationService service4 = new RecommendationService(optimizationManager, cleanupService);
		_auth = new SupabaseAuthService();
		_adminService = new AkzAdminService(_auth);
		_dashboardView = new DashboardView(systemInfo, scanService, optimizationManager, _language, sessions);
		_registryView = new RegistryView(optimizationManager, _language, activityService);
		_appsView = new AppsView(appsService, _language, activityService);
		_gamingView = new GamingView(optimizationManager, _language, gameFocus);
		_cleanupView = new CleanupView(cleanupService, _language);
		_toolsView = new ToolsView(tools, _language);
		_recoveryView = new RecoveryView(optimizationManager, _language, sessions);
		_settingsView = new SettingsView(_language, _updates);
		_servicesView = new ServicesView(service, activityService);
		_startupView = new StartupView(startupManagerService, activityService, boot, _language);
		_processesView = new ProcessesView(processManagerService, activityService);
		_hardwareView = new HardwareView(service2, health);
		_networkView = new NetworkView(service3, activityService);
		_profilesView = new ProfilesView(optimizationManager, activityService, _language);
		_privacyView = new PrivacyView(optimizationManager, _language, activityService);
		_recommendView = new RecommendationsView(service4, optimizationManager, cleanupService, activityService);
		_activityView = new ActivityView(activityService, _language);
		_accountView = new AccountView(_auth, _language);
		_adminView = new AdminView(_adminService, _language);
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		_auth.SessionChanged += Auth_SessionChanged;
		Loaded += MainWindow_Loaded;
		Closed += (object? _, EventArgs _) =>
		{
			gameFocus.Dispose();
		};
		ApplyLanguage();
		RefreshLicenseGate(forceLockUntilVerified: true);
		SetAdminState(isAdmin: false);
		Navigate(_accountView, AccountButton);
	}

	private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
	{
		Loaded -= MainWindow_Loaded;
		try
		{
			await InitializePremiumAccessAsync();
		}
		catch (Exception ex)
		{
			AppDiagnostics.Log("Premium startup verification failed", ex);
			RefreshLicenseGate();
			SetAdminState(isAdmin: false);
			Navigate(_accountView, AccountButton);
		}
		await CheckStartupUpdateSafeAsync();
	}

	private void Auth_SessionChanged(object? sender, EventArgs e)
	{
		if (!((DispatcherObject)this).Dispatcher.CheckAccess())
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(HandleSessionChangedOnUi), Array.Empty<object>());
		}
		else
		{
			HandleSessionChangedOnUi();
		}
	}

	private void HandleSessionChangedOnUi()
	{
		RefreshLicenseGate();
		_ = RefreshAdminAccessSafeAsync();
	}

	private void ApplyLanguage()
	{
		AppSubtitleText.Text = _language.T("app.subtitle");
		ControlCenterText.Text = ((_language.CurrentLanguage == "ro") ? "CENTRU CONTROL" : "CONTROL CENTER");
		DashboardButton.Content = "⌂  " + _language.T("nav.dashboard");
		RecommendButton.Content = "✦  " + _language.T("nav.recommend");
		ProfilesButton.Content = "◆  " + _language.T("nav.profiles");
		RegistryButton.Content = "⚡  " + _language.T("nav.registry");
		GamingButton.Content = "◈  " + _language.T("nav.gaming");
		PrivacyButton.Content = "◉  " + _language.T("nav.privacy");
		CleanupButton.Content = "✧  " + _language.T("nav.cleanup");
		AppsButton.Content = "▦  " + _language.T("nav.apps");
		StartupButton.Content = "↥  " + _language.T("nav.startup");
		ServicesButton.Content = "≡  " + _language.T("nav.services");
		ProcessesButton.Content = "◎  " + _language.T("nav.processes");
		NetworkButton.Content = "⌁  " + _language.T("nav.network");
		HardwareButton.Content = "▣  " + _language.T("nav.hardware");
		ToolsButton.Content = "⚙  " + _language.T("nav.tools");
		ActivityButton.Content = "◷  " + _language.T("nav.activity");
		RecoveryButton.Content = "↶  " + _language.T("nav.recovery");
		AccountButton.Content = "◇  " + ((_language.CurrentLanguage == "ro") ? "Cont AKZ" : "AKZ Account");
		AdminButton.Content = "♛  AKZ ADMIN";
		SettingsButton.Content = "●  " + _language.T("nav.settings");
		FooterCopyrightText.Text = "© Akvazyr Systems";
		VersionBadgeText.Text = "v" + AppVersion.Current;
		if (UpdateBanner.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(_startupUpdateVersion))
		{
			SetUpdateBannerText(_startupUpdateVersion);
		}
		DependencyObject[] array = new DependencyObject[19]
		{
			_dashboardView, _registryView, _appsView, _gamingView, _cleanupView, _toolsView, _recoveryView, _settingsView, _servicesView, _startupView,
			_processesView, _hardwareView, _networkView, _profilesView, _privacyView, _recommendView, _activityView, _accountView, _adminView
		};
		for (int i = 0; i < array.Length; i++)
		{
			UiLocalizationService.Apply(array[i], _language.CurrentLanguage);
		}
		RefreshLicenseGate();
	}

	private async Task InitializePremiumAccessAsync()
	{
		if (!_auth.IsLoggedIn)
		{
			RefreshLicenseGate();
			SetAdminState(isAdmin: false);
			Navigate(_accountView, AccountButton);
			return;
		}
		if (!(await _auth.RestoreSessionAsync()).Success)
		{
			RefreshLicenseGate();
			SetAdminState(isAdmin: false);
			Navigate(_accountView, AccountButton);
			return;
		}
		AuthOperationResult license = await _auth.ValidateCurrentLicenseAsync();
		RefreshLicenseGate();
		await RefreshAdminAccessSafeAsync();
		if (license.Success && _premiumUnlocked)
		{
			Navigate(_dashboardView, DashboardButton);
		}
		else
		{
			Navigate(_accountView, AccountButton);
		}
	}

	private void RefreshLicenseGate(bool forceLockUntilVerified = false)
	{
		_premiumUnlocked = !forceLockUntilVerified && _auth.HasLicenseAccess;
		Button[] premiumButtons = PremiumButtons;
		foreach (Button obj in premiumButtons)
		{
			obj.IsEnabled = _premiumUnlocked;
			obj.Opacity = (_premiumUnlocked ? 1.0 : 0.38);
			Button obj2 = obj;
			object toolTip;
			if (_premiumUnlocked)
			{
				toolTip = null;
			}
			else
			{
				toolTip = ((_language.CurrentLanguage == "ro") ? "Necesita o licenta AKZ activa." : "Requires an active AKZ license.");
			}
			obj2.ToolTip = toolTip;
		}
		AccountButton.IsEnabled = true;
		SettingsButton.IsEnabled = true;
		AdminButton.IsEnabled = _isAdmin;
		OnlineText.Text = (_premiumUnlocked ? ("● " + ((_language.CurrentLanguage == "ro") ? "LICENTA ACTIVA" : "LICENSE ACTIVE")) : ("● " + ((_language.CurrentLanguage == "ro") ? "LICENTA NECESARA" : "LICENSE REQUIRED")));
		OnlineText.Foreground = (Brush)FindResource(_premiumUnlocked ? "GreenBrush" : "PurpleSoftBrush");
	}

	private async Task RefreshAdminAccessSafeAsync()
	{
		if (_adminCheckInProgress)
		{
			return;
		}
		_adminCheckInProgress = true;
		try
		{
			if (!_auth.IsLoggedIn)
			{
				SetAdminState(isAdmin: false);
			}
			else
			{
				SetAdminState((await _adminService.CheckAdminAsync()).Success);
			}
		}
		catch (Exception ex)
		{
			AppDiagnostics.Log("Admin access verification failed", ex);
			SetAdminState(isAdmin: false);
		}
		finally
		{
			_adminCheckInProgress = false;
		}
	}

	private void SetAdminState(bool isAdmin)
	{
		if (!((DispatcherObject)this).Dispatcher.CheckAccess())
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
			{
				SetAdminState(isAdmin);
			}), Array.Empty<object>());
			return;
		}
		_isAdmin = isAdmin;
		AdminButton.Visibility = ((!isAdmin) ? Visibility.Collapsed : Visibility.Visible);
		AdminButton.IsEnabled = isAdmin;
		AdminButton.Opacity = (isAdmin ? 1.0 : 0.0);
		if (!isAdmin && ContentHost.Content == _adminView)
		{
			Navigate(_accountView, AccountButton);
		}
	}

	private void Navigate(object view, Button activeButton)
	{
		if (!_premiumUnlocked && PremiumButtons.Contains(activeButton, null))
		{
			ContentHost.Content = _accountView;
			activeButton = AccountButton;
		}
		else if (activeButton == AdminButton && !_isAdmin)
		{
			ContentHost.Content = _accountView;
			activeButton = AccountButton;
		}
		else
		{
			ContentHost.Content = view;
		}
		Button[] navButtons = NavButtons;
		foreach (Button obj in navButtons)
		{
			obj.Background = ((obj == activeButton) ? new SolidColorBrush(Color.FromRgb(26, 16, 43)) : Brushes.Transparent);
			obj.Foreground = Brushes.White;
		}
	}

	private async Task CheckStartupUpdateSafeAsync()
	{
		try
		{
			AkzUpdateCheckResult akzUpdateCheckResult = await _updates.CheckForUpdatesAsync();
			if (akzUpdateCheckResult.State == AkzUpdateState.UpdateAvailable && !string.IsNullOrWhiteSpace(akzUpdateCheckResult.LatestVersion))
			{
				_startupUpdateVersion = akzUpdateCheckResult.LatestVersion;
				_settingsView.ShowStartupUpdate(akzUpdateCheckResult);
				SetUpdateBannerText(akzUpdateCheckResult.LatestVersion);
				UpdateBanner.Visibility = Visibility.Visible;
				bool flag = _language.CurrentLanguage == "ro";
				if (AkzDialogService.Show(flag ? "UPDATE DISPONIBIL" : "NEW UPDATE", flag ? ("AKZ Fusion " + akzUpdateCheckResult.LatestVersion + " este disponibil. Il poti descarca si instala direct din aplicatie.") : ("AKZ Fusion " + akzUpdateCheckResult.LatestVersion + " is available. You can download and install it directly from the app."), flag ? "VEZI UPDATE" : "VIEW UPDATE", flag ? "MAI TARZIU" : "LATER", danger: false, this) == AkzDialogResult.Primary)
				{
					Navigate(_settingsView, SettingsButton);
				}
			}
		}
		catch (Exception ex)
		{
			AppDiagnostics.Log("Startup update check failed", ex);
		}
	}

	private void SetUpdateBannerText(string version)
	{
		bool flag = _language.CurrentLanguage == "ro";
		UpdateBannerTitle.Text = (flag ? "UPDATE DISPONIBIL" : "NEW UPDATE");
		UpdateBannerText.Text = (flag ? ("AKZ " + version + " este disponibil.") : ("AKZ " + version + " is available."));
		UpdateBannerViewButton.Content = (flag ? "VEZI UPDATE" : "VIEW UPDATE");
	}

	private void UpdateBannerView_Click(object sender, RoutedEventArgs e)
	{
		Navigate(_settingsView, SettingsButton);
		UpdateBanner.Visibility = Visibility.Collapsed;
	}

	private void UpdateBannerClose_Click(object sender, RoutedEventArgs e)
	{
		UpdateBanner.Visibility = Visibility.Collapsed;
	}

	private void DashboardButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_dashboardView, DashboardButton);
	}

	private void RecommendButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_recommendView, RecommendButton);
	}

	private void ProfilesButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_profilesView, ProfilesButton);
	}

	private void RegistryButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_registryView, RegistryButton);
	}

	private void GamingButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_gamingView, GamingButton);
	}

	private void PrivacyButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_privacyView, PrivacyButton);
	}

	private void CleanupButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_cleanupView, CleanupButton);
	}

	private void AppsButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_appsView, AppsButton);
	}

	private void StartupButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_startupView, StartupButton);
	}

	private void ServicesButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_servicesView, ServicesButton);
	}

	private void ProcessesButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_processesView, ProcessesButton);
	}

	private void NetworkButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_networkView, NetworkButton);
	}

	private void HardwareButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_hardwareView, HardwareButton);
	}

	private void ToolsButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_toolsView, ToolsButton);
	}

	private void ActivityButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_activityView, ActivityButton);
	}

	private void RecoveryButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_recoveryView, RecoveryButton);
	}

	private void AccountButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_accountView, AccountButton);
	}

	private async void AdminButton_Click(object s, RoutedEventArgs e)
	{
		if (_isAdmin)
		{
			Navigate(_adminView, AdminButton);
			await _adminView.RefreshAsync();
		}
	}

	private void SettingsButton_Click(object s, RoutedEventArgs e)
	{
		Navigate(_settingsView, SettingsButton);
	}

	private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (e.ClickCount == 2)
		{
			ToggleMaximize();
		}
		else if (e.LeftButton == MouseButtonState.Pressed)
		{
			DragMove();
		}
	}

	private void Minimize_Click(object s, RoutedEventArgs e)
	{
		WindowState = WindowState.Minimized;
	}

	private void Maximize_Click(object s, RoutedEventArgs e)
	{
		ToggleMaximize();
	}

	private void ToggleMaximize()
	{
		WindowState = ((WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
	}

	private void Close_Click(object s, RoutedEventArgs e)
	{
		Close();
	}
}
