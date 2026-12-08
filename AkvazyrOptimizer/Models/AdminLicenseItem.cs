using System;

namespace AkvazyrOptimizer.Models;

public sealed record AdminLicenseItem(string Id, string Last4, string? Email, string? UserId, string Plan, string Status, int MaxDevices, int ActiveDevices, DateTimeOffset? ExpiresAt, DateTimeOffset CreatedAt, DateTimeOffset? ActivatedAt, string Notes);
