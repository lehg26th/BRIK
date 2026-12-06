# Admin Submissions Page (`/Admin/Submissions.aspx`) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the read-only Admin all-submissions page (`/Admin/Submissions.aspx`, `F-43`) with search, filters, pagination, navigation links from Admin sidebar/dashboard, and Admin breadcrumb support in `/Submissions/Detail.aspx`.

**Architecture:** Clean layered read query (`EfAdminSubmissionReadStore` -> `AdminSubmissionQueries` -> `Admin/Submissions.aspx`), reusing `AdminAuthorization.RequireAdmin`, `SubmissionDisplay`, `submissions-table.css` pills, and `Scripts/admin.js` `createPager`.

**Tech Stack:** .NET Framework 4.7.2, C# 7.3, ASP.NET Web Forms, EF6, Microsoft.Extensions.DependencyInjection, xUnit.

**Spec:** [docs/superpowers/specs/2026-12-06-admin-submissions-design.md](file:///D:/ASP.NET/coursework/BRIK/docs/superpowers/specs/2026-12-06-admin-submissions-design.md)

## Global Constraints
- Target `.NET Framework 4.7.2` and `C# 7.3` everywhere (no `record`, `init`, `[]`, `using var`, switch expressions, or nullable reference types).
- Keep Web Forms code-behind thin; never touch `AppDbContext` from web pages.
- Use `<%#: %>`, `<%: %>`, or `Literal Mode="Encode"` for all rendered values; never use `<%= %>`.
- Declare every new `.aspx`/`.cs`/`.designer.cs` in `BRIK.csproj`; keep `.designer.cs` fields matched to `runat="server"` `ID`s.
- Keep existing `AdminOverview` tests and `WebCompositionTests` passing.

## Review Focus
- Unauthorized (`Guest` or `User`) direct access to `/Admin/Submissions.aspx` or calling `AdminSubmissionQueries.GetSubmissionsAsync` returns `Forbidden` without touching the read store (`Admin/Submissions.aspx.cs` translates `Forbidden` to HTTP 404).
- Non-admin user opening `/Submissions/Detail.aspx?id=<ownId>&from=admin` must NOT see Admin links in the breadcrumb; only an authenticated Admin sees `Admin / Toàn bộ bài nộp`.
- `AdminSubmissionQueries.GetSubmissionsAsync` clamps `take <= 0` to `DefaultTake` (500) and `take > MaxTake` (1000) to `MaxTake`.
- Search matching in `Scripts/admin.js` handles `#12`, `12`, problem titles, and usernames with special characters safely via DOM `getAttribute` (no selector injection) and handles `Pending`/`Running` rows cleanly in verdict filtering.
- `Admin.Master` highlights `Toàn bộ bài nộp` when on `/Admin/Submissions.aspx` and `Admin/Default.aspx` footer card navigates to `/Admin/Submissions.aspx`.

---

### Task 1: Application DTO, Interfaces, Queries, and Unit Tests

**Files:**
- Create: `BRIK.Application/Admin/AdminSubmissionListItemDto.cs`
- Create: `BRIK.Application/Abstractions/IAdminSubmissionReadStore.cs`
- Create: `BRIK.Application/Admin/IAdminSubmissionQueries.cs`
- Create: `BRIK.Application/Admin/AdminSubmissionQueries.cs`
- Modify: `BRIK.Application/DependencyInjection.cs`
- Create: `BRIK.Tests/Application/Admin/AdminSubmissionQueriesTests.cs`

**Interfaces:**
- Produces:
  - `AdminSubmissionListItemDto` (properties: `Id`, `UserId`, `UserName`, `ProblemId`, `ProblemTitle`, `ProblemSlug`, `Language`, `Kind`, `Status`, `Verdict`, `PassedTests`, `TotalTests`, `RuntimeMs`, `CreatedAt`)
  - `IAdminSubmissionReadStore.GetSubmissionsAsync(int take, CancellationToken cancellationToken)` returning `Task<IReadOnlyList<AdminSubmissionListItemDto>>`
  - `IAdminSubmissionQueries.GetSubmissionsAsync(int take, CancellationToken cancellationToken)` returning `Task<Result<IReadOnlyList<AdminSubmissionListItemDto>>>`
  - `AdminSubmissionQueries` (`DefaultTake = 500`, `MaxTake = 1000`)

- [ ] **Step 1: Write failing unit tests in `BRIK.Tests/Application/Admin/AdminSubmissionQueriesTests.cs`**

Test cases:
1. `Constructor_NullCurrentUser_ThrowsArgumentNullException`
2. `Constructor_NullReadStore_ThrowsArgumentNullException`
3. `GetSubmissionsAsync_WhenRegularUser_ReturnsForbiddenWithoutCallingStore`
4. `GetSubmissionsAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore`
5. `GetSubmissionsAsync_WhenUnauthenticatedEvenWithIsAdminTrue_ReturnsForbiddenWithoutCallingStore`
6. `GetSubmissionsAsync_WhenAdmin_CallsStoreWithClampedTake` (`[Theory]` with `0 -> 500`, `-5 -> 500`, `200 -> 200`, `5000 -> 1000`)
7. `GetSubmissionsAsync_WhenAdmin_ReturnsListAndForwardsCancellationToken`

- [ ] **Step 2: Run tests to verify compilation fails (RED)**

Run: `dotnet test BRIK.Tests --filter "FullyQualifiedName~AdminSubmissionQueriesTests"`
Expected: FAIL (missing `AdminSubmissionListItemDto`, `IAdminSubmissionReadStore`, `IAdminSubmissionQueries`, `AdminSubmissionQueries`).

- [ ] **Step 3: Implement DTO, interfaces, `AdminSubmissionQueries`, and register in `BRIK.Application/DependencyInjection.cs`**

- [ ] **Step 4: Run tests to verify GREEN**

Run: `dotnet test BRIK.Tests --filter "FullyQualifiedName~AdminSubmissionQueriesTests"`
Expected: PASS (all `AdminSubmissionQueriesTests` pass).

---

### Task 2: Infrastructure ReadStore, DI Registration, and Database Integration Tests

**Files:**
- Create: `BRIK.Infrastructure/Persistence/ReadStores/EfAdminSubmissionReadStore.cs`
- Modify: `BRIK.Infrastructure/DependencyInjection.cs`
- Modify: `BRIK.Tests/Infrastructure/WebCompositionTests.cs`
- Create: `BRIK.Tests/Infrastructure/Persistence/EfAdminSubmissionReadStoreTests.cs`

**Interfaces:**
- Consumes: `IAdminSubmissionReadStore`, `AdminSubmissionListItemDto`, `IAdminSubmissionQueries`
- Produces: `EfAdminSubmissionReadStore` implementing `IAdminSubmissionReadStore`

- [ ] **Step 1: Write failing tests in `BRIK.Tests/Infrastructure/WebCompositionTests.cs` and `BRIK.Tests/Infrastructure/Persistence/EfAdminSubmissionReadStoreTests.cs`**

Tests:
- `WebCompositionTests.Scope_ResolvesEverythingPagesNeed`: assert `IAdminSubmissionReadStore` and `IAdminSubmissionQueries` resolve.
- `EfAdminSubmissionReadStoreTests`:
  1. `GetSubmissionsAsync_ReturnsAllUsersSubmissionsIncludingRunAndSubmitOrderedNewestFirst`: seed 2 users, 2 problems (including `Draft` or `Published`), `Submit` + `Run`, `Completed` + `Pending` submissions -> verify all returned with `UserName`, `ProblemTitle`, `ProblemSlug`, ordered by `CreatedAt desc, Id desc`.
  2. `GetSubmissionsAsync_RespectsTakeLimit`: seed 3 submissions, pass `take: 2`, verify 2 newest returned.
  3. `GetSubmissionsAsync_WhenNoMatchingRows_ReturnsEmptyReadOnlyList` or DI resolution test via `AdminSubmissionQueries`.

- [ ] **Step 2: Run tests to verify RED**

Run: `dotnet test BRIK.Tests --filter "FullyQualifiedName~WebCompositionTests|FullyQualifiedName~EfAdminSubmissionReadStoreTests"`
Expected: FAIL (missing `EfAdminSubmissionReadStore`).

- [ ] **Step 3: Implement `EfAdminSubmissionReadStore` and register in `BRIK.Infrastructure/DependencyInjection.cs`**

- [ ] **Step 4: Run tests to verify GREEN**

Run: `dotnet test BRIK.Tests --filter "FullyQualifiedName~WebCompositionTests|FullyQualifiedName~EfAdminSubmissionReadStoreTests"`
Expected: PASS.

---

### Task 3: Web Page `/Admin/Submissions.aspx`, Navigation Updates, JS Filter/Pager, and Detail Breadcrumb

**Files:**
- Create: `Admin/Submissions.aspx`
- Create: `Admin/Submissions.aspx.cs`
- Create: `Admin/Submissions.aspx.designer.cs`
- Modify: `BRIK.csproj`
- Modify: `Admin/Admin.Master`
- Modify: `Admin/Admin.Master.cs`
- Modify: `Admin/Admin.Master.designer.cs`
- Modify: `Admin/Default.aspx`
- Modify: `Submissions/Detail.aspx`
- Modify: `Submissions/Detail.aspx.cs`
- Modify: `Submissions/Detail.aspx.designer.cs`
- Modify: `Scripts/admin.js`
- Modify: `Content/css/admin.css`
- Create: `docs/testing/manual-checklist-admin-submissions.md`
- Modify: `docs/testing/manual-checklist-admin-overview.md`

**Interfaces:**
- Consumes: `IAdminSubmissionQueries`, `AdminSubmissionListItemDto`, `SubmissionDisplay`

- [ ] **Step 1: Create `Admin/Submissions.aspx`, `Admin/Submissions.aspx.cs`, `Admin/Submissions.aspx.designer.cs` and register in `BRIK.csproj`**
  - `Async="true"`, `AdminHead` includes `submissions-table.css`.
  - Toolbar with search (`txtSearchSubs`), refresh (`[data-adm-refresh="true"]`), selects (`selSubLang`, `selSubVerdict`, `selSubKind`), badge `subCountBadge`.
  - Repeater `rptSubmissions` with `EnableViewState="false"` and `ItemType="BRIK.Application.Admin.AdminSubmissionListItemDto"`, action link `~/Submissions/Detail.aspx?id={Id}&from=admin`.
  - Code-behind checks `result.IsFailure` (`ErrorType.Forbidden` -> `HttpException(404)`), binds Repeater or `pnlNoSubmissions`.

- [ ] **Step 2: Update `Admin/Admin.Master*`, `Admin/Default.aspx`, `Submissions/Detail.aspx*`**
  - Enable `lnkNavSubmissions` in `Admin/Admin.Master` and `isSubmissionsSection` in `Admin/Admin.Master.cs`.
  - Replace `"Sẽ có ở bản sau"` in `Admin/Default.aspx` card 3 footer with link `Xem bài nộp` -> `~/Admin/Submissions.aspx`.
  - Update `Submissions/Detail.aspx*` to support `?from=admin` when user is authenticated Admin (`Trang chủ / Admin / Toàn bộ bài nộp / Chi tiết bài nộp`).

- [ ] **Step 3: Add `initSubmissionsPage()` in `Scripts/admin.js` and submission-specific admin styling in `Content/css/admin.css`**
  - Search by `#id`, `id`, problem title, or username; filter by language (`CSharp`/`Cpp`/`Python`), verdict (`Pending` for non-completed, exact `Verdict` enum name otherwise), and kind (`Submit`/`Run`).
  - Wire `createPager` with `tableId: 'tblSubmissions'`, `rowSelector: '.adm-sub-row'`, `pagerId: 'subPager'`, `noMatchId: 'subNoMatch'`, `countBadgeId: 'subCountBadge'`.

- [ ] **Step 4: Add manual checklist `docs/testing/manual-checklist-admin-submissions.md` and update `docs/testing/manual-checklist-admin-overview.md` row 5**

- [ ] **Step 5: Run full verification (MSBuild, all unit tests, AdminSubmission DB tests, architecture check, security scan, graphify update)**

Run:
- MSBuild `BRIK.slnx /restore /p:RestorePackagesConfig=true /p:Configuration=Debug /v:minimal`
- `dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database" --no-build`
- `dotnet test BRIK.Tests --filter "FullyQualifiedName~EfAdminSubmissionReadStoreTests" --no-build`
- `powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1`
- `powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1`
- `graphify update .`

- [ ] **Step 6: Self-review / fresh-context review across full diff, fix any findings, re-verify, and commit**
