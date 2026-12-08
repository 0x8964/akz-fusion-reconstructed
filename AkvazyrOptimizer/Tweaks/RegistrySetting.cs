using Microsoft.Win32;

namespace AkvazyrOptimizer.Tweaks;

public sealed record RegistrySetting(RegistryHive Hive, string Path, string Name, object Value, RegistryValueKind Kind);
