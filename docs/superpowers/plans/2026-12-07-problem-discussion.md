# Problem Discussion Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add per-problem Discussion (comments, 1-level replies, edit, soft-delete, BR-14 AC-only write gate, and quick-nav `#discussion` link) to `Problems/Detail.aspx` without modifying existing core logic.

**Architecture:** Additive-only layered implementation: `BRIK.Application/Comments/` (`ICommentService`, `CommentService`, `ICommentReadStore`, DTOs), `BRIK.Infrastructure/Persistence/ReadStores/EfCommentReadStore.cs`, and `BRIK/Controls/ProblemDiscussion.ascx` + `Content/css/problem-discussion.css` wired into `Problems/Detail.aspx(.cs)`, DI, and `BRIK.csproj`.

**Tech Stack:** .NET Framework 4.7.2, C# 7.3, Entity Framework 6.5.2, ASP.NET Web Forms, xUnit 2.x.

**Spec:** `docs/superpowers/specs/2026-12-07-problem-discussion-design.md`

## Global Constraints

- **C# 7.3 only** across all projects (no `record`, `init`, target-typed `new()`, `[]` collection expressions, switch expressions, `using var`, nullable reference types).
- **Additive-only**: Do NOT modify existing logic in `Comment.cs`, `User.cs`, `ProblemWorkspaceQueries.cs`, `SubmissionService.cs`, etc. Only add new files and minimal registration/wiring in `DependencyInjection.cs`, `BRIK.csproj`, and `Problems/Detail.aspx(.cs)`.
- **Security & Web Forms**: Use `<%#: %>` or `Literal Mode="Encode"` for all user-supplied text (never `<%= %>`); check `Page.IsValid` and `ICurrentUser` server-side; declare every new file and `runat="server"` control in `BRIK.csproj` and `.designer.cs`.

## Review Focus

- Unauthenticated or non-AC user attempting `CreateAsync` / `ReplyAsync` / `EditAsync` / `DeleteAsync` must be rejected server-side (BR-14).
- Replying to a reply (depth > 1) or replying to a deleted root comment must fail cleanly with `Result.Failure` instead of throwing an unhandled `DomainException`.
- Comments from Problem A must never appear on Problem B (`EfCommentReadStore.GetThreadAsync` filters strictly by `problemId`).
- Deleted root comment with active replies must display `"[đã xóa]"` while hiding its original body and action buttons; deleted root comment with no active replies must be excluded.
- Blank/whitespace or > 2000-char comment body must fail validation cleanly.

---

### Task 1: Application Layer — `ICommentReadStore`, DTOs, `ICommentService`, `CommentService` & Unit Tests

**Files:**
- Create: `BRIK.Application/Abstractions/ICommentReadStore.cs`
- Create: `BRIK.Application/Comments/CommentDtos.cs`
- Create: `BRIK.Application/Comments/CommentErrorCodes.cs`
- Create: `BRIK.Application/Comments/ICommentService.cs`
- Create: `BRIK.Application/Comments/CommentService.cs`
- Modify: `BRIK.Application/DependencyInjection.cs` (register `ICommentService -> CommentService`)
- Test: `BRIK.Tests/Application/CommentServiceTests.cs`

- [ ] **Step 1: Create `ICommentReadStore`, `CommentDtos`, `CommentErrorCodes`, `ICommentService`**
- [ ] **Step 2: Write unit tests in `BRIK.Tests/Application/CommentServiceTests.cs`** covering:
  - `CreateAsync` fails when unauthenticated, when problem missing/unpublished, when user has no AC (`HasAcceptedSubmitAsync == false`), when rate limited; succeeds when AC.
  - `ReplyAsync` fails when user has no AC, when replying to a reply (BR-15), when replying to a deleted root; succeeds when valid.
  - `EditAsync` fails when not author; succeeds when author.
  - `DeleteAsync` fails when not author and not admin; succeeds for author and for admin.
  - `GetThreadAsync` returns `CanComment == true` only when authenticated + AC, and computes `AuthorInitials`.
- [ ] **Step 3: Implement `CommentService`**
- [ ] **Step 4: Register `ICommentService` in `BRIK.Application/DependencyInjection.cs`**
- [ ] **Step 5: Run `dotnet test BRIK.Tests --filter "FullyQualifiedName~CommentServiceTests"` and verify PASS**

---

### Task 2: Infrastructure Layer — `EfCommentReadStore`

**Files:**
- Create: `BRIK.Infrastructure/Persistence/ReadStores/EfCommentReadStore.cs`
- Modify: `BRIK.Infrastructure/DependencyInjection.cs` (register `ICommentReadStore -> EfCommentReadStore`)

- [ ] **Step 1: Implement `EfCommentReadStore : ICommentReadStore`**
  - Query `_db.Comments.AsNoTracking()` joined with `_db.Users.AsNoTracking()` where `c.ProblemId == problemId`.
  - Group replies (`ParentId != null && !IsDeleted`) ordered by `CreatedAt ascending`.
  - Filter root comments (`ParentId == null`): include if `!IsDeleted || replies.Count > 0`, ordered by `CreatedAt descending`.
  - Replace body of deleted root comments with `"[đã xóa]"`.
  - `TotalCount` = count of all `!IsDeleted` comments (roots + replies) for that problem.
- [ ] **Step 2: Register `ICommentReadStore` in `BRIK.Infrastructure/DependencyInjection.cs`**

---

### Task 3: Web Forms UI — `ProblemDiscussion.ascx`, CSS, and `Problems/Detail.aspx` Wiring

**Files:**
- Create: `Controls/ProblemDiscussion.ascx`
- Create: `Controls/ProblemDiscussion.ascx.cs`
- Create: `Controls/ProblemDiscussion.ascx.designer.cs`
- Create: `Content/css/problem-discussion.css`
- Modify: `Problems/Detail.aspx` (add CSS link, `#discussion` breadcrumb link, `<uc:ProblemDiscussion>` below `.brik-split-layout`)
- Modify: `Problems/Detail.aspx.cs` (inject `ICommentService`, bind `ucDiscussion` with `ProblemId`)
- Modify: `Problems/Detail.aspx.designer.cs` (add `ucDiscussion` field)
- Modify: `BRIK.csproj` (declare new `.ascx`, `.cs`, `.designer.cs`, `.css`)

- [ ] **Step 1: Create `Content/css/problem-discussion.css`** matching MiniLeetCode card layout and BRIK theme variables.
- [ ] **Step 2: Create `Controls/ProblemDiscussion.ascx`, `.ascx.cs`, `.ascx.designer.cs`**
  - Header with total count + status badge (`Đã AC` / `Chưa AC` / `Chưa đăng nhập`).
  - New comment form (`CanComment == true`) with `TextBox`, `RequiredFieldValidator` (`ValidationGroup="NewComment"`), char counter, submit button.
  - Nested `Repeater` for root comments and 1-level replies with avatar initials, author name, `(Bạn)` badge, relative timestamp + `đã sửa`, encoded body, `Trả lời` / `Sửa` / `Xóa` buttons, inline reply box, inline edit box.
- [ ] **Step 3: Wire into `Problems/Detail.aspx`, `Detail.aspx.cs`, `Detail.aspx.designer.cs`, and `BRIK.csproj`**
- [ ] **Step 4: Build entire solution with MSBuild and run `dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"`**
