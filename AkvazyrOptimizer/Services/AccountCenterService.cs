using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AkvazyrOptimizer.Services;

public sealed class AccountCenterService
{
	private sealed class ApiOverview
	{
		public bool Ok { get; set; }

		public bool IsAdmin { get; set; }

		public string? Error { get; set; }

		public ApiUser? User { get; set; }

		public List<ApiLicense>? Licenses { get; set; }

		public List<ApiDevice>? Devices { get; set; }

		public List<ApiOrder>? Orders { get; set; }

		public List<ApiGift>? Gifts { get; set; }

		public List<ApiTicket>? Tickets { get; set; }
	}

	private sealed class ApiUser
	{
		public string? Email { get; set; }

		public string? DisplayName { get; set; }
	}

	private sealed class ApiLicense
	{
		public string? Id { get; set; }

		public string? PublicCode { get; set; }

		public string? Status { get; set; }

		public int MaxDevices { get; set; }

		public int ActiveDevices { get; set; }

		public DateTimeOffset? CreatedAt { get; set; }

		public DateTimeOffset? ExpiresAt { get; set; }
	}

	private sealed class ApiDevice
	{
		public string? Id { get; set; }

		public string? LicenseId { get; set; }

		public string? LicenseCode { get; set; }

		public string? DeviceName { get; set; }

		public string? DisplayName { get; set; }

		public string? SystemName { get; set; }

		public DateTimeOffset? ActivatedAt { get; set; }

		public DateTimeOffset? LastSeenAt { get; set; }

		public DateTimeOffset? RevokedAt { get; set; }

		public bool IsCurrent { get; set; }
	}

	private sealed class ApiOrder
	{
		public string? Id { get; set; }

		public string? OrderNumber { get; set; }

		public int AmountMinor { get; set; }

		public string? Currency { get; set; }

		public int MaxDevices { get; set; }

		public DateTimeOffset? PaidAt { get; set; }

		public string? PurchaseMode { get; set; }

		public string? LicenseCode { get; set; }
	}

	private sealed class ApiGift
	{
		public string? Id { get; set; }

		public string? RecipientEmail { get; set; }

		public string? Status { get; set; }

		public int MaxDevices { get; set; }

		public string? LicenseCode { get; set; }

		public DateTimeOffset? ClaimedAt { get; set; }
	}

	private sealed class ApiTicket
	{
		public string? Id { get; set; }

		public string? Category { get; set; }

		public string? Subject { get; set; }

		public string? Status { get; set; }

		public DateTimeOffset? UpdatedAt { get; set; }

		public int MessageCount { get; set; }
	}

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	private readonly SupabaseAuthService _auth;

