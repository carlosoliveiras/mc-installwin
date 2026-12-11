# ADR 0002: .NET 10 LTS + Avalonia 12

- Status: Proposed
- Date: 2026-12-11

## Context

The app needs Windows integration (package lookup, process scan, file I/O, Authenticode check), a simple UI, low resource use, testable logic, and a possible Linux port later. Compared options: WPF, WinUI 3, Avalonia, Tauri 2, Electron, Qt 6, Flutter, Wails (`docs/research.md` §3).

## Decision

.NET 10 LTS, Avalonia 12, CommunityToolkit.Mvvm. A UI-free Core library holds all logic.

## Consequences

- One language for logic and UI. Native Windows APIs without a second runtime.
- Avalonia keeps a Linux port possible. WPF/WinUI would not.
- .NET 10 support ends 2028-11-14. Plan the move to the next LTS.
- Runner-up: Tauri 2 (two languages, WebView2 dependency).
