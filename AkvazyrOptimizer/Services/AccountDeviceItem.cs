using System;

namespace AkvazyrOptimizer.Services;

public sealed record AccountDeviceItem(string Id, string LicenseId, string LicenseCode, string DisplayName, string SystemName, DateTimeOffset? ActivatedAt, DateTimeOffset? LastSeenAt, DateTimeOffset? RevokedAt, bool IsCurrent)
{
	public string DeviceName
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(DisplayName))
			{
				return DisplayName;
			}
			if (!string.IsNullOrWhiteSpace(SystemName))
			{
				return SystemName;
			}
			return "AKZ Device";
		}
	}

	public string CurrentBadge
	{
		get
		{
			if (!IsCurrent)
			{
				return "";
			}
			return "• ACEST PC";
		}
	}

	public string StatusDisplay
	{
		get
		{
			if (RevokedAt.HasValue)
			{
				return "REMOVED";
			}
			return "ACTIVE";
		}
	}

	public bool CanManage => !RevokedAt.HasValue;

	public bool CanRemove
	{
		get
		{
			if (!RevokedAt.HasValue)
			{
				return !IsCurrent;
			}
			return false;
		}
	}

	public string LastSeenDisplay
	{
		get
		{
			if (LastSeenAt.HasValue)
			{
				return $"Ultima sincronizare {LastSeenAt.Value.LocalDateTime:dd.MM.yyyy HH:mm}";
			}
			return "Niciodată sincronizat";
		}
	}
}
