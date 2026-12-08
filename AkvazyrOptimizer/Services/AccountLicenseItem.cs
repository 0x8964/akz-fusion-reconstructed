using System;

namespace AkvazyrOptimizer.Services;

public sealed record AccountLicenseItem(string Id, string PublicCode, string Status, int MaxDevices, int ActiveDevices, DateTimeOffset? CreatedAt, DateTimeOffset? ExpiresAt)
{
	public bool IsBusiness => MaxDevices >= 6;

	public string DisplayName
	{
		get
		{
			if (!IsBusiness)
			{
				return "AKZ Fusion Lifetime";
			}
			return $"AKZ Fusion Business • {MaxDevices:N0} PC";
		}
	}
}
