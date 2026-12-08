using System.Collections.Generic;

namespace AkvazyrOptimizer.Services;

public sealed class AccountOverviewSnapshot
{
	public bool IsAdmin { get; init; }

	public string Email { get; init; } = "";

	public string DisplayName { get; init; } = "";

	public List<AccountLicenseItem> Licenses { get; init; } = new List<AccountLicenseItem>();

	public List<AccountDeviceItem> Devices { get; init; } = new List<AccountDeviceItem>();

	public List<AccountOrderItem> Orders { get; init; } = new List<AccountOrderItem>();

	public List<AccountGiftItem> Gifts { get; init; } = new List<AccountGiftItem>();

	public List<AccountTicketItem> Tickets { get; init; } = new List<AccountTicketItem>();
}
