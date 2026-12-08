using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AkvazyrOptimizer.Models;

namespace AkvazyrOptimizer.Services;

public sealed class AkzAdminService
{
	private class SimpleEnvelope
	{
		[JsonPropertyName("ok")]
		public bool Ok { get; set; }
	}

	private sealed class AdminMeEnvelope : SimpleEnvelope
	{
		[JsonPropertyName("isAdmin")]
		public bool IsAdmin { get; set; }

		[JsonPropertyName("role")]
		public string? Role { get; set; }
	}

	private sealed class AdminListEnvelope : SimpleEnvelope
	{
		[JsonPropertyName("licenses")]
		public List<AdminLicenseEnvelope>? Licenses { get; set; }
	}

	private sealed class AdminGenerateEnvelope : SimpleEnvelope
	{
		[JsonPropertyName("key")]
		public string? Key { get; set; }

		[JsonPropertyName("license")]
		public AdminLicenseEnvelope? License { get; set; }
	}

	private sealed class AdminDevicesEnvelope : SimpleEnvelope
	{
		[JsonPropertyName("devices")]
		public List<AdminDeviceEnvelope>? Devices { get; set; }
	}

	private sealed class AdminLicenseEnvelope
	{
		[JsonPropertyName("id")]
		public string? Id { get; set; }

		[JsonPropertyName("last4")]
		public string? Last4 { get; set; }

		[JsonPropertyName("email")]
		public string? Email { get; set; }

		[JsonPropertyName("userId")]
		public string? UserId { get; set; }

		[JsonPropertyName("plan")]
		public string? Plan { get; set; }

		[JsonPropertyName("status")]
		public string? Status { get; set; }

		[JsonPropertyName("maxDevices")]
		public int MaxDevices { get; set; }

		[JsonPropertyName("activeDevices")]
		public int ActiveDevices { get; set; }

		[JsonPropertyName("expiresAt")]
		public DateTimeOffset? ExpiresAt { get; set; }

		[JsonPropertyName("createdAt")]
		public DateTimeOffset CreatedAt { get; set; }

		[JsonPropertyName("activatedAt")]
		public DateTimeOffset? ActivatedAt { get; set; }

		[JsonPropertyName("notes")]
		public string? Notes { get; set; }
	}

	private sealed class AdminDeviceEnvelope
	{
		[JsonPropertyName("id")]
		public string? Id { get; set; }

		[JsonPropertyName("deviceName")]
		public string? DeviceName { get; set; }

		[JsonPropertyName("activatedAt")]
		public DateTimeOffset ActivatedAt { get; set; }

		[JsonPropertyName("lastSeenAt")]
		public DateTimeOffset LastSeenAt { get; set; }