	private readonly JsonSerializerOptions _json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = true
	};

	public AccountCenterService(SupabaseAuthService auth)
	{
		_auth = auth;
	}

	public async Task<AccountCenterResult> GetOverviewAsync()
	{
		string text = await _auth.GetAccessTokenForApiAsync();
		if (string.IsNullOrWhiteSpace(text))
		{
			return new AccountCenterResult(Success: false, "SESSION_EXPIRED");
		}
		try
		{
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/functions/v1/account-center");
			request.Headers.Add("apikey", "sb_publishable_-yuyc9GIZoRpJY4FP3muUQ_sEY-sU01");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", text);
			request.Content = new StringContent(JsonSerializer.Serialize(new
			{
				action = "overview",
				installationId = _auth.InstallationId
			}, _json), Encoding.UTF8, "application/json");
			using HttpResponseMessage response = await Http.SendAsync(request);
			string text2 = await response.Content.ReadAsStringAsync();
			if (!response.IsSuccessStatusCode)
			{
				return new AccountCenterResult(Success: false, ExtractError(text2));
			}
			ApiOverview apiOverview = JsonSerializer.Deserialize<ApiOverview>(text2, _json);
			if (apiOverview == null || !apiOverview.Ok)
			{
				return new AccountCenterResult(Success: false, apiOverview?.Error ?? "INVALID_RESPONSE");
			}
			AccountOverviewSnapshot overview = new AccountOverviewSnapshot
			{
				IsAdmin = apiOverview.IsAdmin,
				Email = (apiOverview.User?.Email ?? _auth.Email ?? ""),
				DisplayName = (apiOverview.User?.DisplayName ?? ""),
				Licenses = (apiOverview.Licenses ?? new List<ApiLicense>()).Select((ApiLicense x) => new AccountLicenseItem(x.Id ?? "", x.PublicCode ?? "AKZ-OPT-LEGACY", x.Status ?? "unknown", x.MaxDevices, x.ActiveDevices, x.CreatedAt, x.ExpiresAt)).ToList(),
				Devices = (apiOverview.Devices ?? new List<ApiDevice>()).Select((ApiDevice x) => new AccountDeviceItem(x.Id ?? "", x.LicenseId ?? "", x.LicenseCode ?? "", x.DisplayName ?? x.DeviceName ?? x.SystemName ?? "AKZ Device", x.SystemName ?? x.DeviceName ?? "", x.ActivatedAt, x.LastSeenAt, x.RevokedAt, x.IsCurrent)).ToList(),
				Orders = (apiOverview.Orders ?? new List<ApiOrder>()).Select((ApiOrder x) => new AccountOrderItem(x.Id ?? "", x.OrderNumber ?? "—", x.AmountMinor, x.Currency ?? "RON", x.MaxDevices, x.PaidAt, x.PurchaseMode ?? "self", x.LicenseCode ?? "")).ToList(),
				Gifts = (apiOverview.Gifts ?? new List<ApiGift>()).Select((ApiGift x) => new AccountGiftItem(x.Id ?? "", x.RecipientEmail ?? "", x.Status ?? "pending", x.MaxDevices, x.LicenseCode ?? "", x.ClaimedAt)).ToList(),
				Tickets = (apiOverview.Tickets ?? new List<ApiTicket>()).Select((ApiTicket x) => new AccountTicketItem(x.Id ?? "", x.Category ?? "other", x.Subject ?? "", x.Status ?? "open", x.UpdatedAt, x.MessageCount)).ToList()
			};
			return new AccountCenterResult(Success: true, "OK", overview);
		}
		catch (Exception ex)
		{
			AppDiagnostics.Log("AccountCenterService.GetOverviewAsync failed", ex);
			return new AccountCenterResult(Success: false, "SERVER_ERROR");
		}
	}

	public async Task<bool> RemoveDeviceAsync(string activationId)
	{
		return await PostActionAsync("remove_device", new { activationId });
	}

	public async Task<bool> RenameDeviceAsync(string activationId, string deviceName)
	{
		return await PostActionAsync("rename_device", new { activationId, deviceName });
	}

	private async Task<bool> PostActionAsync(string action, object payload)
	{
		string text = await _auth.GetAccessTokenForApiAsync();
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		try
		{
			using JsonDocument payloadDoc = JsonDocument.Parse(JsonSerializer.Serialize(payload, _json));
			Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase) { ["action"] = action };
			foreach (JsonProperty item in payloadDoc.RootElement.EnumerateObject())
			{
				dictionary[item.Name] = JsonSerializer.Deserialize<object>(item.Value.GetRawText(), _json);
			}
			string content = JsonSerializer.Serialize(dictionary, _json);
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "https://baoizcarbrteytzlllxg.supabase.co/functions/v1/account-center");
			request.Headers.Add("apikey", "sb_publishable_-yuyc9GIZoRpJY4FP3muUQ_sEY-sU01");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", text);
			request.Content = new StringContent(content, Encoding.UTF8, "application/json");
			using HttpResponseMessage httpResponseMessage = await Http.SendAsync(request);
			return httpResponseMessage.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			AppDiagnostics.Log("AccountCenterService." + action + " failed", ex);
			return false;
		}
	}

	private static string ExtractError(string body)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			if (jsonDocument.RootElement.TryGetProperty("error", out var value))
			{
				return value.GetString() ?? "SERVER_ERROR";
			}
		}
		catch
		{
		}
		return "SERVER_ERROR";
	}
}
