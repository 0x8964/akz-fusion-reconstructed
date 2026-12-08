# AKZ Fusion — Reconstructed

A reconstructed Windows desktop optimization application based on managed .NET assembly analysis and source reconstruction.

## Project Overview

This repository contains a reconstructed C# and WPF application intended for technical research, software analysis, compatibility testing, and authorized development.

## Technology Stack

- C#
- .NET 10
- WPF / XAML
- Windows x64
- Windows Management Instrumentation
- System.Management
- Velopack

## Features

- Windows system optimization
- CPU and GPU optimization
- Hardware monitoring
- Registry management
- Power plan management
- Windows service management
- Backup and restoration
- System diagnostics
- Performance analysis

## Reconstruction Status

| Component | Status |
|---|---|
| Source reconstruction | Completed |
| Dependency restoration | Completed |
| WPF resource reconstruction | Completed |
| Release x64 compilation | Passed |
| Compiler errors | 0 |
| Compiler warnings | 0 |
| Runtime validation | Pending |
| Functional equivalence | Unverified |

## Build

Requirements:

- Windows x64
- .NET 10 SDK
- .NET 10 Desktop Runtime

```powershell
dotnet restore
dotnet build -c Release -p:PlatformTarget=x64 -warnaserror
```

## Current Version
Reconstruction milestone: V10.4.2
Original assembly version: 5.3.0.0

## Disclaimer
This project contains reconstructed source code and is not the original developer's repository or an official distribution.
External backend services, databases, and server-side implementations are not included.

All original intellectual property rights remain with their respective owners. No affiliation or endorsement is implied.

Runtime behavior and functional equivalence have not yet been fully validated.
