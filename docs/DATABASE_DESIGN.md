# Database Design (SQLite + Entity Framework Core)

## 1. Entity-Relationship (ER) Diagram

```mermaid
erDiagram
    CURRENCIES ||--o{ ACCOUNTS : "denominates"
    CURRENCIES ||--o{ TRANSACTIONS : "used_in"
    CURRENCIES ||--o{ BUDGETS : "denominates"
    CURRENCIES ||--o{ SAVINGS_GOALS : "denominates"
    CURRENCIES ||--o{ DEBTS : "denominates"
    CURRENCIES ||--o{ RECURRING_TRANSACTIONS : "denominates"

    ACCOUNTS ||--o{ TRANSACTIONS : "source_account"
    ACCOUNTS ||--o{ TRANSACTIONS : "destination_transfer"
    ACCOUNTS ||--o{ RECURRING_TRANSACTIONS : "account"

    CATEGORIES ||--o{ TRANSACTIONS : "classifies"
    CATEGORIES ||--o{ BUDGETS : "limits"
    CATEGORIES ||--o{ RECURRING_TRANSACTIONS : "classifies"

    CURRENCIES {
        string Code PK "e.g. USD, TRY"
        string Name "e.g. US Dollar"
        string Symbol "e.g. $, ₺"
        decimal RateToBase "1 unit = X USD"
        bool IsBase "Default base flag"
    }

    ACCOUNTS {
        int Id PK
        string Name "e.g. Cash Wallet"
        string Type "Cash | Bank | Card | Savings"
        string CurrencyCode FK
        decimal InitialBalance
        string ColorHex
        bool IsArchived
        datetime CreatedAt
    }

    CATEGORIES {
        int Id PK
        string Name
        string Type "Income | Expense"
        string ColorHex
        bool IsDefault
    }

    TRANSACTIONS {
        int Id PK
        string Type "Income | Expense | Transfer"
        decimal Amount
        string CurrencyCode FK
        decimal ExchangeRateSnapshot "Rate to base at entry"
        int AccountId FK
        int ToAccountId FK "Nullable (Transfers)"
        int CategoryId FK "Nullable (Transfers)"
        datetime Date
        string Description
        string Notes
        datetime CreatedAt
    }

    BUDGETS {
        int Id PK
        int CategoryId FK
        int Year
        int Month "1-12"
        decimal LimitAmount
        string CurrencyCode FK
        int AlertThresholdPercent "Default 80"
    }

    RECURRING_TRANSACTIONS {
        int Id PK
        string Title
        string Type "Income | Expense"
        decimal Amount
        string CurrencyCode FK
        int AccountId FK
        int CategoryId FK
        string Frequency "Daily | Weekly | Monthly | Yearly"
        datetime StartDate
        datetime NextDueDate
        datetime EndDate "Nullable"
        bool IsActive
    }

    SAVINGS_GOALS {
        int Id PK
        string Name
        decimal TargetAmount
        decimal CurrentAmount
        string CurrencyCode FK
        datetime TargetDate "Nullable"
        string Notes
        bool IsCompleted
    }

    DEBTS {
        int Id PK
        string PersonName
        string Direction "OwedByMe | OwedToMe"
        decimal TotalAmount
        decimal PaidAmount
        string CurrencyCode FK
        datetime DueDate "Nullable"
        string Notes
        bool IsSettled
    }

    SETTINGS {
        string Key PK
        string Value
    }
```

## 2. Balance Calculation Rules
Rather than mutating a cached balance column that can drift out of sync during edits or deletes, each account's current balance is computed directly from its transactions:

$$\text{Balance}(A) = A.\text{InitialBalance} + \sum \text{Income}(A) - \sum \text{Expense}(A) - \sum \text{TransferOut}(A) + \sum \text{TransferIn}(A)$$

## 3. Currency Conversion Formula
- `RateToBase` represents **how many base currency units (USD) equal 1 unit of this currency**:
  - `USD`: `RateToBase = 1.0` (1 USD = 1 USD)
  - `TRY`: `RateToBase = 0.029` (example manual rate — editable in the Currencies page)
- Converting `amount` from currency `F` to currency `T`:
  $$\text{Amount}_T = \frac{\text{Amount}_F \times F.\text{RateToBase}}{T.\text{RateToBase}}$$

## 4. Seeded Initial Data (Empty Start)
On first launch, `DatabaseInitializer` seeds **only**:
- **Currencies:** `USD` (`$`, base = true, rate = `1.0`), `TRY` (`₺`, base = false, rate = `0.029`)
- **Default Income Categories:** Salary, Freelance, Gift, Investment, Other Income
- **Default Expense Categories:** Food & Dining, Rent & Housing, Transport, Utilities, Health, Entertainment, Shopping, Education, Subscriptions, Other Expense
- **Default Settings:** `Theme = Dark`, `BaseCurrency = USD`, `LockEnabled = false`
- **No sample transactions or accounts** are inserted.
