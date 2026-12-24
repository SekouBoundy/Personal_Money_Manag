# Personal Money Manager — User & Setup Guide (WinForms)

## 1. Prerequisites
- **Windows 10 / 11** (or a Windows VM like Parallels / UTM if developing on macOS)
- **Visual Studio Community** with the **.NET desktop development** workload
- **.NET 10 SDK**

## 2. Opening & Editing in Visual Studio Designer
1. Open `PersonalMoneyManager.sln` in **Visual Studio Community**.
2. In Solution Explorer, expand `src/PersonalMoneyManager/Forms/`.
3. Double-click any form or control (for example `MainForm.cs`, `DashboardControl.cs`, `TransactionsControl.cs`, or `LockForm.cs`).
4. Visual Studio opens the **drag-and-drop WinForms Designer** backed by the matching `*.Designer.cs` file.
5. Press **F5** to build and run.

## 3. Cross-Compiling Check on macOS
The `.csproj` sets `<EnableWindowsTargeting>true</EnableWindowsTargeting>`, so `dotnet build` can verify compilation even on macOS/Linux (running the WinForms GUI requires Windows).

## 4. Where Your Data Lives
Your database is stored locally as a single SQLite file:
- `%LOCALAPPDATA%\PersonalMoneyManager\personal_money_manager.db`
