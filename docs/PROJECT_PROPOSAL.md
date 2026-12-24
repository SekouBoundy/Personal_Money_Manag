# Project Proposal: Adaptive Business Money Manager (WinForms)

## 1. Executive Summary
**Business Money Manager** is a pure **C# Windows Forms (`.NET`)** desktop application designed to help small-to-medium businesses, agencies, retail stores, and freelancers manage their finances from a single, customizable workspace.

Unlike static personal finance trackers, the application adapts its interface to the user's business model during a guided **Onboarding Wizard**, connects to a **real remote relational database** via **Entity Framework Core**, and includes an integrated **AI Financial Advisor** that analyzes real company records to answer questions and help solve cashflow, expense, and profitability problems.

---

## 2. Problem Statement
1. **Manual Entry Fatigue:** Traditional trackers expect users to type every expense by hand, which leads to abandoned tracking.
2. **One-Size-Fits-All UI:** A retail store (needing COGS/inventory & POS imports) and a consulting agency (needing client retainers & invoices) have different workflows, yet most apps force the same rigid layout.
3. **Disconnected Data & Lack of Insight:** Raw transaction tables do not tell a business owner *why* profit dropped, *which* client invoices are overdue, or *whether* they can afford a new hire.

---

## 3. Core Objectives & Technical Constraints
- **100% Native WinForms Desktop App:** Built strictly with C# Windows Forms (`*.Designer.cs`, `UserControl`s, GDI+ custom charts) for full Visual Studio drag-and-drop Designer compatibility.
- **Adaptive & Customizable UI:**
  - First-run **Business Onboarding Wizard** (`OnboardingForm`) asks about business type, primary currency, tax/VAT rate, and needed modules.
  - **Dynamic Workspace:** `MainForm` shows/hides sidebar modules and `DashboardControl` toggles/reorders KPI cards and charts based on `WorkspaceConfig`.
  - Users can customize modules, categories (Chart of Accounts), and dashboard widgets at any time.
- **Real Remote Database:**
  - Uses **Entity Framework Core** connected to a live relational database (**PostgreSQL**, **SQL Server**, or **MySQL** — configurable via connection string) with user login and company-level data isolation (`CompanyId`).
- **Built-in AI Financial Agent:**
  - Docked/tabbed **AI Advisor** inside WinForms (`AiAdvisorControl`).
  - Users describe a financial problem in plain language; `AiAdvisorService` queries real EF Core database aggregates (P&L, top expenses, overdue invoices, cash runway) and calls an LLM API via `HttpClient` to provide grounded, data-backed recommendations.

---

## 4. Adaptive Business Presets
| Business Preset | Pre-Loaded Chart of Accounts | Highlighted Modules |
| :--- | :--- | :--- |
| **General Small Business** | Sales, Payroll, Rent, Utilities, Marketing, Supplies | Executive Dashboard, Ledger, Invoices & Bills, Budgets |
| **Retail / Store** | POS Sales, Inventory / COGS, Packaging, Shipping | Bank/POS CSV Import, COGS Tracking, Supplier Bills |
| **Agency / Consulting** | Client Retainers, Project Fees, Subcontractors, SaaS | Client Invoices (A/R), Project Budgets, Recurring Retainers |
| **Freelance / Solo** | Service Income, Equipment, Home Office, Tax Reserve | Quick Entry, Tax/VAT Summary, Client Invoices |
| **Custom** | User-defined categories & modules | Fully user-selected sidebar & KPI widgets |

---

## 5. System Architecture
- **Presentation Layer (WinForms):**
  - `LoginForm` & `OnboardingForm` (authentication + business setup)
  - `MainForm` (dynamic sidebar shell + docked AI Advisor toggle)
  - Modular `UserControl`s: `DashboardControl` (GDI+ charts), `TransactionsControl`, `InvoicesControl` (A/R & A/P), `AccountsControl`, `BudgetsControl`, `RecurringControl`, `CategoriesControl`, `CurrenciesControl`, `ImportExportControl`, `AiAdvisorControl`, `SettingsControl`
- **Service Layer (C#):**
  - `AuthService` (salted PBKDF2-SHA256 password hashing & session context)
  - `WorkspaceService` (loads/saves `WorkspaceConfig` for adaptive UI)
  - `FinanceService` (P&L, cashflow, multi-currency conversion, invoice status)
  - `AiAdvisorService` (queries DB summaries & communicates with LLM API over `HttpClient`)
  - `RecurringService` (auto-generates scheduled retainers, payroll, and fixed bills)
  - `CsvExcelService` (bulk bank/POS statement import with auto-categorization + `.xlsx` P&L export via `ClosedXML`)
- **Data Layer (EF Core + Remote RDBMS):**
  - `AppDbContext` with migrations targeting the live remote database.

---

## 6. Key Database Entities
- `UserAccount` (`Id`, `Email`, `PasswordHash`, `Role`, `CompanyId`)
- `CompanyProfile` (`Id`, `Name`, `BusinessType`, `BaseCurrency`, `DefaultTaxRate`)
- `WorkspaceConfig` (`Id`, `CompanyId`, `EnabledModulesJson`, `DashboardWidgetsJson`, `Theme`)
- `Account` (`Id`, `CompanyId`, `Name`, `Type` [Bank/Card/Cash/TaxReserve], `CurrencyCode`, `Balance`)
- `Category` (`Id`, `CompanyId`, `Name`, `Kind` [Revenue/COGS/OPEX], `ColorHex`)
- `Transaction` (`Id`, `CompanyId`, `AccountId`, `CategoryId`, `Type`, `Amount`, `TaxAmount`, `VendorOrClient`, `ReferenceNo`, `Date`)
- `Invoice` (`Id`, `CompanyId`, `Direction` [Receivable/Payable], `PartyName`, `Amount`, `DueDate`, `Status`)
- `Budget`, `RecurringRule`, `CurrencyRate`, `AiChatMessage`

---

## 7. Security & Reliability
- **Authentication:** Salted PBKDF2-SHA256 password hashing; all queries scoped by `CompanyId`.
- **Database Transport:** Encrypted TLS connection string stored outside source control (`appsettings.json` / user secrets).
- **AI Privacy & Guardrails:** Only aggregated financial summaries and relevant line-item context are sent to the AI API; API keys are never hardcoded.
- **Graceful Degradation:** Clear status indicators if the remote database or AI API is temporarily unreachable.

---

## 8. Implementation Roadmap
1. **Phase 1 — UI/UX Design (Figma, Light Mode):** Finalize Onboarding Wizard, Executive Dashboard + AI Advisor panel, Invoices (A/R & A/P), and Customize Workspace screens.
2. **Phase 2 — Database & Auth Foundation:** Configure EF Core for the remote database, implement `LoginForm`, `OnboardingForm`, and `WorkspaceConfig`.
3. **Phase 3 — Adaptive Business Modules:** Upgrade `MainForm`, `DashboardControl`, `TransactionsControl`, `InvoicesControl`, and `BudgetsControl` to respond to `WorkspaceConfig`.
4. **Phase 4 — AI Financial Advisor & Smart Import:** Implement `AiAdvisorService` + `AiAdvisorControl` and bank/POS CSV auto-categorization + `.xlsx` P&L export.
5. **Phase 5 — Testing & Defense:** End-to-end testing, sample business datasets, and final documentation.
