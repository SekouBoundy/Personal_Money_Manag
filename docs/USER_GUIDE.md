# Personal Money Manager — User & Setup Guide (Avalonia UI)

## 1. Prerequisites
- **macOS**, **Windows 10 / 11**, or **Linux**
- **.NET 10 SDK**
- **VS Code** (with C# Dev Kit), **Visual Studio**, or **JetBrains Rider**

## 2. Running the App
### Option A — VS Code (Recommended)
1. Open the repository folder in **VS Code**.
2. Press **F5** (uses `.vscode/launch.json` targeting `net10.0`).

### Option B — Terminal
```bash
dotnet run --project src/PersonalMoneyManager/PersonalMoneyManager.csproj
```

## 3. Project Views (`src/PersonalMoneyManager/Views/`)
- `MainWindow.axaml` — Sidebar navigation shell, theme toggle, and app lock trigger
- `LockWindow.axaml` — Optional PIN/password unlock dialog
- `DashboardView.axaml` — Monthly KPIs, 6-month cashflow bar chart, category donut chart, and accounts overview
- `AccountsView.axaml`, `TransactionsView.axaml`, `BudgetsView.axaml`, `CategoriesView.axaml`
- `RecurringView.axaml`, `GoalsDebtsView.axaml`, `CurrenciesView.axaml`, `ImportExportView.axaml`, `SettingsView.axaml`

## 4. Where Your Data Lives
Your database is stored locally as a single SQLite file inside `LocalApplicationData`:
- **macOS:** `~/.local/share/PersonalMoneyManager/personal_money_manager.db`
- **Windows:** `%LOCALAPPDATA%\PersonalMoneyManager\personal_money_manager.db`
- **Linux:** `~/.local/share/PersonalMoneyManager/personal_money_manager.db`
