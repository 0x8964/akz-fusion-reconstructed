using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using AkvazyrOptimizer.Services;

namespace AkvazyrOptimizer.Views;

public partial class AccountView : UserControl, IComponentConnector, IStyleConnector
{
	private readonly SupabaseAuthService _auth;

	private readonly AccountCenterService _accountCenter;

	private readonly LanguageService _language;

	private bool _busy;

	private bool _accountCenterBusy;

	private List<AccountDeviceItem> _allDevices = new List<AccountDeviceItem>();

	private bool Ro => _language.CurrentLanguage == "ro";

	public AccountView(SupabaseAuthService auth, LanguageService language)
	{
		InitializeComponent();
		_auth = auth;
		_accountCenter = new AccountCenterService(auth);
		_language = language;
		_language.LanguageChanged += (object? _, EventArgs _) =>
		{
			SafeUi(ApplyLanguage, "LanguageChanged");
		};
		_auth.SessionChanged += (object? _, EventArgs _) =>
		{
			((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
			{
				SafeUi(RefreshState, "SessionChanged.RefreshState");
			}), Array.Empty<object>());
		};
		SafeUi(ApplyLanguage, "Constructor.ApplyLanguage");
		SafeUi(RefreshState, "Constructor.RefreshState");
		Loaded += AccountView_Loaded;
	}

	private async void AccountView_Loaded(object sender, RoutedEventArgs e)
	{
		try
		{
			SafeUi(RefreshState, "Loaded.RefreshState");
			if (_auth.IsLoggedIn)
			{
				await SafeLoadAccountCenterAsync("Loaded");
			}
		}
		catch (Exception ex)
		{
			HandleViewError("Loaded", ex);
		}
	}

	private void ApplyLanguage()
	{
		TitleText.Text = (Ro ? "CONT AKZ" : "AKZ ACCOUNT");
		SubtitleText.Text = (Ro ? "Licențe, sloturi Business și device-uri sincronizate prin contul AKZ." : "Licenses, Business seats and devices synced through your AKZ account.");
		HeaderSyncButton.Content = "SYNC";
		WebAccountButton.Content = (Ro ? "CONT WEB" : "WEB ACCOUNT");
		ShopButton.Content = "SHOP";
		AccountStateTitle.Text = (Ro ? "STARE CONT" : "ACCOUNT STATUS");
		LoginTitle.Text = (Ro ? "AUTENTIFICARE" : "SIGN IN");
		LoginDescription.Text = (Ro ? "Intră în cont sau creează unul nou. Licențele cumpărate online apar automat după confirmarea plății." : "Sign in or create an account. Online purchases appear automatically after payment confirmation.");
		EmailLabel.Text = "EMAIL";
		PasswordLabel.Text = (Ro ? "PAROLA" : "PASSWORD");
		LoginButton.Content = (Ro ? "AUTENTIFICARE" : "SIGN IN");
		RegisterButton.Content = (Ro ? "CREEAZĂ CONT" : "CREATE ACCOUNT");
		LogoutButton.Content = (Ro ? "DECONECTARE" : "SIGN OUT");
		SignedInLabel.Text = (Ro ? "AUTENTIFICAT CA" : "SIGNED IN AS");
		SummaryLicensesLabel.Text = (Ro ? "LICENȚE" : "LICENSES");
		SummaryDevicesLabel.Text = (Ro ? "DEVICE-URI ACTIVE" : "ACTIVE DEVICES");
		SummarySeatsLabel.Text = (Ro ? "SLOTURI FOLOSITE" : "SEATS USED");
		SummaryOrdersLabel.Text = (Ro ? "COMENZI" : "ORDERS");
		LicenseTitle.Text = (Ro ? "LICENȚĂ AKZ" : "AKZ LICENSE");
		LicenseDescription.Text = (Ro ? "Licențele cumpărate online se atașează contului. Pentru Business, autentifică același cont pe fiecare PC; fiecare PC consumă un slot." : "Online purchases attach to the account. For Business, sign in with the same account on each PC; every PC uses one seat.");
		LicenseKeyLabel.Text = (Ro ? "CHEIE MANUALĂ / GIVEAWAY" : "MANUAL / GIVEAWAY KEY");
		ActivateButton.Content = (Ro ? "ACTIVEAZĂ" : "ACTIVATE");
		PlanLabel.Text = "PLAN";
		DevicesLabel.Text = (Ro ? "DISPOZITIVE" : "DEVICES");
		ExpiryLabel.Text = (Ro ? "EXPIRĂ" : "EXPIRES");
		DeviceManagerTitle.Text = "DEVICE MANAGER";
		DeviceManagerDescription.Text = (Ro ? "Redenumește PC-urile cu un nume AKZ. Aliasul se sincronizează în cloud și nu schimbă numele Windows." : "Rename PCs with an AKZ name. The alias syncs to the cloud and does not rename Windows.");
		ClearDeviceSearchButton.Content = (Ro ? "ȘTERGE" : "CLEAR");
		MyLicensesTitle.Text = (Ro ? "LICENȚELE MELE" : "MY LICENSES");
		MyLicensesDescription.Text = (Ro ? "Fiecare licență are propriul număr de sloturi. Business poate avea până la 10.000 de device-uri." : "Each license has its own seat count. Business can have up to 10,000 devices.");
		OrdersTitle.Text = (Ro ? "COMENZI RECENTE" : "RECENT ORDERS");
		StatusTitle.Text = (Ro ? "STARE SERVER / CONT" : "SERVER / ACCOUNT STATUS");
		RefreshState();
	}

