using System;

namespace AkvazyrOptimizer.Services;

public sealed record AccountOrderItem(string Id, string OrderNumber, int AmountMinor, string Currency, int MaxDevices, DateTimeOffset? PaidAt, string PurchaseMode, string LicenseCode);