		[JsonPropertyName("revokedAt")]
		public DateTimeOffset? RevokedAt { get; set; }
	}

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(25L)
	};

	private readonly SupabaseAuthService _auth;

	private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = true
	};

	public AkzAdminService(SupabaseAuthService auth)
	{
		_auth = auth;
	}

	public async Task<AdminResult<string>> CheckAdminAsync()
	{
		AdminResult<AdminMeEnvelope> adminResult = await InvokeAsync<AdminMeEnvelope>(new
		{
			action = "me"
		});
		if (adminResult.Success)
		{
			AdminMeEnvelope? data = adminResult.Data;
			if (data != null && data.Ok && adminResult.Data.IsAdmin)
			{
				return new AdminResult<string>(Success: true, "ADMIN_OK", "Admin access verified.", adminResult.Data.Role ?? "admin");
			}
		}
		return new AdminResult<string>(Success: false, adminResult.Code, adminResult.Message);
	}

	public async Task<AdminResult<IReadOnlyList<AdminLicenseItem>>> ListLicensesAsync()
	{
		AdminResult<AdminListEnvelope> adminResult = await InvokeAsync<AdminListEnvelope>(new
		{
			action = "list"
		});
		if (adminResult.Success)
		{
			AdminListEnvelope? data = adminResult.Data;
			if (data != null && data.Ok)
			{
				IReadOnlyList<AdminLicenseItem> data2 = (adminResult.Data.Licenses ?? new List<AdminLicenseEnvelope>()).Select(ToLicense).ToList();
				return new AdminResult<IReadOnlyList<AdminLicenseItem>>(Success: true, "OK", "Licenses loaded.", data2);
			}
		}
		return new AdminResult<IReadOnlyList<AdminLicenseItem>>(Success: false, adminResult.Code, adminResult.Message);
	}

	public async Task<AdminResult<GeneratedLicense>> GenerateLicenseAsync(int maxDevices, int? expiryDays, string notes)
	{
		AdminResult<AdminGenerateEnvelope> adminResult = await InvokeAsync<AdminGenerateEnvelope>(new
		{
			action = "generate",
			maxDevices = maxDevices,
			expiryDays = expiryDays,
			notes = notes
		});
		if (adminResult.Success)
		{
			AdminGenerateEnvelope? data = adminResult.Data;
			if (data != null && data.Ok && !string.IsNullOrWhiteSpace(adminResult.Data.Key) && adminResult.Data.License != null)
			{
				return new AdminResult<GeneratedLicense>(Success: true, "LICENSE_GENERATED", "License generated.", new GeneratedLicense(adminResult.Data.Key, ToLicense(adminResult.Data.License)));
			}
		}
		return new AdminResult<GeneratedLicense>(Success: false, adminResult.Code, adminResult.Message);
	}

	public Task<AdminResult<bool>> SetStatusAsync(string licenseId, string status)
	{
		return InvokeSimpleAsync(new
		{
			action = "set_status",
			licenseId = licenseId,
			status = status
		});
	}

	public Task<AdminResult<bool>> UpdateDeviceLimitAsync(string licenseId, int maxDevices)
	{
		return InvokeSimpleAsync(new
		{
			action = "update_limit",
			licenseId = licenseId,
			maxDevices = maxDevices
		});
	}

	public Task<AdminResult<bool>> ResetDevicesAsync(string licenseId)
	{
		return InvokeSimpleAsync(new
		{
			action = "reset_devices",
			licenseId = licenseId
		});
	}

	public async Task<AdminResult<IReadOnlyList<AdminDeviceItem>>> ListDevicesAsync(string licenseId)
	{
		AdminResult<AdminDevicesEnvelope> adminResult = await InvokeAsync<AdminDevicesEnvelope>(new
		{
			action = "devices",
			licenseId = licenseId
		});
		if (adminResult.Success)
		{
			AdminDevicesEnvelope? data = adminResult.Data;
			if (data != null && data.Ok)
			{
				IReadOnlyList<AdminDeviceItem> data2 = (from x in adminResult.Data.Devices ?? new List<AdminDeviceEnvelope>()
					where !string.IsNullOrWhiteSpace(x.Id)
					select new AdminDeviceItem(x.Id, x.DeviceName ?? "AKZ Device", x.ActivatedAt, x.LastSeenAt, x.RevokedAt)).ToList();
				return new AdminResult<IReadOnlyList<AdminDeviceItem>>(Success: true, "OK", "Devices loaded.", data2);
			}
		}
		return new AdminResult<IReadOnlyList<AdminDeviceItem>>(Success: false, adminResult.Code, adminResult.Message);
	}

	public Task<AdminResult<bool>> RevokeDeviceAsync(string activationId)
	{
		return InvokeSimpleAsync(new
		{
			action = "revoke_device",
			activationId = activationId
		});
	}

	public Task<AdminResult<bool>> RestoreDeviceAsync(string activationId)
	{
		return InvokeSimpleAsync(new
		{
			action = "restore_device",
			activationId = activationId
		});
	}

	private async Task<AdminResult<bool>> InvokeSimpleAsync(object payload)
	{
		AdminResult<SimpleEnvelope> adminResult = await InvokeAsync<SimpleEnvelope>(payload);
		if (adminResult.Success)
		{
			SimpleEnvelope? data = adminResult.Data;
			if (data != null && data.Ok)
			{
				return new AdminResult<bool>(Success: true, "OK", "Operation completed.", Data: true);
			}
		}
		return new AdminResult<bool>(Success: false, adminResult.Code, adminResult.Message, Data: false);
	}

	private async Task<AdminResult<T>> InvokeAsync<T>(object payload)
	{
		string text = await _auth.GetAccessTokenForApiAsync();
		if (string.IsNullOrWhiteSpace(text))
		{
			return new AdminResult<T>(Success: false, "SESSION_EXPIRED", "Sign in again.");
		}
		try
		{
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/functions/v1/admin-license");
			request.Headers.TryAddWithoutValidation("apikey", "sb_publishable_-yuyc9GIZoRpJY4FP3muUQ_sEY-sU01");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", text);
			request.Headers.TryAddWithoutValidation("Accept", "application/json");
			request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
			using HttpResponseMessage response = await Http.SendAsync(request);
			string text2 = await response.Content.ReadAsStringAsync();
			if (!response.IsSuccessStatusCode)
			{
				var (code, message) = ParseError(response, text2);
				return new AdminResult<T>(Success: false, code, message);
			}
			T val = JsonSerializer.Deserialize<T>(text2, _jsonOptions);
			if (val == null)
			{
				return new AdminResult<T>(Success: false, "INVALID_RESPONSE", "Admin server returned an invalid response.");
			}
			return new AdminResult<T>(Success: true, "OK", "OK", val);
		}
		catch (TaskCanceledException)
		{
			return new AdminResult<T>(Success: false, "ADMIN_TIMEOUT", "Admin server timed out.");
		}
		catch (HttpRequestException ex2)
		{
			AppDiagnostics.Log("AKZ Admin network error", ex2);
			return new AdminResult<T>(Success: false, "ADMIN_OFFLINE", "Admin server is unavailable.");
		}
		catch (Exception ex3)
		{
			AppDiagnostics.Log("AKZ Admin request failed", ex3);
			return new AdminResult<T>(Success: false, "ADMIN_ERROR", "Admin request failed.");
		}
	}

	private static AdminLicenseItem ToLicense(AdminLicenseEnvelope item)
	{
		return new AdminLicenseItem(item.Id ?? string.Empty, item.Last4 ?? "????", item.Email, item.UserId, item.Plan ?? "pro", item.Status ?? "active", item.MaxDevices, item.ActiveDevices, item.ExpiresAt, item.CreatedAt, item.ActivatedAt, item.Notes ?? string.Empty);
	}

	private static (string Code, string Message) ParseError(HttpResponseMessage response, string body)
	{
		string text = $"HTTP_{(int)response.StatusCode}";
		string item = response.ReasonPhrase ?? "Request failed.";
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind == JsonValueKind.Object)
			{
				if (rootElement.TryGetProperty("error", out var value))
				{
					text = value.GetString() ?? value.ToString();
				}
				if (rootElement.TryGetProperty("message", out var value2))
				{
					item = value2.GetString() ?? value2.ToString();
				}
			}
		}
		catch
		{
		}
		return (Code: text.ToUpperInvariant(), Message: item);
	}
}
