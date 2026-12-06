# Admin Submissions Overview (`/Admin/Submissions.aspx`) Design

**Date:** 2026-12-06
**Status:** Approved by user (Option 1 — Read-only F-43)
**Requirements:** `F-43`, `F-28`, `NF-24`, `NF-25`, `Q-19` (scoped to filters only; no delete/rejudge)

## Intent & Why

Enable Admins to monitor all user submissions across the platform at `/Admin/Submissions.aspx`, completing the `"Toàn bộ bài nộp"` section currently stubbed as `"Sẽ có ở bản sau"` in [Admin.Master](file:///D:/ASP.NET/coursework/BRIK/Admin/Admin.Master#L90-L95) and [Admin/Default.aspx](file:///D:/ASP.NET/coursework/BRIK/Admin/Default.aspx#L75-L77).

## Approaches Considered

1. **Option 1 — Read-only listing, filters, pagination & detail link (Chosen):** Follows `F-43` strictly. Preserves all submission history so user profile stats, leaderboard rankings, and overview metrics cannot drift, avoids needing an audit log (`F-45 Won't`), and allows `EnableViewState="false"` on the table Repeater.
2. **Option 2 — Add Delete action (like `BRIK-git`):** Would mutate `Submissions`, altering user solved/acceptance statistics without audit logging. Rejected.
3. **Option 3 — Add Rejudge action (`Q-19`):** Would require queue state reset semantics and `JudgeWorker` concurrency handling beyond current scope. Rejected.

## Scope & Architecture

### 1. Application Layer (`BRIK.Application`)
- `AdminSubmissionListItemDto` (`BRIK.Application/Admin/AdminSubmissionListItemDto.cs`): `Id`, `UserId`, `UserName`, `ProblemId`, `ProblemTitle`, `ProblemSlug`, `Language`, `Kind`, `Status`, `Verdict`, `PassedTests`, `TotalTests`, `RuntimeMs`, `CreatedAt`.
- `IAdminSubmissionReadStore` (`BRIK.Application/Abstractions/IAdminSubmissionReadStore.cs`): `Task<IReadOnlyList<AdminSubmissionListItemDto>> GetSubmissionsAsync(int take, CancellationToken cancellationToken)`.
- `IAdminSubmissionQueries` & `AdminSubmissionQueries` (`BRIK.Application/Admin/`): verifies `AdminAuthorization.RequireAdmin(_currentUser)` before calling read store; clamps `take` (`DefaultTake = 500`, `MaxTake = 1000`, `take < 1 -> DefaultTake`, `take > MaxTake -> MaxTake`).
- Register `IAdminSubmissionQueries` -> `AdminSubmissionQueries` in `BRIK.Application/DependencyInjection.cs`.

### 2. Infrastructure Layer (`BRIK.Infrastructure`)
- `EfAdminSubmissionReadStore` (`BRIK.Infrastructure/Persistence/ReadStores/EfAdminSubmissionReadStore.cs`): `AsNoTracking()` join across `Submissions`, `Problems`, and `Users`, ordered `CreatedAt descending, Id descending`, `.Take(safeTake)`.
- Register `IAdminSubmissionReadStore` -> `EfAdminSubmissionReadStore` in `BRIK.Infrastructure/DependencyInjection.cs`.

### 3. Web UI & Navigation (`BRIK`)
- `Admin/Submissions.aspx` (+ `.cs`, `.designer.cs`, declared in `BRIK.csproj`):
  - `Async="true"`, injects `IAdminSubmissionQueries`, sets breadcrumb `Toàn bộ bài nộp` under parent `Hệ thống` (`~/Admin/Submissions.aspx`).
  - Returns HTTP 404 on `ErrorType.Forbidden`; displays `.adm-alert--danger` on unexpected query failure.
  - Toolbar: search by `#ID`, problem title, or username (`txtSearchSubs`), refresh button (`[data-adm-refresh]`), dropdown filters for Language (`CSharp`, `Cpp`, `Python`), Verdict/Status (`ac`, `wa`, `pending`, plus exact verdict matching or unified state + verdict matching — specifically match exact `Verdict` enum names or `Pending` for `Status != Completed` so Admins can filter `WrongAnswer`, `TimeLimitExceeded`, `MemoryLimitExceeded`, `RuntimeError`, `CompilationError`, `Accepted`, and `Pending`), and Kind (`Submit`, `Run`), plus count badge `subCountBadge`.
  - Table (`EnableViewState="false"` on `rptSubmissions`): columns `#ID`, `Bài tập` (link to `/Problems/Detail.aspx?slug=`), `Người dùng`, `Loại`, `Ngôn ngữ`, `Kết quả` (`.verdict-pill` + `SubmissionDisplay`), `Test cases`, `Thời gian`, `Thời điểm`, `Thao tác` (**Chi tiết** link to `/Submissions/Detail.aspx?id={Id}&from=admin`).
  - Client-side paging (`createPager`, 10 default, 5/10/20/50 page size) in `Scripts/admin.js` (`initSubmissionsPage`).
  - Reuses `Content/css/submissions-table.css` in `AdminHead` for `.verdict-pill`, `.sub-kind-pill`, `.sub-lang-pill`, `.sub-prob-link`, and `.adm-*` styles from `admin.css`.
- Navigation integration:
  - `Admin/Admin.Master` (+ `.cs`, `.designer.cs`): replace disabled `Toàn bộ bài nộp` span with `<a id="lnkNavSubmissions" runat="server" class="adm-nav-link" href="~/Admin/Submissions.aspx" title="Toàn bộ bài nộp">...</a>` and mark active in `Page_PreRender`.
  - `Admin/Default.aspx`: replace `"Sẽ có ở bản sau"` muted text in the Submissions stat card footer with `<a href="<%: ResolveUrl("~/Admin/Submissions.aspx") %>" class="adm-stat-card__link"><span>Xem bài nộp</span><i data-lucide="arrow-up-right" aria-hidden="true"></i></a>`.
  - `Submissions/Detail.aspx` (+ `.cs`, `.designer.cs`): support `?from=admin` breadcrumb (`Trang chủ / Admin / Toàn bộ bài nộp / Chi tiết bài nộp`) **only when the current user is an Admin** (`Context.User.IsInRole("Admin")` / authenticated), falling back to standard history breadcrumb for non-admin users.

### 4. Security, Accessibility & Constraints
- C# 7.3 across all projects, `.designer.cs` fields aligned, `BRIK.csproj` updated.
- All outputs encoded via `<%#: %>`, `<%: %>`, or `Literal Mode="Encode"`.
- Zero direct `DbContext` usage in Web Forms code-behind; Admin role checked at `Web.config`, `Admin.Master`, and `AdminSubmissionQueries`.

### 5. Non-goals
- No submission delete button, no rejudge button, no server-side SQL pagination beyond `DefaultTake = 500` cap.

### 6. Verification
- Unit tests (`AdminSubmissionQueriesTests`, `WebCompositionTests`) + DB integration tests (`EfAdminSubmissionReadStoreTests`).
- Manual test checklist (`docs/testing/manual-checklist-admin-submissions.md`, update `manual-checklist-admin-overview.md` row 5).
- Full MSBuild, `dotnet test` (unit + AdminSubmission DB tests), `check-architecture.ps1`, `security-scan.ps1`, and `graphify update .`.
