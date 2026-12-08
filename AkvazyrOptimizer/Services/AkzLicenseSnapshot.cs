using System;

namespace AkvazyrOptimizer.Services;

public sealed record AkzLicenseSnapshot(string Plan, string Status, int MaxDevices, int ActiveDevices, DateTimeOffset? ExpiresAt, DateTimeOffset VerifiedAt);
