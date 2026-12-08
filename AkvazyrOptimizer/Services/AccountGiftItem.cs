using System;

namespace AkvazyrOptimizer.Services;

public sealed record AccountGiftItem(string Id, string RecipientEmail, string Status, int MaxDevices, string LicenseCode, DateTimeOffset? ClaimedAt);
