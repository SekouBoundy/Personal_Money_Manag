# UML Diagrams

## 1. Use Case Diagram

```mermaid
flowchart LR
    User(("User"))

    subgraph App["Personal Money Manager (Offline Desktop App)"]
        UC1(["Unlock App with PIN / Password"])
        UC2(["Manage Accounts & Transfers"])
        UC3(["Record Income & Expense Transactions"])
        UC4(["Manage Custom Categories"])
        UC5(["Set Monthly Budgets & View Alerts"])
        UC6(["View Dashboard, Charts & Breakdown"])
        UC7(["Manage Recurring Transactions"])
        UC8(["Track Savings Goals & Debts"])
        UC9(["Manage Currencies & Manual Rates"])
        UC10(["Import / Export CSV & Excel"])
        UC11(["Toggle Dark / Light Theme & Security"])
    end

    User --> UC1
    User --> UC2
    User --> UC3
    User --> UC4
    User --> UC5
    User --> UC6
    User --> UC7
    User --> UC8
    User --> UC9
    User --> UC10
    User --> UC11
```

## 2. Class Diagram (Core Services & ViewModels)

```mermaid
classDiagram
    class AppDbContext {
        +DbSet~Currency~ Currencies
        +DbSet~Account~ Accounts
        +DbSet~Category~ Categories
        +DbSet~Transaction~ Transactions
        +DbSet~Budget~ Budgets
        +DbSet~RecurringTransaction~ RecurringTransactions
        +DbSet~SavingsGoal~ SavingsGoals
        +DbSet~Debt~ Debts
        +DbSet~Setting~ Settings
    }

    class FinanceService {
        +GetAccountsWithBalancesAsync()
        +AddTransactionAsync(tx)
        +DeleteTransactionAsync(id)
        +GetDashboardSummaryAsync(year, month)
        +GetBudgetProgressAsync(year, month)
        +GetCategoryBreakdownAsync(year, month)
        +GetMonthlyCashflowAsync(months)
    }

    class CurrencyService {
        +Convert(amount, fromCode, toCode, rates)
        +ConvertToBase(amount, fromCode, rates)
        +GetRatesMapAsync()
        +SaveCurrencyAsync(currency)
    }

    class RecurringService {
        +ProcessDueRecurringAsync()
        +CalculateNextDueDate(date, frequency)
    }

    class CsvExcelService {
        +ExportCsvAsync(filePath, transactions)
        +ExportExcelAsync(filePath, transactions)
        +ImportCsvAsync(filePath, defaultAccountId)
        +ImportExcelAsync(filePath, defaultAccountId)
    }

    class SecurityService {
        +HashPin(pin) string
        +VerifyPin(pin, storedHash) bool
        +IsLockEnabledAsync() bool
        +SetPinAsync(pin)
        +DisableLockAsync()
    }

    class ThemeService {
        +ApplyTheme()
        +LoadAsync() Task~string~
        +ToggleAsync() Task~string~
        +SetThemeAsync(themeName)
    }

    FinanceService --> AppDbContext
    FinanceService --> CurrencyService
    CurrencyService --> AppDbContext
    RecurringService --> AppDbContext
    CsvExcelService --> AppDbContext
    SecurityService --> AppDbContext
    ThemeService --> AppDbContext
```

## 3. Sequence Diagram — Adding a Transaction & Updating Budgets

```mermaid
sequenceDiagram
    actor U as User
    participant V as TransactionsView
    participant VM as TransactionsViewModel
    participant FS as FinanceService
    participant CS as CurrencyService
    participant DB as SQLite (AppDbContext)

    U->>V: Enter amount, currency, account, category & click Save
    V->>VM: AddTransactionCommand
    VM->>CS: GetRatesMapAsync()
    CS->>DB: Query Currencies
    DB-->>CS: USD, TRY, ...
    VM->>FS: AddTransactionAsync(tx)
    FS->>DB: Save Transaction + ExchangeRateSnapshot
    DB-->>FS: Persisted Id
    FS-->>VM: Success
    VM->>VM: Refresh list & trigger balance reload
    VM-->>V: Updated transaction grid & toast status
```

## 4. Sequence Diagram — Startup & Optional Lock Screen

```mermaid
sequenceDiagram
    participant App as App.axaml.cs
    participant Init as DatabaseInitializer
    participant Rec as RecurringService
    participant Sec as SecurityService
    participant Theme as ThemeService
    participant Win as MainWindow

    App->>Init: InitializeAsync() (EnsureCreated + Seed Defaults)
    App->>Theme: LoadAsync()
    App->>Rec: ProcessDueRecurringAsync()
    App->>Sec: IsLockEnabledAsync()
    alt Lock Enabled
        Sec-->>App: true
        App->>Win: Show LockWindow
    else Lock Disabled
        Sec-->>App: false
        App->>Win: Show MainWindow (DashboardView)
    end
```
