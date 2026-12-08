using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AkvazyrOptimizer.Services;

public sealed class SupabaseAuthService
{
	private sealed class LocalSessionStore
	{
		public string? AccessToken { get; set; }

		public string? RefreshToken { get; set; }

		public DateTimeOffset ExpiresAtUtc { get; set; }

		public string? UserId { get; set; }

		public string? Email { get; set; }

		public AkzLicenseSnapshot? License { get; set; }
	}

	private sealed class AuthSessionEnvelope
	{
		[JsonPropertyName("access_token")]
		public string? AccessToken { get; set; }

		[JsonPropertyName("refresh_token")]
		public string? RefreshToken { get; set; }

		[JsonPropertyName("expires_in")]
		public int ExpiresIn { get; set; }

		[JsonPropertyName("user")]
		public AuthUserEnvelope? User { get; set; }
	}

	private sealed class AuthUserEnvelope
	{
		[JsonPropertyName("id")]
		public string? Id { get; set; }

		[JsonPropertyName("email")]
		public string? Email { get; set; }
	}

	private sealed class LicenseActivationEnvelope
	{
		[JsonPropertyName("ok")]
		public bool Ok { get; set; }

		[JsonPropertyName("license")]
		public LicenseEnvelope? License { get; set; }
	}

	private sealed class LicenseEnvelope
	{
		[JsonPropertyName("plan")]
		public string? Plan { get; set; }

		[JsonPropertyName("status")]
		public string? Status { get; set; }

		[JsonPropertyName("expiresAt")]
		public DateTimeOffset? ExpiresAt { get; set; }

		[JsonPropertyName("maxDevices")]
		public int MaxDevices { get; set; }

		[JsonPropertyName("activeDevices")]
		public int ActiveDevices { get; set; }
	}

	public const string ProjectUrl = "https://baoizcarbrteytzlllxg.supabase.co";

	public const string PublishableKey = "sb_publishable_-yuyc9GIZoRpJY4FP3muUQ_sEY-sU01";

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	private readonly string _sessionFile;

	private readonly string _installationFile;

