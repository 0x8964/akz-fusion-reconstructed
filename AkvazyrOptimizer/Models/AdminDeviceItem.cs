using System;

namespace AkvazyrOptimizer.Models;

public sealed record AdminDeviceItem(string Id, string DeviceName, DateTimeOffset ActivatedAt, DateTimeOffset LastSeenAt, DateTimeOffset? RevokedAt);
