using System;

namespace AkvazyrOptimizer.Services;

public sealed record AccountTicketItem(string Id, string Category, string Subject, string Status, DateTimeOffset? UpdatedAt, int MessageCount);
