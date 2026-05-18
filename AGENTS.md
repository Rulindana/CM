# Repository Guidelines

## Project Structure & Module Organization
This is a .NET solution for an offline-first Sales Dashboard app:
- `SalesDashboard.Avalonia/`: cross-platform GUI (Kali/Linux + Windows) using Avalonia
- `SalesDashboard.Core/`: domain models + report/calculation logic
- `SalesDashboard.Storage/`: local persistence (SQLite) + migrations
- `SalesDashboard.Cli/`: CLI utilities/smoke checks (no GUI)
- `SalesDashboard.Desktop/`: Windows-only WPF desktop app (optional; won’t build on Linux)

Reference data/workbooks live in the repo root (e.g., `SALES_REPORT_DECRYPTED.xlsx`) and should be treated as inputs, not a runtime dependency.

## Build, Test, and Development Commands
- Build (Linux/Kali): `dotnet build SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj`
- Build (Windows): `dotnet build SalesDashboard.sln`
- Run Avalonia app: `dotnet run --project SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj`
- Run CLI: `dotnet run --project SalesDashboard.Cli/SalesDashboard.Cli.csproj`
- Clean: `dotnet clean SalesDashboard.Avalonia/SalesDashboard.Avalonia.csproj`

## Local Data (SQLite)
Local SQLite database is created automatically (do not commit `app.db`):
- Linux: `~/SalesDashboard/app.db`
- Windows: `%LOCALAPPDATA%\\SalesDashboard\\app.db`

## Coding Style & Naming Conventions
- Language: C# (.NET). Prefer small, testable services in `SalesDashboard.Core/` and keep UI logic in ViewModels.
- Naming: `PascalCase` for public types/methods, `camelCase` for locals/fields, `Async` suffix for async methods.
- UI: keep layout in `*.axaml`; avoid embedding business rules in the UI layer.

## Testing Guidelines
No automated test project is checked in yet. When adding tests, prefer a standard .NET test project (e.g., `SalesDashboard.Tests/`) and cover:
- Report calculations in `SalesDashboard.Core/Services/*Calculator.cs`
- Storage/migrations in `SalesDashboard.Storage/`

## Commit & Pull Request Guidelines
This directory may not be a git repo in all environments. If using git, prefer Conventional Commits:
- Examples: `feat(storage): add week adjustments`, `fix(ui): refresh reports on save`
- PRs: include a brief description, commands run (`dotnet build`, `dotnet run`), and screenshots for UI changes.

## Security & Configuration Tips
- Do not commit real company data, credentials, or database files (`app.db`).
- Prefer local/offline defaults; any future sync should be opt-in and documented.