	private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = true
	};

	private string? _accessToken;

	private string? _refreshToken;

	private DateTimeOffset _expiresAtUtc;

	private string? _userId;

	private string? _email;

	public string InstallationId { get; }

	public string DeviceName => Environment.MachineName;

	public bool IsLoggedIn
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_refreshToken))
			{
				return !string.IsNullOrWhiteSpace(_userId);
			}
			return false;
		}
	}

	public string? Email => _email;

	public string? UserId => _userId;

	public AkzLicenseSnapshot? License { get; private set; }

	public bool HasActiveLicense
	{
		get
		{
			if ((object)License != null && License.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
			{
				if (License.ExpiresAt.HasValue)
				{
					return License.ExpiresAt.Value > DateTimeOffset.UtcNow;
				}
				return true;
			}
			return false;
		}
	}

	public bool HasLicenseAccess
	{
		get
		{
			if (HasActiveLicense)
			{
				return License.VerifiedAt >= DateTimeOffset.UtcNow.AddHours(-72.0);
			}
			return false;
		}
	}

	public event EventHandler? SessionChanged;

	public SupabaseAuthService()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkvazyrOptimizer");
		Directory.CreateDirectory(text);
		_sessionFile = Path.Combine(text, "auth.dat");
		_installationFile = Path.Combine(text, "installation.id");
		InstallationId = LoadOrCreateInstallationId();
		LoadSession();
	}

	public async Task<AuthOperationResult> SignUpAsync(string email, string password)
	{
		email = NormalizeEmail(email);
		if (!IsValidEmail(email))
		{
			return new AuthOperationResult(Success: false, "INVALID_EMAIL", "Invalid email address.");
		}
		if (password.Length < 8)
		{
			return new AuthOperationResult(Success: false, "WEAK_PASSWORD", "Password must contain at least 8 characters.");
		}
		using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/auth/v1/signup");
		request.Content = JsonContent(new { email, password });
		using HttpResponseMessage response = await Http.SendAsync(request);
		string text = await response.Content.ReadAsStringAsync();
		if (!response.IsSuccessStatusCode)
		{
			return ParseError(response, text);
		}
		AuthSessionEnvelope authSessionEnvelope = Deserialize<AuthSessionEnvelope>(text);
		if (authSessionEnvelope?.AccessToken != null && authSessionEnvelope.RefreshToken != null && authSessionEnvelope.User != null)
		{
			SetSession(authSessionEnvelope);
			return new AuthOperationResult(Success: true, "SIGNED_UP", "Account created and signed in.");
		}
		if ((await SignInAsync(email, password)).Success)
		{
			return new AuthOperationResult(Success: true, "SIGNED_UP", "Account created and signed in.");
		}
		return new AuthOperationResult(Success: true, "EMAIL_CONFIRMATION_REQUIRED", "Account created. Confirm your email, then sign in.", RequiresEmailConfirmation: true);
	}

	public async Task<AuthOperationResult> SignInAsync(string email, string password)
	{
		email = NormalizeEmail(email);
		if (!IsValidEmail(email) || string.IsNullOrWhiteSpace(password))
		{
			return new AuthOperationResult(Success: false, "INVALID_CREDENTIALS", "Enter a valid email and password.");
		}
		using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/auth/v1/token?grant_type=password");
		request.Content = JsonContent(new { email, password });
		using HttpResponseMessage response = await Http.SendAsync(request);
		string text = await response.Content.ReadAsStringAsync();
		if (!response.IsSuccessStatusCode)
		{
			return ParseError(response, text);
		}
		AuthSessionEnvelope authSessionEnvelope = Deserialize<AuthSessionEnvelope>(text);
		if (authSessionEnvelope?.AccessToken == null || authSessionEnvelope.RefreshToken == null || authSessionEnvelope.User == null)
		{
			return new AuthOperationResult(Success: false, "INVALID_RESPONSE", "Supabase returned an incomplete login response.");
		}
		SetSession(authSessionEnvelope);
		return new AuthOperationResult(Success: true, "SIGNED_IN", "Signed in successfully.");
	}

	public async Task<AuthOperationResult> RestoreSessionAsync()
	{
		if (!IsLoggedIn)
		{
			return new AuthOperationResult(Success: false, "NO_SESSION", "No saved session.");
		}
		if (!(await EnsureAccessTokenAsync()))
		{
			return new AuthOperationResult(Success: false, "SESSION_EXPIRED", "Saved session expired. Please sign in again.");
		}
		return new AuthOperationResult(Success: true, "SESSION_RESTORED", "Session restored.");
	}

	public async Task<AuthOperationResult> ValidateCurrentLicenseAsync(bool retryUnauthorized = true)
	{
		if (!IsLoggedIn)
		{
			License = null;
			return new AuthOperationResult(Success: false, "NO_SESSION", "No saved session.");
		}
		if (!(await EnsureAccessTokenAsync()))
		{
			return new AuthOperationResult(Success: false, "SESSION_EXPIRED", "Saved session expired. Please sign in again.");
		}
		try
		{
			using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/functions/v1/license-status");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
			request.Content = JsonContent(new
			{
				installationId = InstallationId,
				deviceName = DeviceName
			});
			using HttpResponseMessage response = await Http.SendAsync(request);
			string text = await response.Content.ReadAsStringAsync();
			if (!response.IsSuccessStatusCode)
			{
				AuthOperationResult authOperationResult = ParseError(response, text);
				bool flag;
				if (response.StatusCode == HttpStatusCode.Unauthorized)
				{
					flag = retryUnauthorized;
					if (flag)
					{
						flag = await RefreshAccessTokenAsync();
					}
					if (flag)
					{
						return await ValidateCurrentLicenseAsync(retryUnauthorized: false);
					}
					return new AuthOperationResult(Success: false, "SESSION_EXPIRED", "Your session expired. Sign in again.");
				}
				switch (authOperationResult.Code)
				{
				case "LICENSE_NOT_FOUND":
				case "LICENSE_REVOKED":
				case "LICENSE_SUSPENDED":
				case "LICENSE_EXPIRED":
				case "DEVICE_REVOKED":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					License = null;
					SaveSession();
					SessionChanged?.Invoke(this, EventArgs.Empty);
				}
				return authOperationResult;
			}
			LicenseActivationEnvelope licenseActivationEnvelope = Deserialize<LicenseActivationEnvelope>(text);
			if (licenseActivationEnvelope == null || !licenseActivationEnvelope.Ok || licenseActivationEnvelope.License == null)
			{
				return new AuthOperationResult(Success: false, "INVALID_RESPONSE", "License server returned an incomplete response.");
			}
			License = new AkzLicenseSnapshot(licenseActivationEnvelope.License.Plan ?? "pro", licenseActivationEnvelope.License.Status ?? "active", licenseActivationEnvelope.License.MaxDevices, licenseActivationEnvelope.License.ActiveDevices, licenseActivationEnvelope.License.ExpiresAt, DateTimeOffset.UtcNow);
			SaveSession();
			SessionChanged?.Invoke(this, EventArgs.Empty);
			return new AuthOperationResult(Success: true, "LICENSE_VERIFIED", "License verified.");
		}
		catch (HttpRequestException)
		{
			return HasLicenseAccess ? new AuthOperationResult(Success: true, "OFFLINE_GRACE", "License server unavailable. Offline grace period active.") : new AuthOperationResult(Success: false, "LICENSE_SERVER_OFFLINE", "License server is unavailable and the offline grace period has expired.");
		}
		catch (TaskCanceledException)
		{
			return HasLicenseAccess ? new AuthOperationResult(Success: true, "OFFLINE_GRACE", "License server timeout. Offline grace period active.") : new AuthOperationResult(Success: false, "LICENSE_SERVER_OFFLINE", "License server timed out and the offline grace period has expired.");
		}
		catch (Exception ex3)
		{
			AppDiagnostics.Log("ValidateCurrentLicenseAsync failed", ex3);
			return HasLicenseAccess ? new AuthOperationResult(Success: true, "OFFLINE_GRACE", "License verification failed unexpectedly. Offline grace period active.") : new AuthOperationResult(Success: false, "LICENSE_CHECK_FAILED", "License verification failed. Open AKZ Account and try again.");
		}
	}

	public async Task<AuthOperationResult> SignOutAsync()
	{
		try
		{
			if (!string.IsNullOrWhiteSpace(_accessToken))
			{
				using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/auth/v1/logout");
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
				using (await Http.SendAsync(request))
				{
				}
			}
		}
		catch
		{
		}
		ClearSession();
		return new AuthOperationResult(Success: true, "SIGNED_OUT", "Signed out.");
	}

	public async Task<AuthOperationResult> ActivateLicenseAsync(string licenseKey)
	{
		licenseKey = licenseKey.Trim().ToUpperInvariant();
		if (licenseKey.Length < 15)
		{
			return new AuthOperationResult(Success: false, "INVALID_LICENSE_KEY", "Enter a valid AKZ license key.");
		}
		if (!(await EnsureAccessTokenAsync()))
		{
			return new AuthOperationResult(Success: false, "UNAUTHORIZED", "Sign in before activating a license.");
		}
		AuthOperationResult authOperationResult = await InvokeActivationAsync(licenseKey);
		if (authOperationResult.Code == "UNAUTHORIZED")
		{
			if (!(await RefreshAccessTokenAsync()))
			{
				return new AuthOperationResult(Success: false, "SESSION_EXPIRED", "Your session expired. Sign in again.");
			}
			return await InvokeActivationAsync(licenseKey);
		}
		return authOperationResult;
	}

	private async Task<AuthOperationResult> InvokeActivationAsync(string licenseKey)
	{
		using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/functions/v1/activate-license");
		request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
		request.Content = JsonContent(new
		{
			licenseKey = licenseKey,
			installationId = InstallationId,
			deviceName = DeviceName
		});
		using HttpResponseMessage response = await Http.SendAsync(request);
		string text = await response.Content.ReadAsStringAsync();
		if (!response.IsSuccessStatusCode)
		{
			AuthOperationResult authOperationResult = ParseError(response, text);
			if (response.StatusCode == HttpStatusCode.Unauthorized)
			{
				return authOperationResult with
				{
					Code = "UNAUTHORIZED"
				};
			}
			return authOperationResult;
		}
		LicenseActivationEnvelope licenseActivationEnvelope = Deserialize<LicenseActivationEnvelope>(text);
		if (licenseActivationEnvelope == null || !licenseActivationEnvelope.Ok || licenseActivationEnvelope.License == null)
		{
			return new AuthOperationResult(Success: false, "INVALID_RESPONSE", "License server returned an incomplete response.");
		}
		License = new AkzLicenseSnapshot(licenseActivationEnvelope.License.Plan ?? "pro", licenseActivationEnvelope.License.Status ?? "active", licenseActivationEnvelope.License.MaxDevices, licenseActivationEnvelope.License.ActiveDevices, licenseActivationEnvelope.License.ExpiresAt, DateTimeOffset.UtcNow);
		SaveSession();
		SessionChanged?.Invoke(this, EventArgs.Empty);
		return new AuthOperationResult(Success: true, "LICENSE_ACTIVE", "License activated.");
	}

	internal async Task<string?> GetAccessTokenForApiAsync()
	{
		return (await EnsureAccessTokenAsync()) ? _accessToken : null;
	}

	private async Task<bool> EnsureAccessTokenAsync()
	{
		if (!IsLoggedIn)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(_accessToken) && _expiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(2.0))
		{
			return true;
		}
		return await RefreshAccessTokenAsync();
	}

	private async Task<bool> RefreshAccessTokenAsync()
	{
		if (string.IsNullOrWhiteSpace(_refreshToken))
		{
			return false;
		}
		try
		{
			using HttpRequestMessage request = CreateApiRequest(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/auth/v1/token?grant_type=refresh_token");
			request.Content = JsonContent(new
			{
				refresh_token = _refreshToken
			});
			using HttpResponseMessage response = await Http.SendAsync(request);
			string json = await response.Content.ReadAsStringAsync();
			if (!response.IsSuccessStatusCode)
			{
				ClearSession();
				return false;
			}
			AuthSessionEnvelope authSessionEnvelope = Deserialize<AuthSessionEnvelope>(json);
			if (authSessionEnvelope?.AccessToken == null || authSessionEnvelope.RefreshToken == null)
			{
				ClearSession();
				return false;
			}
			SetSession(authSessionEnvelope, preserveLicense: true);
			return true;
		}
		catch
		{
			return !string.IsNullOrWhiteSpace(_accessToken) && _expiresAtUtc > DateTimeOffset.UtcNow;
		}
	}

	private void SetSession(AuthSessionEnvelope envelope, bool preserveLicense = false)
	{
		_accessToken = envelope.AccessToken;
		_refreshToken = envelope.RefreshToken;
		_expiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, envelope.ExpiresIn));
		_userId = envelope.User?.Id ?? _userId;
		_email = envelope.User?.Email ?? _email;
		if (!preserveLicense)
		{
			License = null;
		}
		SaveSession();
		SessionChanged?.Invoke(this, EventArgs.Empty);
	}

	private void ClearSession()
	{
		_accessToken = null;
		_refreshToken = null;
		_expiresAtUtc = DateTimeOffset.MinValue;
		_userId = null;
		_email = null;
		License = null;
		try
		{
			if (File.Exists(_sessionFile))
			{
				File.Delete(_sessionFile);
			}
		}
		catch
		{
		}
		SessionChanged?.Invoke(this, EventArgs.Empty);
	}

	private string LoadOrCreateInstallationId()
	{
		try
		{
			if (File.Exists(_installationFile))
			{
				string text = File.ReadAllText(_installationFile).Trim();
				if (Guid.TryParse(text, out var _))
				{
					return text;
				}
			}
			string text2 = Guid.NewGuid().ToString("D");
			File.WriteAllText(_installationFile, text2);
			return text2;
		}
		catch
		{
			return Guid.NewGuid().ToString("D");
		}
	}

	private void SaveSession()
	{
		if (string.IsNullOrWhiteSpace(_refreshToken) || string.IsNullOrWhiteSpace(_userId))
		{
			return;
		}
		try
		{
			LocalSessionStore value = new LocalSessionStore
			{
				AccessToken = _accessToken,
				RefreshToken = _refreshToken,
				ExpiresAtUtc = _expiresAtUtc,
				UserId = _userId,
				Email = _email,
				License = License
			};
			byte[] bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, _jsonOptions)), null, DataProtectionScope.CurrentUser);
			File.WriteAllBytes(_sessionFile, bytes);
		}
		catch
		{
		}
	}

	private void LoadSession()
	{
		try
		{
			if (File.Exists(_sessionFile))
			{
				LocalSessionStore localSessionStore = JsonSerializer.Deserialize<LocalSessionStore>(ProtectedData.Unprotect(File.ReadAllBytes(_sessionFile), null, DataProtectionScope.CurrentUser), _jsonOptions);
				if (localSessionStore != null && !string.IsNullOrWhiteSpace(localSessionStore.RefreshToken) && !string.IsNullOrWhiteSpace(localSessionStore.UserId))
				{
					_accessToken = localSessionStore.AccessToken;
					_refreshToken = localSessionStore.RefreshToken;
					_expiresAtUtc = localSessionStore.ExpiresAtUtc;
					_userId = localSessionStore.UserId;
					_email = localSessionStore.Email;
					License = localSessionStore.License;
				}
			}
		}
		catch
		{
			try
			{
				File.Delete(_sessionFile);
			}
			catch
			{
			}
		}
	}

	private HttpRequestMessage CreateApiRequest(HttpMethod method, string url)
	{
		HttpRequestMessage httpRequestMessage = new HttpRequestMessage(method, url);
		httpRequestMessage.Headers.TryAddWithoutValidation("apikey", "sb_publishable_-yuyc9GIZoRpJY4FP3muUQ_sEY-sU01");
		httpRequestMessage.Headers.TryAddWithoutValidation("Accept", "application/json");
		return httpRequestMessage;
	}

	private static StringContent JsonContent(object value)
	{
		return new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
	}

	private T? Deserialize<T>(string json)
	{
		try
		{
			return JsonSerializer.Deserialize<T>(json, _jsonOptions);
		}
		catch
		{
			return default;
		}
	}

	private AuthOperationResult ParseError(HttpResponseMessage response, string body)
	{
		string text = $"HTTP_{(int)response.StatusCode}";
		string text2 = response.ReasonPhrase ?? "Request failed.";
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			text = ReadJsonString(rootElement, "code") ?? ReadJsonString(rootElement, "error") ?? text;
			text2 = ReadJsonString(rootElement, "message") ?? ReadJsonString(rootElement, "msg") ?? ReadJsonString(rootElement, "error_description") ?? text2;
		}
		catch
		{
		}
		return new AuthOperationResult(Success: false, text.ToUpperInvariant(), text2);
	}

	private static string? ReadJsonString(JsonElement root, string property)
	{
		if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(property, out var value))
		{
			return null;
		}
		if (value.ValueKind != JsonValueKind.String)
		{
			return value.ToString();
		}
		return value.GetString();
	}

	private static string NormalizeEmail(string email)
	{
		return email.Trim().ToLowerInvariant();
	}

	private static bool IsValidEmail(string email)
	{
		if (email.Contains('@') && email.Contains('.'))
		{
			return email.Length >= 5;
		}
		return false;
	}
}
