using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using AkvazyrOptimizer.Models;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class AdminView : UserControl, IComponentConnector
{
	private const int MaxSupportedDevices = 10000;

	private readonly AkzAdminService _admin;

	private readonly LanguageService _language;

	private bool _busy;

	private string? _selectedLicenseId;

	private string? _selectedLicenseLabel;

	private bool Ro => _language.CurrentLanguage == "ro";

	public AdminView(AkzAdminService admin, LanguageService language)
	{
		InitializeComponent();
		_admin = admin;
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			ApplyLanguage();
		};
		ApplyLanguage();
	}

	public async Task RefreshAsync()
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		SetBusy(busy: true);
		SetStatus(Ro ? "Verific accesul de administrator..." : "Checking administrator access...", "PurpleSoftBrush");
		try
		{
			AdminResult<string> adminResult = await _admin.CheckAdminAsync();
			if (!adminResult.Success)
			{
				AdminBadge.Text = "DENIED";
				AdminBadge.Foreground = (Brush)FindResource("RedBrush");
				SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
				LicensesPanel.Children.Clear();
			}
			else
			{
				AdminBadge.Text = "ADMIN • " + adminResult.Data?.ToUpperInvariant();
				AdminBadge.Foreground = (Brush)FindResource("GreenBrush");
				await LoadLicensesCoreAsync();
			}
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private void ApplyLanguage()
	{
		PageTitle.Text = "AKZ ADMIN";
		PageDescription.Text = (Ro ? "Panou privat Akvazyr Systems. Genereaza licente, schimba statusul si gestioneaza activarile dispozitivelor. Toate comenzile sunt verificate server-side." : "Private Akvazyr Systems panel. Generate licenses, change status and manage device activations. Every command is verified server-side.");
		GeneratorTitle.Text = (Ro ? "GENEREAZA LICENTA" : "GENERATE LICENSE");
		GeneratorDescription.Text = (Ro ? "Cheia completa este afisata o singura data. In baza de date ramane doar hash-ul si ultimele 4 caractere." : "The full key is shown once. The database stores only its hash and final 4 characters.");
		MaxDevicesLabel.Text = (Ro ? "MAX. DISPOZITIVE" : "MAX DEVICES");
		ExpiryDaysLabel.Text = (Ro ? "EXPIRARE (ZILE)" : "EXPIRY (DAYS)");
		NotesLabel.Text = (Ro ? "NOTITE" : "NOTES");
		GenerateButton.Content = (Ro ? "GENEREAZA CHEIE" : "GENERATE KEY");
		GeneratorHint.Text = (Ro ? $"Lasa expirarea goala = Lifetime • 1-{10000} dispozitive" : $"Leave expiry blank = Lifetime • 1-{10000} devices");
		GeneratedKeyTitle.Text = (Ro ? "CHEIE NOUA GENERATA" : "NEW LICENSE KEY");
		GeneratedKeyWarning.Text = (Ro ? "Copiaza cheia acum. AKZ nu o poate recupera ulterior din baza de date." : "Copy the key now. AKZ cannot recover the full key from the database later.");
		CopyKeyButton.Content = (Ro ? "COPIAZA" : "COPY");
		LicensesTitle.Text = (Ro ? "LICENTE" : "LICENSES");
		LicensesDescription.Text = (Ro ? "Cele mai recente licente AKZ Fusion." : "Latest AKZ Fusion licenses.");
		RefreshButton.Content = (Ro ? "REINCARCA" : "REFRESH");
		DevicesTitle.Text = (Ro ? "DISPOZITIVE LICENTA" : "LICENSE DEVICES");
		ResetAllDevicesButton.Content = (Ro ? "RESET TOATE" : "RESET ALL");
		StatusTitle.Text = (Ro ? "STATUS ADMIN" : "ADMIN STATUS");
		if (string.IsNullOrWhiteSpace(StatusText.Text))
		{
			StatusText.Text = (Ro ? "Pregatit." : "Ready.");
		}
	}

	private async void GenerateButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy)
		{
			return;
		}
		if (!int.TryParse(MaxDevicesBox.Text.Trim(), out var result) || result < 1 || result > 10000)
		{
			SetStatus(Ro ? $"Max. dispozitive trebuie sa fie intre 1 si {10000}." : $"Max devices must be between 1 and {10000}.", "RedBrush");
			return;
		}
		int? expiryDays = null;
		if (!string.IsNullOrWhiteSpace(ExpiryDaysBox.Text))
		{
			if (!int.TryParse(ExpiryDaysBox.Text.Trim(), out var result2) || result2 < 1 || result2 > 3650)
			{
				SetStatus(Ro ? "Expirarea trebuie sa fie intre 1 si 3650 zile sau lasata goala pentru Lifetime." : "Expiry must be 1-3650 days or left blank for Lifetime.", "RedBrush");
				return;
			}
			expiryDays = result2;
		}
		_busy = true;
		SetBusy(busy: true);
		SetStatus(Ro ? "Generez licenta pe server..." : "Generating license on server...", "PurpleSoftBrush");
		try
		{
			AdminResult<GeneratedLicense> adminResult = await _admin.GenerateLicenseAsync(result, expiryDays, NotesBox.Text);
			if (!adminResult.Success || (object)adminResult.Data == null)
			{
				SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
				return;
			}
			GeneratedKeyBox.Text = adminResult.Data.Key;
			GeneratedKeyCard.Visibility = Visibility.Visible;
			SetStatus(Ro ? ("Licenta ..." + adminResult.Data.License.Last4 + " a fost generata.") : ("License ..." + adminResult.Data.License.Last4 + " generated."), "GreenBrush");
			await LoadLicensesCoreAsync();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private void CopyKeyButton_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(GeneratedKeyBox.Text))
		{
			return;
		}
		try
		{
			Clipboard.SetText(GeneratedKeyBox.Text);
			SetStatus(Ro ? "Cheia a fost copiata." : "License key copied.", "GreenBrush");
		}
		catch
		{
			SetStatus(Ro ? "Nu am putut copia cheia in clipboard." : "Could not copy the key to clipboard.", "RedBrush");
		}
	}

	private async void RefreshButton_Click(object sender, RoutedEventArgs e)
	{
		await RefreshAsync();
	}

	private async Task LoadLicensesCoreAsync()
	{
		AdminResult<IReadOnlyList<AdminLicenseItem>> adminResult = await _admin.ListLicensesAsync();
		LicensesPanel.Children.Clear();
		if (!adminResult.Success || adminResult.Data == null)
		{
			SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
			return;
		}
		if (adminResult.Data.Count == 0)
		{
			LicensesPanel.Children.Add(new TextBlock
			{
				Text = (Ro ? "Nu exista licente generate." : "No licenses generated yet."),
				Foreground = (Brush)FindResource("MutedBrush"),
				Margin = new Thickness(2.0, 4.0, 0.0, 4.0)
			});
		}
		else
		{
			foreach (AdminLicenseItem datum in adminResult.Data)
			{
				LicensesPanel.Children.Add(BuildLicenseCard(datum));
			}
		}
		SetStatus(Ro ? $"{adminResult.Data.Count} licente incarcate." : $"{adminResult.Data.Count} licenses loaded.", "GreenBrush");
	}

	private Border BuildLicenseCard(AdminLicenseItem item)
	{
		Border border = new Border
		{
			Background = new SolidColorBrush(Color.FromRgb(8, 7, 13)),
			BorderBrush = new SolidColorBrush(Color.FromRgb(43, 27, 71)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(13.0),
			Padding = new Thickness(14.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
		StackPanel stackPanel = new StackPanel();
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
		StackPanel stackPanel2 = new StackPanel();
		string text;
		if (string.IsNullOrWhiteSpace(item.Email))
		{
			text = (Ro ? "Neatribuita" : "Unclaimed");
		}
		else
		{
			text = item.Email;
		}
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "AKZ ••••-" + item.Last4 + "   •   " + text,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = Brushes.White
		});
		string value = (item.ExpiresAt.HasValue ? item.ExpiresAt.Value.ToLocalTime().ToString("dd.MM.yyyy") : "Lifetime");
		stackPanel2.Children.Add(new TextBlock
		{
			Text = $"{item.Status.ToUpperInvariant()}   •   {item.ActiveDevices}/{item.MaxDevices} {(Ro ? "dispozitive" : "devices")}   •   {value}   •   {item.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}",
			Foreground = (Brush)FindResource("MutedBrush"),
			Margin = new Thickness(0.0, 5.0, 0.0, 0.0),
			FontSize = 11.0
		});
		if (!string.IsNullOrWhiteSpace(item.Notes))
		{
			stackPanel2.Children.Add(new TextBlock
			{
				Text = item.Notes,
				Foreground = (Brush)FindResource("PurpleSoftBrush"),
				Margin = new Thickness(0.0, 5.0, 0.0, 0.0),
				FontSize = 11.0,
				TextWrapping = TextWrapping.Wrap
			});
		}
		grid.Children.Add(stackPanel2);
		TextBlock element = new TextBlock
		{
			Text = item.Status.ToUpperInvariant(),
			FontSize = 10.0,
			FontWeight = FontWeights.Bold,
			Foreground = (Brush)FindResource(item.Status.Equals("active", StringComparison.OrdinalIgnoreCase) ? "GreenBrush" : (item.Status.Equals("suspended", StringComparison.OrdinalIgnoreCase) ? "YellowBrush" : "RedBrush"))
		};
		Grid.SetColumn(element, 1);
		grid.Children.Add(element);
		stackPanel.Children.Add(grid);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		wrapPanel.Children.Add(ActionButton(Ro ? "DISPOZITIVE" : "DEVICES", "SecondaryButton", async () =>
		{
			await ShowDevicesAsync(item);
		}));
		if (item.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
		{
			wrapPanel.Children.Add(ActionButton(Ro ? "SUSPENDA" : "SUSPEND", "SecondaryButton", async () =>
			{
				await SetLicenseStatusAsync(item, "suspended");
			}));
		}
		else
		{
			wrapPanel.Children.Add(ActionButton(Ro ? "ACTIVEAZA" : "ACTIVATE", "PrimaryButton", async () =>
			{
				await SetLicenseStatusAsync(item, "active");
			}));
		}
		if (!item.Status.Equals("revoked", StringComparison.OrdinalIgnoreCase))
		{
			wrapPanel.Children.Add(ActionButton(Ro ? "REVOCA" : "REVOKE", "DangerButton", async () =>
			{
				await SetLicenseStatusAsync(item, "revoked");
			}));
		}
		TextBox limitBox = new TextBox
		{
			Style = (Style)FindResource("InputBox"),
			Width = 78.0,
			Height = 34.0,
			Text = item.MaxDevices.ToString(),
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
			VerticalContentAlignment = VerticalAlignment.Center
		};
		wrapPanel.Children.Add(limitBox);
		wrapPanel.Children.Add(ActionButton(Ro ? "SALVEAZA LIMITA" : "SAVE LIMIT", "SecondaryButton", async () =>
		{
			if (!int.TryParse(limitBox.Text.Trim(), out var result) || result < 1 || result > 10000)
			{
				SetStatus(Ro ? $"Limita trebuie sa fie 1-{10000}." : $"Device limit must be 1-{10000}.", "RedBrush");
			}
			else
			{
				await UpdateLimitAsync(item, result);
			}
		}));
		stackPanel.Children.Add(wrapPanel);
		border.Child = stackPanel;
		return border;
	}

	private Button ActionButton(string text, string styleKey, Func<Task> action)
	{
		Button button = new Button();
		button.Content = text;
		button.Style = (Style)FindResource(styleKey);
		button.Height = 34.0;
		button.MinWidth = 105.0;
		button.Margin = new Thickness(0.0, 0.0, 8.0, 8.0);
		button.Padding = new Thickness(12.0, 0.0, 12.0, 0.0);
		button.Click += async (object _, RoutedEventArgs _) =>
		{
			if (!_busy)
			{
				await action();
			}
		};
		return button;
	}

	private async Task SetLicenseStatusAsync(AdminLicenseItem item, string status)
	{
		_busy = true;
		SetBusy(busy: true);
		try
		{
			AdminResult<bool> adminResult = await _admin.SetStatusAsync(item.Id, status);
			if (!adminResult.Success)
			{
				SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
				return;
			}
			SetStatus(Ro ? $"Licenta ...{item.Last4}: {status}." : $"License ...{item.Last4}: {status}.", "GreenBrush");
			await LoadLicensesCoreAsync();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private async Task UpdateLimitAsync(AdminLicenseItem item, int maxDevices)
	{
		_busy = true;
		SetBusy(busy: true);
		try
		{
			AdminResult<bool> adminResult = await _admin.UpdateDeviceLimitAsync(item.Id, maxDevices);
			if (!adminResult.Success)
			{
				SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
				return;
			}
			SetStatus(Ro ? "Limita de dispozitive a fost actualizata." : "Device limit updated.", "GreenBrush");
			await LoadLicensesCoreAsync();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private async Task ShowDevicesAsync(AdminLicenseItem item)
	{
		_busy = true;
		SetBusy(busy: true);
		try
		{
			_selectedLicenseId = item.Id;
			_selectedLicenseLabel = "AKZ ••••-" + item.Last4;
			SelectedLicenseText.Text = _selectedLicenseLabel;
			DevicesCard.Visibility = Visibility.Visible;
			await LoadDevicesCoreAsync();
			DevicesCard.BringIntoView();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private async Task LoadDevicesCoreAsync()
	{
		if (string.IsNullOrWhiteSpace(_selectedLicenseId))
		{
			return;
		}
		AdminResult<IReadOnlyList<AdminDeviceItem>> adminResult = await _admin.ListDevicesAsync(_selectedLicenseId);
		DevicesPanel.Children.Clear();
		if (!adminResult.Success || adminResult.Data == null)
		{
			SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
			return;
		}
		if (adminResult.Data.Count == 0)
		{
			DevicesPanel.Children.Add(new TextBlock
			{
				Text = (Ro ? "Licenta nu are dispozitive activate." : "This license has no activated devices."),
				Foreground = (Brush)FindResource("MutedBrush")
			});
			return;
		}
		foreach (AdminDeviceItem datum in adminResult.Data)
		{
			DevicesPanel.Children.Add(BuildDeviceRow(datum));
		}
	}

	private Border BuildDeviceRow(AdminDeviceItem device)
	{
		Border border = new Border
		{
			Background = new SolidColorBrush(Color.FromRgb(8, 7, 13)),
			BorderBrush = new SolidColorBrush(Color.FromRgb(43, 27, 71)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(11.0),
			Padding = new Thickness(12.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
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
					Text = device.DeviceName,
					FontWeight = FontWeights.SemiBold,
					Foreground = Brushes.White
				},
				(UIElement)new TextBlock
				{
					Text = $"{(Ro ? "Activat" : "Activated")}: {device.ActivatedAt.ToLocalTime():dd.MM.yyyy HH:mm}   •   {(Ro ? "Ultima verificare" : "Last seen")}: {device.LastSeenAt.ToLocalTime():dd.MM.yyyy HH:mm}",
					Foreground = (Brush)FindResource("MutedBrush"),
					FontSize = 11.0,
					Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
				}
			}
		};
		grid.Children.Add(element);
		AdminView adminView = this;
		string text;
		if (device.RevokedAt.HasValue)
		{
			text = (Ro ? "REACTIVEAZA" : "RESTORE");
		}
		else
		{
			text = (Ro ? "REVOCA DEVICE" : "REVOKE DEVICE");
		}
		Button button = adminView.ActionButton(text, device.RevokedAt.HasValue ? "SecondaryButton" : "DangerButton", async () =>
		{
			await ToggleDeviceAsync(device);
		});
		button.Margin = new Thickness(12.0, 0.0, 0.0, 0.0);
		Grid.SetColumn(button, 1);
		grid.Children.Add(button);
		border.Child = grid;
		return border;
	}

	private async Task ToggleDeviceAsync(AdminDeviceItem device)
	{
		_busy = true;
		SetBusy(busy: true);
		try
		{
			AdminResult<bool> adminResult = ((!device.RevokedAt.HasValue) ? (await _admin.RevokeDeviceAsync(device.Id)) : (await _admin.RestoreDeviceAsync(device.Id)));
			AdminResult<bool> adminResult2 = adminResult;
			if (!adminResult2.Success)
			{
				SetStatus(MapError(adminResult2.Code, adminResult2.Message), "RedBrush");
				return;
			}
			SetStatus(Ro ? "Statusul dispozitivului a fost actualizat." : "Device status updated.", "GreenBrush");
			await LoadDevicesCoreAsync();
			await LoadLicensesCoreAsync();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private async void ResetAllDevicesButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy || string.IsNullOrWhiteSpace(_selectedLicenseId) || MessageBox.Show(Ro ? "Stergi toate activarile acestei licente? Clientul va trebui sa activeze din nou cheia." : "Reset all activations for this license? The customer will need to activate the key again.", "AKZ Admin", MessageBoxButton.YesNo, MessageBoxImage.Exclamation) != MessageBoxResult.Yes)
		{
			return;
		}
		_busy = true;
		SetBusy(busy: true);
		try
		{
			AdminResult<bool> adminResult = await _admin.ResetDevicesAsync(_selectedLicenseId);
			if (!adminResult.Success)
			{
				SetStatus(MapError(adminResult.Code, adminResult.Message), "RedBrush");
				return;
			}
			SetStatus(Ro ? "Toate activarile au fost resetate." : "All device activations reset.", "GreenBrush");
			await LoadDevicesCoreAsync();
			await LoadLicensesCoreAsync();
		}
		finally
		{
			_busy = false;
			SetBusy(busy: false);
		}
	}

	private void SetBusy(bool busy)
	{
		GenerateButton.IsEnabled = !busy;
		RefreshButton.IsEnabled = !busy;
		ResetAllDevicesButton.IsEnabled = !busy;
	}

	private void SetStatus(string text, string brushKey)
	{
		StatusText.Text = text;
		StatusText.Foreground = (Brush)FindResource(brushKey);
	}

	private string MapError(string code, string fallback)
	{
		return code switch
		{
			"ADMIN_REQUIRED" => Ro ? "Contul curent nu are drepturi AKZ Admin." : "The current account does not have AKZ Admin rights.", 
			"SESSION_EXPIRED" => Ro ? "Sesiunea a expirat. Autentifica-te din nou." : "Session expired. Sign in again.", 
			"INVALID_DEVICE_LIMIT" => Ro ? "Limita de dispozitive nu este valida." : "Invalid device limit.", 
			"INVALID_EXPIRY" => Ro ? "Perioada de expirare nu este valida." : "Invalid expiry period.", 
			"GENERATE_FAILED" => Ro ? "Serverul nu a putut genera licenta." : "Server could not generate the license.", 
			"ADMIN_OFFLINE" => Ro ? "Serverul AKZ Admin nu este disponibil." : "AKZ Admin server is unavailable.", 
			"ADMIN_TIMEOUT" => Ro ? "Serverul AKZ Admin nu a raspuns la timp." : "AKZ Admin server timed out.", 
			_ => string.IsNullOrWhiteSpace(fallback) ? code : fallback, 
		};
	}
}