	private async void LoginButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		SetButtonsEnabled(enabled: false);
		SetWorking(Ro ? "Autentificare..." : "Signing in...");
		try
		{
			AuthOperationResult authOperationResult = await _auth.SignInAsync(EmailBox.Text, PasswordBox.Password);
			PasswordBox.Clear();
			ShowResult(authOperationResult);
			if (authOperationResult.Success)
			{
				await _auth.ValidateCurrentLicenseAsync();
				RefreshState();
				await SafeLoadAccountCenterAsync("Login");
			}
			else
			{
				RefreshState();
			}
		}
		catch (Exception ex)
		{
			HandleViewError("Login", ex);
		}
		finally
		{
			SetButtonsEnabled(enabled: true);
			_busy = false;
		}
	}

	private async void RegisterButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		SetButtonsEnabled(enabled: false);
		SetWorking(Ro ? "Creare cont..." : "Creating account...");
		try
		{
			AuthOperationResult authOperationResult = await _auth.SignUpAsync(EmailBox.Text, PasswordBox.Password);
			PasswordBox.Clear();
			ShowResult(authOperationResult);
			RefreshState();
			if (authOperationResult.Success && _auth.IsLoggedIn)
			{
				await SafeLoadAccountCenterAsync("Register");
			}
		}
		catch (Exception ex)
		{
			HandleViewError("Register", ex);
		}
		finally
		{
			SetButtonsEnabled(enabled: true);
			_busy = false;
		}
	}

	private async void LogoutButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		SetButtonsEnabled(enabled: false);
		try
		{
			ShowResult(await _auth.SignOutAsync());
			ClearAccountCenter();
			RefreshState();
		}
		catch (Exception ex)
		{
			HandleViewError("Logout", ex);
		}
		finally
		{
			SetButtonsEnabled(enabled: true);
			_busy = false;
		}
	}

	private async void ActivateButton_Click(object sender, RoutedEventArgs e)
	{
		if (_busy)
		{
			return;
		}
		if (!_auth.IsLoggedIn)
		{
			SetStatus(Ro ? "Autentifică-te înainte să activezi o licență." : "Sign in before activating a license.", "YellowBrush");
			return;
		}
		_busy = true;
		SetButtonsEnabled(enabled: false);
		SetWorking(Ro ? "Verific licența pe server..." : "Checking license with server...");
		try
		{
			AuthOperationResult authOperationResult = await _auth.ActivateLicenseAsync(LicenseKeyBox.Text);
			if (authOperationResult.Success)
			{
				LicenseKeyBox.Clear();
			}
			ShowResult(authOperationResult);
			RefreshState();
			if (authOperationResult.Success)
			{
				await SafeLoadAccountCenterAsync("ActivateLicense");
			}
		}
		catch (Exception ex)
		{
			HandleViewError("ActivateLicense", ex);
		}
		finally
		{
			SetButtonsEnabled(enabled: true);
			_busy = false;
		}
	}

	private async void RefreshAccountCenter_Click(object sender, RoutedEventArgs e)
	{
		if (!_auth.IsLoggedIn || _accountCenterBusy || _busy)
		{
			return;
		}
		try
		{
			SetWorking(Ro ? "Sincronizez licența și device-urile..." : "Syncing license and devices...");
			await _auth.ValidateCurrentLicenseAsync();
			RefreshState();
			await SafeLoadAccountCenterAsync("ManualSync");
		}
		catch (Exception ex)
		{
			HandleViewError("ManualSync", ex);
		}
	}

	private void CopyLicenseCode_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			if (sender is Button { Tag: string tag } && !string.IsNullOrWhiteSpace(tag))
			{
				Clipboard.SetText(tag);
				SetStatus(Ro ? "Codul licenței a fost copiat." : "License code copied.", "GreenBrush");
			}
		}
		catch (Exception ex)
		{
			HandleViewError("CopyLicense", ex);
		}
	}

	private async void RenameDevice_Click(object sender, RoutedEventArgs e)
	{
		_ = 1;
		try
		{
			if (!(sender is Button { Tag: var tag }))
			{
				return;
			}
			string id = tag as string;
			if (id == null || string.IsNullOrWhiteSpace(id))
			{
				return;
			}
			AccountDeviceItem accountDeviceItem = _allDevices.FirstOrDefault((AccountDeviceItem x) => x.Id == id);
			if ((object)accountDeviceItem == null)
			{
				return;
			}
			string newName = PromptDeviceName(accountDeviceItem.DeviceName);
			if (string.IsNullOrWhiteSpace(newName))
			{
				return;
			}
			newName = newName.Trim();
			int length = newName.Length;
			if (length < 2 || length > 80)
			{
				SetStatus(Ro ? "Numele trebuie să aibă între 2 și 80 de caractere." : "Name must contain between 2 and 80 characters.", "YellowBrush");
				return;
			}
			SetWorking(Ro ? "Salvez numele pe server..." : "Saving name to server...");
			bool flag = await _accountCenter.RenameDeviceAsync(accountDeviceItem.Id, newName);
			AccountView accountView = this;
			string message;
			if (flag)
			{
				message = (Ro ? ("Device redenumit în „" + newName + "”.") : ("Device renamed to “" + newName + "”."));
			}
			else
			{
				message = (Ro ? "Nu am putut salva numele device-ului." : "Could not save the device name.");
			}
			accountView.SetStatus(message, flag ? "GreenBrush" : "RedBrush");
			if (flag)
			{
				await SafeLoadAccountCenterAsync("RenameDevice");
			}
		}
		catch (Exception ex)
		{
			HandleViewError("RenameDevice", ex);
		}
	}

	private async void RemoveDevice_Click(object sender, RoutedEventArgs e)
	{
		_ = 1;
		try
		{
			if (!(sender is Button { Tag: var tag } button))
			{
				return;
			}
			string id = tag as string;
			if (id != null && !string.IsNullOrWhiteSpace(id))
			{
				AccountDeviceItem accountDeviceItem = _allDevices.FirstOrDefault((AccountDeviceItem x) => x.Id == id);
				if ((object)accountDeviceItem != null && !accountDeviceItem.IsCurrent && AkzDialogService.Show(Ro ? "Elimină device" : "Remove device", Ro ? ("Elimini „" + accountDeviceItem.DeviceName + "” din licență?\n\nSlotul devine disponibil imediat.") : ("Remove “" + accountDeviceItem.DeviceName + "” from the license?\n\nThe seat becomes available immediately."), Ro ? "ELIMINĂ" : "REMOVE", Ro ? "ANULEAZĂ" : "CANCEL", danger: true, Window.GetWindow((DependencyObject)(object)this)) == AkzDialogResult.Primary)
				{
					button.IsEnabled = false;
					bool flag = await _accountCenter.RemoveDeviceAsync(id);
					AccountView accountView = this;
					string message;
					if (flag)
					{
						message = (Ro ? "Device eliminat. Slotul este din nou disponibil." : "Device removed. The seat is available again.");
					}
					else
					{
						message = (Ro ? "Nu am putut elimina device-ul." : "Could not remove device.");
					}
					accountView.SetStatus(message, flag ? "GreenBrush" : "RedBrush");
					await SafeLoadAccountCenterAsync("RemoveDevice");
				}
			}
		}
		catch (Exception ex)
		{
			HandleViewError("RemoveDevice", ex);
		}
	}

	private void DeviceSearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		SafeUi(ApplyDeviceFilter, "DeviceSearch");
	}

	private void ClearDeviceSearch_Click(object sender, RoutedEventArgs e)
	{
		DeviceSearchBox.Clear();
	}

	private void ApplyDeviceFilter()
	{
		string q = DeviceSearchBox.Text?.Trim() ?? "";
		IEnumerable<AccountDeviceItem> source = _allDevices;
		if (!string.IsNullOrWhiteSpace(q))
		{
			source = source.Where((AccountDeviceItem x) => x.DeviceName.Contains(q, StringComparison.OrdinalIgnoreCase) || x.SystemName.Contains(q, StringComparison.OrdinalIgnoreCase) || x.LicenseCode.Contains(q, StringComparison.OrdinalIgnoreCase));
		}
		List<AccountDeviceItem> list = (from x in source
			orderby x.IsCurrent descending, x.LastSeenAt descending
			select x).ToList();
		DevicesItems.ItemsSource = list;
		DeviceManagerCount.Text = (Ro ? $"{list.Count:N0} / {_allDevices.Count:N0} DEVICE-URI" : $"{list.Count:N0} / {_allDevices.Count:N0} DEVICES");
	}

	private void WebAccountButton_Click(object sender, RoutedEventArgs e)
	{
		OpenUrl("https://akvazyr.ro/account.html");
	}

	private void ShopButton_Click(object sender, RoutedEventArgs e)
	{
		OpenUrl("https://akvazyr.ro/#shop");
	}

	private static void OpenUrl(string url)
	{
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}

	private async Task SafeLoadAccountCenterAsync(string source)
	{
		try
		{
			await LoadAccountCenterAsync();
		}
		catch (Exception ex)
		{
			HandleViewError(source, ex);
		}
	}

	private async Task LoadAccountCenterAsync()
	{
		if (_accountCenterBusy || !_auth.IsLoggedIn)
		{
			return;
		}
		_accountCenterBusy = true;
		HeaderSyncButton.IsEnabled = false;
		try
		{
			AccountCenterResult accountCenterResult = await _accountCenter.GetOverviewAsync();
			if (!accountCenterResult.Success || accountCenterResult.Overview == null)
			{
				SetStatus(Ro ? ("Account Center indisponibil: " + accountCenterResult.Error) : ("Account Center unavailable: " + accountCenterResult.Error), "YellowBrush");
				return;
			}
			AccountOverviewSnapshot overview = accountCenterResult.Overview;
			_allDevices = overview.Devices.ToList();
			int value = Enumerable.Count(_allDevices, (AccountDeviceItem x) => !x.RevokedAt.HasValue);
			int value2 = overview.Licenses.Where((AccountLicenseItem x) => string.Equals(x.Status, "active", StringComparison.OrdinalIgnoreCase)).Sum((AccountLicenseItem x) => Math.Max(0, x.MaxDevices));
			SummaryGrid.Visibility = Visibility.Visible;
			LicensesCard.Visibility = Visibility.Visible;
			DevicesCard.Visibility = Visibility.Visible;
			OrdersCard.Visibility = Visibility.Visible;
			SummaryLicenses.Text = overview.Licenses.Count.ToString("N0");
			SummaryDevices.Text = value.ToString("N0");
			SummarySeats.Text = $"{value:N0} / {value2:N0}";
			SummaryOrders.Text = overview.Orders.Count.ToString("N0");
			LicensesItems.ItemsSource = null;
			OrdersItems.ItemsSource = null;
			DevicesItems.ItemsSource = null;
			LicensesItems.ItemsSource = overview.Licenses;
			OrdersItems.ItemsSource = overview.Orders;
			ApplyDeviceFilter();
			SetStatus(Ro ? "Account Center sincronizat cu serverul AKZ." : "Account Center synced with AKZ server.", "GreenBrush");
		}
		finally
		{
			_accountCenterBusy = false;
			HeaderSyncButton.IsEnabled = _auth.IsLoggedIn && !_busy;
		}
	}

	private void ClearAccountCenter()
	{
		SummaryGrid.Visibility = Visibility.Collapsed;
		LicensesCard.Visibility = Visibility.Collapsed;
		DevicesCard.Visibility = Visibility.Collapsed;
		OrdersCard.Visibility = Visibility.Collapsed;
		LicensesItems.ItemsSource = null;
		DevicesItems.ItemsSource = null;
		OrdersItems.ItemsSource = null;
		_allDevices = new List<AccountDeviceItem>();
	}

	private void RefreshState()
	{
		bool isLoggedIn = _auth.IsLoggedIn;
		LoginCard.Visibility = (isLoggedIn ? Visibility.Collapsed : Visibility.Visible);
		LoggedInCard.Visibility = ((!isLoggedIn) ? Visibility.Collapsed : Visibility.Visible);
		LicenseKeyBox.IsEnabled = isLoggedIn;
		ActivateButton.IsEnabled = isLoggedIn && !_busy;
		HeaderSyncButton.IsEnabled = isLoggedIn && !_busy && !_accountCenterBusy;
		if (isLoggedIn)
		{
			AccountBadge.Text = "ONLINE";
			AccountBadge.Foreground = BrushOf("GreenBrush", Brushes.LimeGreen);
			AccountStateText.Text = (Ro ? ("Sesiune activă pentru " + (_auth.Email ?? "contul AKZ") + ".") : ("Active session for " + (_auth.Email ?? "your AKZ account") + "."));
			SignedInEmail.Text = _auth.Email ?? "AKZ User";
			string text = _auth.InstallationId ?? "";
			string text2;
			if (text.Length > 8)
			{
				text2 = text.Substring(0, 8) + "…";
			}
			else
			{
				text2 = (string.IsNullOrWhiteSpace(text) ? "—" : text);
			}
			DeviceText.Text = "Windows: " + _auth.DeviceName + " • Installation ID: " + text2;
		}
		else
		{
			AccountBadge.Text = (Ro ? "NEAUTENTIFICAT" : "SIGNED OUT");
			AccountBadge.Foreground = BrushOf("PurpleSoftBrush", Brushes.MediumPurple);
			AccountStateText.Text = (Ro ? "Nu există o sesiune AKZ activă pe acest utilizator Windows." : "No active AKZ session exists for this Windows user.");
			SignedInEmail.Text = "";
			DeviceText.Text = "";
			ClearAccountCenter();
		}
		AkzLicenseSnapshot license = _auth.License;
		if ((object)license == null)
		{
			LicenseBadge.Text = (Ro ? "NEACTIVAT" : "NO LICENSE");
			LicenseBadge.Foreground = BrushOf("PurpleSoftBrush", Brushes.MediumPurple);
			PlanValue.Text = (Ro ? "BLOCAT" : "LOCKED");
			DevicesValue.Text = "—";
			ExpiryValue.Text = "—";
			return;
		}
		bool flag = license.MaxDevices >= 6;
		string text3 = (string.IsNullOrWhiteSpace(license.Plan) ? "LIFETIME" : license.Plan.ToUpperInvariant());
		LicenseBadge.Text = "ACTIVE";
		LicenseBadge.Foreground = BrushOf("GreenBrush", Brushes.LimeGreen);
		PlanValue.Text = (flag ? $"BUSINESS • {license.MaxDevices:N0} PC" : ("AKZ " + text3));
		DevicesValue.Text = $"{license.ActiveDevices:N0} / {license.MaxDevices:N0}";
		ExpiryValue.Text = ((!license.ExpiresAt.HasValue) ? "LIFETIME" : license.ExpiresAt.Value.LocalDateTime.ToString("dd.MM.yyyy"));
	}

	private string? PromptDeviceName(string currentName)
	{
		string result = null;
		Window window = Window.GetWindow((DependencyObject)(object)this);
		Window dialog = new Window
		{
			Title = (Ro ? "Redenumește device" : "Rename device"),
			Width = 500.0,
			SizeToContent = SizeToContent.Height,
			WindowStartupLocation = ((window == null) ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner),
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			Background = Brushes.Transparent,
			AllowsTransparency = true,
			ShowInTaskbar = false,
			Owner = window
		};
		Border border = new Border
		{
			Background = new SolidColorBrush(Color.FromRgb(8, 7, 13)),
			BorderBrush = new SolidColorBrush(Color.FromRgb(92, 45, 145)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0),
			Padding = new Thickness(24.0)
		};
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(new TextBlock
		{
			Text = (Ro ? "REDENUMIRE DEVICE" : "RENAME DEVICE"),
			Foreground = new SolidColorBrush(Color.FromRgb(192, 132, 252)),
			FontSize = 11.0,
			FontWeight = FontWeights.Bold
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = (Ro ? "Alege un nume ușor de recunoscut." : "Choose an easy-to-recognize name."),
			Foreground = Brushes.White,
			FontSize = 20.0,
			FontWeight = FontWeights.Bold,
			Margin = new Thickness(0.0, 6.0, 0.0, 4.0)
		});
		stackPanel.Children.Add(new TextBlock
		{
			Text = (Ro ? "Exemple: RECEPȚIE-01, PC-GAMING, LAPTOP-MANAGER. Numele se sincronizează în cont și nu schimbă numele Windows." : "Examples: RECEPTION-01, GAMING-PC, MANAGER-LAPTOP. The name syncs to your account and does not rename Windows."),
			Foreground = new SolidColorBrush(Color.FromRgb(190, 181, 205)),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 16.0)
		});
		TextBox input = new TextBox
		{
			Text = currentName,
			Height = 42.0,
			MaxLength = 80
		};
		if (TryFindResource("InputBox") is Style style)
		{
			input.Style = style;
		}
		stackPanel.Children.Add(input);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 18.0, 0.0, 0.0)
		};
		Button button = new Button
		{
			Content = (Ro ? "ANULEAZĂ" : "CANCEL"),
			MinWidth = 110.0,
			Height = 38.0
		};
		Button button2 = new Button
		{
			Content = (Ro ? "SALVEAZĂ" : "SAVE"),
			MinWidth = 110.0,
			Height = 38.0,
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		};
		if (TryFindResource("SecondaryButton") is Style style2)
		{
			button.Style = style2;
		}
		if (TryFindResource("PrimaryButton") is Style style3)
		{
			button2.Style = style3;
		}
		button.Click += (object _, RoutedEventArgs _) =>
		{
			dialog.Close();
		};
		button2.Click += (object _, RoutedEventArgs _) =>
		{
			string text = input.Text.Trim();
			int length = text.Length;
			if (length >= 2 && length <= 80)
			{
				result = text;
				dialog.DialogResult = true;
			}
		};
		stackPanel2.Children.Add(button);
		stackPanel2.Children.Add(button2);
		stackPanel.Children.Add(stackPanel2);
		border.Child = stackPanel;
		dialog.Content = border;
		dialog.Loaded += (object _, RoutedEventArgs _) =>
		{
			input.Focus();
			input.SelectAll();
		};
		dialog.ShowDialog();
		return result;
	}

	private void ShowResult(AuthOperationResult result)
	{
		SetStatus(result.Code switch
		{
			"SIGNED_IN" => Ro ? "Autentificare reușită." : "Signed in successfully.", 
			"SIGNED_OUT" => Ro ? "Te-ai deconectat din contul AKZ." : "Signed out.", 
			"EMAIL_CONFIRMATION_REQUIRED" => Ro ? "Cont creat. Verifică emailul și confirmă contul." : "Account created. Confirm your email.", 
			"SIGNED_UP" => Ro ? "Cont creat și autentificat." : "Account created and signed in.", 
			"LICENSE_ACTIVE" => Ro ? "Licența AKZ a fost activată pe acest PC." : "AKZ license activated on this PC.", 
			"LICENSE_VERIFIED" => Ro ? "Licența AKZ a fost reverificată." : "AKZ license verified.", 
			"OFFLINE_GRACE" => Ro ? "Server indisponibil. Perioada offline este activă." : "Server unavailable. Offline grace active.", 
			"LICENSE_SERVER_OFFLINE" => Ro ? "Nu pot verifica licența și perioada offline a expirat." : "License verification failed and offline grace expired.", 
			"DEVICE_REVOKED" => Ro ? "Activarea acestui PC a fost revocată." : "This PC activation was revoked.", 
			"LICENSE_NOT_FOUND" => Ro ? "Cheia nu există." : "License key not found.", 
			"LICENSE_REVOKED" => Ro ? "Licența a fost revocată." : "License revoked.", 
			"LICENSE_SUSPENDED" => Ro ? "Licența este suspendată." : "License suspended.", 
			"LICENSE_EXPIRED" => Ro ? "Licența a expirat." : "License expired.", 
			"LICENSE_ALREADY_CLAIMED" => Ro ? "Cheia este deja legată de alt cont." : "Key already linked to another account.", 
			"DEVICE_LIMIT_REACHED" => Ro ? "Ai atins limita de dispozitive." : "Device limit reached.", 
			"SESSION_EXPIRED" => Ro ? "Sesiunea a expirat." : "Session expired.", 
			"INVALID_LICENSE_KEY" => Ro ? "Introdu o cheie AKZ validă." : "Enter a valid AKZ key.", 
			"WEAK_PASSWORD" => Ro ? "Parola trebuie să aibă minimum 8 caractere." : "Password must contain at least 8 characters.", 
			"INVALID_EMAIL" => Ro ? "Adresa de email nu este validă." : "Invalid email address.", 
			_ => result.Message, 
		}, result.Success ? "GreenBrush" : "RedBrush");
	}

	private void SetWorking(string message)
	{
		SetStatus(message, "PurpleSoftBrush");
	}

	private void SetStatus(string message, string resourceKey)
	{
		StatusText.Text = message;
		StatusText.Foreground = BrushOf(resourceKey, Brushes.White);
	}

	private Brush BrushOf(string key, Brush fallback)
	{
		return (TryFindResource(key) as Brush) ?? fallback;
	}

	private void SetButtonsEnabled(bool enabled)
	{
		LoginButton.IsEnabled = enabled;
		RegisterButton.IsEnabled = enabled;
		LogoutButton.IsEnabled = enabled;
		ActivateButton.IsEnabled = enabled && _auth.IsLoggedIn;
		HeaderSyncButton.IsEnabled = enabled && _auth.IsLoggedIn && !_accountCenterBusy;
	}

	private void SafeUi(Action action, string source)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			HandleViewError(source, ex);
		}
	}

	private void HandleViewError(string source, Exception ex)
	{
		AppDiagnostics.Log("AccountView." + source + " failed", ex);
		try
		{
			SetStatus(Ro ? "Account Center a întâmpinat o eroare, dar AKZ rămâne deschis. Apasă SYNC pentru a reîncerca." : "Account Center hit an error, but AKZ remains open. Press SYNC to retry.", "YellowBrush");
		}
		catch
		{
		}
	}
}
