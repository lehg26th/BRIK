---
name: dotnet-testing
description: Viết và chạy test xUnit 2 (net472, C# 7.3) cho BRIK — chọn loại test, thiết kế test case (phân vùng tương đương, giá trị biên, bảng chuyển trạng thái), unit test Domain/Application với fake, integration test EF6 trên LocalDB, test judge thật với toolchain cục bộ, checklist kiểm thử thủ công cho trang .aspx, đo coverage. Dùng khi người dùng nói "viết test", "unit test", "integration test", "test coverage", "TDD", "dotnet test", "test bị fail", "kiểm thử giao diện".
---

# Testing với xUnit (.NET Framework 4.7.2)

Tài nguyên:
- `references/test-templates.md` – csproj test, builder, test Domain/Application với fake (`FakeClock`, `FakeCurrentUser`, repository in-memory), hàm thuần, integration EF6 + LocalDB (rollback bằng `TransactionScope`), test judge thật (`Category=Judge`), mẫu checklist kiểm thử thủ công.

## Cấu trúc

```
BRIK.Tests/                 # SDK-style, net472, xUnit 2.x
  Domain/          # entity, value object, invariant — không mock gì
  Application/     # service với fake repository / NSubstitute
  Infrastructure/  # OutputNormalizer, PBKDF2, repository trên LocalDB [Category=Database]
  Judging/         # LocalProcessCodeRunner thật [Category=Judge]
  TestUtilities/   # builder, fake dùng chung
docs/testing/      # checklist kiểm thử thủ công cho trang .aspx
```
`BRIK.Tests` **không** tham chiếu project web `BRIK`. Project web kiểu cũ sẽ làm `dotnet test` lỗi, và code-behind vốn không nên chứa logic cần test.

## Bước 1 — Chọn loại test

| Đối tượng | Loại test | Phụ thuộc |
|---|---|---|
| Invariant, chuyển trạng thái, tính toán trong entity/value object | Unit (Domain) | Không gì cả |
| Điều phối trong service: phân quyền, NotFound, rate limit, gọi lưu | Unit (Application) | Fake repository + `FakeClock` + `FakeCurrentUser` |
| So sánh output, phân loại verdict, băm mật khẩu | Unit (hàm thuần) | Không |
| Truy vấn EF6, mapping, unique index, RowVersion | Integration `[Trait("Category","Database")]` | LocalDB |
| Chạy judge thật (Job Object, toolchain) | Integration `[Trait("Category","Judge")]` | `C:\brik-judge` đã setup |
| Trang `.aspx` (layout, validator, postback, UpdatePanel) | Kiểm thử thủ công theo checklist (tùy chọn: Selenium) | IIS Express |

Nguyên tắc kim tự tháp: nhiều unit test Domain/Application, ít integration, rất ít test Judge/UI.

## Bước 2 — Thiết kế test case (không chỉ happy path)

Áp dụng có hệ thống cho mỗi method:

1. **Phân vùng tương đương**: mỗi vùng hợp lệ/không hợp lệ có ≥ 1 test.
2. **Giá trị biên**: ngay tại, dưới và trên giới hạn. Ví dụ `Submission.MaxSourceLength = 65536`: test 0, 1, 65536 (ok), 65537 (lỗi), chuỗi toàn khoảng trắng.
3. **Bảng chuyển trạng thái**: mỗi cặp (trạng thái, hành động) hợp lệ và không hợp lệ:

| Từ \ Hành động | StartJudging | Complete | Requeue |
|---|---|---|---|
| Pending | → Running ✔ | ✘ DomainException | ✘ |
| Running | ✘ | → Completed ✔ | → Pending ✔ |
| Completed | ✘ | ✘ | ✘ |

   Bảng trên cho 9 test, viết bằng `[Theory]`.
4. **Phân quyền**: chủ sở hữu, user khác (phải ra NotFound, không lộ sự tồn tại), admin, chưa đăng nhập.
5. **Lỗi hạ tầng**: repository trả null, `SaveChangesAsync` ném exception: service xử lý ra sao.

## Bước 3 — Viết test

Quy ước:
- Tên: `Method_Scenario_ExpectedResult` (ví dụ `Complete_WhenAcceptedButNotAllPassed_Throws`).
- Arrange / Act / Assert, **một hành vi** mỗi test, không dùng `if/for` trong test.
- Dữ liệu test tạo qua **builder** (`new SubmissionBuilder().Running().Build()`), không lặp constructor dài.
- Fake viết tay cho repository (đơn giản, dễ đọc). Dùng NSubstitute khi cần kiểm tra tương tác (`uow.Received(1).SaveChangesAsync(...)`).
- Không phụ thuộc thời gian thực, thứ tự test, file hệ thống hay mạng (trừ test Database/Judge).
- Assertion dùng `Assert.*` của xUnit. Tránh FluentAssertions ≥ 8 (license thương mại).
- Async test trả `Task`, không `async void`. Dùng `CancellationToken.None`.
- Code test là **C# 7.3** (`LangVersion` 7.3 trong csproj).

Package (thêm khi dùng tới, chọn phiên bản mới nhất còn hỗ trợ `net472`):
```powershell
dotnet add BRIK.Tests package xunit --version 2.9.*
dotnet add BRIK.Tests package xunit.runner.visualstudio --version 2.8.*
dotnet add BRIK.Tests package Microsoft.NET.Test.Sdk
dotnet add BRIK.Tests package NSubstitute
dotnet add BRIK.Tests package coverlet.collector
```

## Bước 4 — Chạy & đọc kết quả

```powershell
dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"   # nhanh, chạy mọi lúc
dotnet test BRIK.Tests --filter "FullyQualifiedName~Submission"
dotnet test BRIK.Tests --filter "Category=Database"                     # cần LocalDB
dotnet test BRIK.Tests --filter "Category=Judge"                        # cần C:\brik-judge đã setup
dotnet test BRIK.Tests --collect:"XPlat Code Coverage" --results-directory ./TestResults
```
Nếu `dotnet test` lỗi vì thiếu targeting pack 4.7.2: cài *.NET Framework 4.7.2 targeting pack* qua Visual Studio Installer, hoặc thêm package `Microsoft.NETFramework.ReferenceAssemblies`.
Coverage report HTML (tùy chọn): `dotnet tool install -g dotnet-reportgenerator-globaltool`, sau đó
`reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:"TestResults/report" -reporttypes:Html`.

## Bước 5 — Kiểm thử thủ công trang .aspx

Với mỗi trang mới/sửa, viết `docs/testing/manual-checklist-<feature>.md` theo mẫu ở `test-templates.md` §7. Checklist phải bao gồm: hiển thị đúng dữ liệu, validator chặn input sai (cả khi tắt JavaScript), thông báo lỗi, phân quyền (mở URL khi chưa đăng nhập/sai role/sửa `?id=`), back/refresh sau postback (PRG), và nội dung có ký tự HTML (`<script>`) được mã hóa.

## Bước 6 — Khi test fail

1. Đọc thông báo lỗi và stack trace đầy đủ, chạy lại riêng test đó bằng `--filter`.
2. Xác định **code sai** hay **test sai** (kỳ vọng sai, setup thiếu), đối chiếu với đặc tả/AC.
3. Không sửa kỳ vọng của test chỉ để nó pass khi chưa chứng minh được test sai. Không chắc thì hỏi người dùng.
4. Không xóa/`Skip` test đang fail để báo "xong".
5. Test chập chờn (flaky): tìm nguồn không xác định (thời gian, thứ tự, static state, LocalDB dùng chung) và loại bỏ.

## Báo cáo

Luôn báo con số thật `Passed: X, Failed: Y, Skipped: Z`, liệt kê test fail kèm nguyên nhân. Báo coverage nếu được yêu cầu, và nêu rõ nhóm test nào chưa chạy (Database/Judge) cùng lý do.
