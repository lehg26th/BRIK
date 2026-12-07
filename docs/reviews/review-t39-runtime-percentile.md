# Review OOP — T39 "% nhanh hơn" (F-30)

- Chế độ: **A — Review code**, chỉ các file vừa đổi của T39.
- Ngày: 2026-12-07. Người review: `oop-reviewer`.
- Đặc tả đối chiếu: `docs/specs/SRS.md` F-30 (GĐ-11).
- Bối cảnh: sắp đóng băng tính năng (10/12), nên chỉ đề xuất thay đổi khi lợi ích rõ hơn rủi ro (KISS/YAGNI).

## 1. Phạm vi

| Layer | File |
|---|---|
| Application | `BRIK.Application/Submissions/RuntimePercentile.cs`, `RuntimeRankCounts.cs`, `RuntimeComparisonDto.cs`, `SubmissionDetailDto.cs`, `SubmissionDetailQueries.cs`; `BRIK.Application/Abstractions/ISubmissionReadStore.cs` |
| Infrastructure | `BRIK.Infrastructure/Persistence/ReadStores/EfSubmissionReadStore.cs` |
| Web | `Submissions/Detail.aspx`, `Detail.aspx.cs`, `Detail.aspx.designer.cs`, `Common/SubmissionDisplay.cs`, `Content/css/submission-detail.css` |

Đọc thêm để hiểu ngữ cảnh: `BRIK.Application/BRIK.Application.csproj` (InternalsVisibleTo), `SubmissionConfiguration.cs` (index), các file test `BRIK.Tests/Application/Submissions/RuntimePercentileTests.cs`, `SubmissionRuntimeComparisonQueryTests.cs`, `SubmissionQueriesTests.cs`.

## 2. Kết quả `check-architecture.ps1`

```
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

- **Passed**, 1 warning. Warning nằm ở `Problems/Default.aspx:120`, **ngoài phạm vi T39** (không do thay đổi này gây ra), nhưng nên chuyển cho `security-auditor`/`feature-developer` xem riêng.
- Không có vi phạm ranh giới layer nào từ T39.

## 3. Kiểm tra riêng cho Web Forms

| Hạng mục | Kết quả | Bằng chứng |
|---|---|---|
| Code-behind chứa nghiệp vụ / truy vấn EF | **Không.** Trang chỉ gọi `_queries.GetByIdAsync` rồi bind. Luật đủ điều kiện và công thức % nằm ở Application. | `Submissions/Detail.aspx.cs:69`, `:105-106` |
| Bind entity lên control | **Không.** Chỉ bind `SubmissionDetailDto` / `RuntimeComparisonDto`. | `Detail.aspx.cs:86-117` |
| `Session` làm biến toàn cục | **Không dùng.** | toàn bộ `Detail.aspx.cs` |
| `static` field trong page | **Không.** Các method `static` trong page (`FormatBannerTitle`...) là hàm thuần, không giữ trạng thái. `SubmissionDisplay.VietnameseCulture` là `static readonly` lấy từ `CultureInfo.GetCultureInfo` (đối tượng read-only, cache sẵn) nên an toàn đa luồng. | `Common/SubmissionDisplay.cs:10` |
| Mã hóa đầu ra | `litRuntimeComparison` dùng `Mode="Encode"`. | `Submissions/Detail.aspx:100` |
| Async đúng quy ước | `RegisterAsyncTask(new PageAsyncTask(...))`, không `.Result/.Wait()`. | `Detail.aspx.cs:56`, `:62` |

## 4. Phát hiện (sắp xếp Cao → Thấp)

Không có phát hiện mức **Cao**.

---

### [Trung bình] M1 — Truy vấn đếm EF chỉ được kiểm bằng fake, chưa có test `Category=Database`
`BRIK.Infrastructure/Persistence/ReadStores/EfSubmissionReadStore.cs:102-121`

- **Vi phạm:** không phải vi phạm SOLID, mà là **khoảng trống kiểm chứng ở đúng chỗ chứa luật của tập so sánh**. Bộ lọc tập so sánh (cùng `ProblemId`, cùng `Language`, `Kind = Submit`, `Completed`, `Accepted`, có `RuntimeMs`, trừ bài đang xem) và phép "lớn hơn hẳn" (`s.RuntimeMs > runtimeMs`, dòng 114) chỉ tồn tại trong LINQ-to-Entities. Hai file test Application (`SubmissionRuntimeComparisonQueryTests.cs`, `SubmissionQueriesTests.cs`) dùng read store giả trả số đếm có sẵn, nên không chạm tới truy vấn này. `grep CountAcceptedRuntimeRankAsync` trong `BRIK.Tests` chỉ ra hai file fake đó.
- **Hậu quả:**
  - AC3 (runtime bằng nhau không tính) và AC4 (tập rỗng, trừ chính bài đang xem) của F-30 thực chất được hiện thực ở SQL, nhưng không có test tự động nào chứng minh. Nếu ai đó đổi `>` thành `>=` hoặc quên `s.Id != excludeSubmissionId`, toàn bộ unit test vẫn xanh.
  - Mẫu `GroupBy(s => 1)` + `g.Count(predicate)` được EF6 dịch sang SQL hợp lệ, nhưng đây là mẫu ít gặp; nếu hội đồng hỏi "sao biết nó chạy một round trip và đúng", hiện chỉ trả lời được bằng chạy tay.
- **Đề xuất:** giao `test-writer` thêm 1 test `Category=Database` dùng đúng dữ liệu của AC1/AC3/AC4 (không cần sửa code sản phẩm):

```csharp
[Fact]
[Trait("Category", "Database")]
public async Task CountAcceptedRuntimeRank_ExcludesCurrentAndCountsStrictlySlower()
{
    // Arrange: 1 problem, Python Submit AC runtimes 100, 110 (current), 110, 150, 80
    //          + 1 Run AC 200 ms, 1 Submit WA 300 ms, 1 C++ Submit AC 500 ms (phải bị loại)
    // Act
    RuntimeRankCounts counts = await store.CountAcceptedRuntimeRankAsync(
        currentId, problemId, Language.Python, 110, CancellationToken.None);
    // Assert: others = 4 (100, 110, 150, 80), slower = 1 (chỉ 150)
    Assert.Equal(4, counts.OthersCount);
    Assert.Equal(1, counts.SlowerCount);
}
```

---

### [Thấp] L1 — Flag argument `includeSourceCode` đọc khó ở nơi gọi
`Submissions/Detail.aspx.cs:69`, `BRIK.Application/Submissions/SubmissionDetailQueries.cs:32-35`, `BRIK.Application/Abstractions/ISubmissionReadStore.cs:14`

- **Vi phạm:** smell "Flag Argument" (một tham số `bool` đổi hành vi của method). Ở nơi gọi, `GetByIdAsync(GetSubmissionId(), !IsPostBack, cancellationToken)` không cho biết `!IsPostBack` nghĩa là gì nếu không mở chữ ký method. Ngoài ra `SourceCode == null` giờ mang hai nghĩa: "không có code" và "không tải code". Hiện trang tự chặn được nhờ chỉ đọc `SourceCode` khi `!IsPostBack` (`Detail.aspx.cs:114-117`).
- **Hậu quả:** khi đọc code dễ hiểu nhầm. Nếu sau này có trang khác gọi với `false` rồi hiển thị `SourceCode`, trang đó sẽ hiện mã nguồn rỗng mà không báo lỗi.
- **Đánh giá thiết kế của developer:** lựa chọn `bool` thay vì tách DTO trạng thái riêng (`SubmissionStatusDto` + method `GetStatusAsync`) là **chấp nhận được** ở thời điểm này. Tách DTO sẽ thêm 1 class, 1 method interface, 1 method read store và một nhánh bind riêng trong page, trong khi chỉ có đúng một nơi gọi. Overload 2 tham số (`SubmissionDetailQueries.cs:23-26`) giữ cho các test cũ và nơi gọi mặc định không phải đổi, đúng tinh thần OCP. Theo YAGNI, **không** đề xuất tách.
- **Đề xuất (rẻ, không đổi hành vi):** dùng named argument ở nơi gọi (C# 7.3 hỗ trợ), kèm một biến giải thích:

```csharp
// Detail.aspx.cs
bool isFirstLoad = !IsPostBack; // timer refresh does not re-read source code
var result = await _queries.GetByIdAsync(
    GetSubmissionId(), includeSourceCode: isFirstLoad, cancellationToken: cancellationToken);
```

---

### [Thấp] L2 — DTO đổi trạng thái sau khi tạo qua `internal AttachRuntimeComparison`
`BRIK.Application/Submissions/SubmissionDetailDto.cs:70-75`, gọi ở `SubmissionDetailQueries.cs:71`

- **Vi phạm (nhẹ):** DTO không còn bất biến hoàn toàn và có **temporal coupling**: giữa lúc Infrastructure tạo DTO (`EfSubmissionReadStore.cs:73`) và lúc Application gắn so sánh, `RuntimeComparison` luôn là `null`, kể cả với bài đủ điều kiện.
- **Vì sao vẫn chấp nhận được:**
  - `internal` + `InternalsVisibleTo` chỉ cho `BRIK.Tests` (`BRIK.Application.csproj:18`), nên **Web và Infrastructure không gọi được**. Chỉ use case `SubmissionDetailQueries` gắn được giá trị, nên tính đóng gói vẫn giữ được ở ranh giới assembly.
  - Phương án thay thế đều tốn hơn: thêm tham số thứ 19 vào constructor (vốn đã 18 tham số) thì Infrastructure phải truyền `null` vô nghĩa; còn tạo bản sao `WithRuntimeComparison(...)` thì phải chép 18 trường.
  - `null` ở đây có nghĩa rõ ràng và đã ghi trong XML doc ("null when the submission is not eligible"), và trang dùng đúng nghĩa đó (`Detail.aspx.cs:105`).
- **Đề xuất:** giữ nguyên. Nếu muốn chặn gọi hai lần, có thể thêm guard (không bắt buộc):

```csharp
internal void AttachRuntimeComparison(RuntimeComparisonDto comparison)
{
    if (RuntimeComparison != null) throw new InvalidOperationException("Runtime comparison already attached.");
    RuntimeComparison = comparison;
}
```

- Ghi chú ngoài phạm vi: constructor `SubmissionDetailDto` có 18 tham số (`SubmissionDetailDto.cs:8-26`), vượt ngưỡng "> 4 tham số" của skill. Đây là tình trạng **có từ trước T39**, chỉ có một nơi tạo, nên không đề xuất Parameter Object lúc này.

---

### [Thấp] L3 — `RuntimeComparisonDto` có public constructor cho phép tạo trạng thái mâu thuẫn
`BRIK.Application/Submissions/RuntimeComparisonDto.cs:8-12`, `:20-23`; tiêu thụ ở `Common/SubmissionDisplay.cs:100`

- **Vi phạm:** invariant "`OthersCount == 0` khi và chỉ khi `FasterThanPercent == null`" không được constructor bảo vệ. Ví dụ `new RuntimeComparisonDto(0, 50.0)` vẫn tạo được. Vì vậy web phải kiểm cả hai điều kiện: `comparison.IsFirstAcceptedInLanguage || !comparison.FasterThanPercent.HasValue` (`SubmissionDisplay.cs:100`). Hai điều kiện này trùng nghĩa.
- **Hậu quả:** nhỏ. Hiện chỉ `SubmissionDetailQueries.cs:71` tạo DTO này, và giá trị lấy thẳng từ `RuntimePercentile.Compute`, nên thực tế không thể mâu thuẫn. Điểm trừ chủ yếu là điều kiện thừa ở tầng hiển thị.
- **Đề xuất (tùy chọn):** đổi constructor thành `internal` (Web chỉ đọc, không cần tạo), hoặc cứ giữ như hiện tại. Không đáng sửa trước khi đóng băng.

---

### [Thấp] L4 — Luật đủ điều kiện được viết hai lần (Application và SQL)
`BRIK.Application/Submissions/RuntimePercentile.cs:14-20` và `EfSubmissionReadStore.cs:103-109`

- **Vi phạm:** trùng lặp tri thức (DRY). `IsEligible` (cho bài đang xem) và mệnh đề `Where` (cho tập so sánh) cùng mã hóa luật "Submit + Completed + Accepted + có RuntimeMs".
- **Vì sao chấp nhận được:** một bên chạy trên DTO trong bộ nhớ, một bên phải dịch sang SQL. Muốn dùng chung thì phải đưa `Expression<Func<Submission,bool>>` (Specification) vào Application. Với đúng hai chỗ dùng, làm vậy là thừa (YAGNI). Ngoài ra code chặt hơn đặc tả một chút: `Where` thêm `Status == Completed`, trong khi mục "Tập so sánh" của F-30 không ghi điều kiện này. Hai cách cho cùng kết quả vì chỉ bài `Completed` mới có verdict.
- **Đề xuất:** thêm một dòng comment ở `EfSubmissionReadStore.cs:102` trỏ tới `RuntimePercentile.IsEligible`/F-30 để người sửa sau biết phải đổi cả hai chỗ. Có thể bổ sung `Status = Completed` vào mục "Tập so sánh" trong SRS để đặc tả và code khớp nhau (việc của `spec-analyst`).

---

### [Thấp] L5 — Lần tải đầu tốn 3 round trip
`EfSubmissionReadStore.cs:28-54`, `:64-71`, `:102-117`

- **Quan sát:** lần tải đầu của một bài AC chạy 3 truy vấn: chi tiết, `SourceCode`, đếm. Khi timer refresh chỉ còn 1 truy vấn, cộng thêm truy vấn đếm ở đúng tick cuối, lúc bài chuyển sang `Completed`. Sau đó timer tắt (`Detail.aspx.cs:89`), nên truy vấn đếm **không** bị lặp lại mỗi 2 giây. Thiết kế này đúng.
- **Hậu quả:** không đáng kể với dữ liệu demo. Có thể gộp truy vấn `SourceCode` vào projection đầu bằng `SourceCode = includeSourceCode ? s.SourceCode : null`, nhưng cách tách hiện tại dễ đọc và dễ giải thích hơn.
- **Đề xuất:** giữ nguyên.

---

### [Thấp] L6 — `Bind` trong code-behind đã quá ngưỡng 30 dòng
`Submissions/Detail.aspx.cs:86-118` (33 dòng)

- T39 chỉ thêm 2 dòng (`:105-106`) và cả hai chỉ là gán UI. Method vẫn là chuỗi gán control, không có `if` nghiệp vụ. Nếu cần, có thể tách `BindRuntime(submission)` (gồm `litRuntime`, `phRuntimeComparison`, `litRuntimeComparison`) giống `BindLanguageIcon`. Không bắt buộc.

## 5. Điểm thiết kế tốt (điểm cộng)

1. **Tách luật thuần khỏi I/O đúng chỗ (SRP + testability).** `RuntimePercentile` là `static class` gồm hai hàm thuần, tất định, không phụ thuộc gì (`RuntimePercentile.cs:9-38`). Vì không có trạng thái và không có I/O, dùng `static` ở đây **không** làm giảm khả năng test: test gọi thẳng, không cần mock (`RuntimePercentileTests.cs`, 16 test). Đưa nó vào interface + DI chỉ thêm lớp trừu tượng không có biến thể thứ hai (YAGNI). Hàm còn tự kiểm tiền điều kiện (`:28-29`), làm tròn rõ ràng (`MidpointRounding.AwayFromZero`) và trả `null` thay cho phép chia cho 0.
2. **Phân tách "số thô" và "kết quả hiển thị".** `RuntimeRankCounts` (output của read store) và `RuntimeComparisonDto` (output của use case) là hai khái niệm khác nhau. Infrastructure chỉ đếm, Application quyết định công thức. Nhờ vậy đổi công thức, ví dụ tính cả runtime bằng nhau, không phải sửa SQL, và test Application chỉ cần fake trả về hai con số.
3. **Ranh giới layer và code-behind mỏng.** Trang không biết luật đủ điều kiện: nó chỉ hỏi `RuntimeComparison != null` (`Detail.aspx.cs:105`). Định dạng `vi-VN` ("75,0%") nằm ở `SubmissionDisplay` của web (`SubmissionDisplay.cs:93-108`), đúng tầng trình bày, nên Application không phụ thuộc văn hóa hiển thị. `EfSubmissionReadStore` là `internal sealed`, và đếm trong **một** round trip.
4. **Tối ưu polling hợp lý và an toàn.** `litSourceCode` có `EnableViewState="false"` (`Detail.aspx:157`) và chỉ được bind ở lần tải đầu, nên mã nguồn không bị đọc lại mỗi 2 giây, cũng không bị nhét vào ViewState. Overload cũ được giữ lại nên không làm hỏng test hiện có.
5. **Kiểm tra quyền giữ nguyên ở service.** Luồng mới chạy **sau** kiểm tra chủ sở hữu/Admin (`SubmissionDetailQueries.cs:45-50`). Người không có quyền không kích hoạt được truy vấn đếm, và không có kênh dò thông tin nào mới.

## 6. Kết luận và khuyến nghị trước khi đóng băng

| Mức | Số lượng | Hành động |
|---|---|---|
| Cao | 0 | — |
| Trung bình | 1 (M1) | Giao `test-writer` thêm 1 test `Category=Database` cho `CountAcceptedRuntimeRankAsync`. Không sửa code sản phẩm. |
| Thấp | 6 (L1–L6) | Chỉ nên làm L1 (named argument, 1 dòng) và comment của L4. Các mục còn lại giữ nguyên, ghi vào phần "đánh đổi thiết kế" của báo cáo nếu muốn. |

**Câu trả lời mẫu trước hội đồng.** Hỏi: "Sao dùng `bool` mà không tách DTO trạng thái?" Đáp: chỉ có một nơi gọi. Tách DTO sẽ thêm class, method interface và nhánh bind cho đúng một trường hợp. Overload giữ tương thích cũ, còn named argument làm nơi gọi tự giải thích. Nếu sau này có thêm màn hình chỉ cần trạng thái, lúc đó mới tách thành `SubmissionStatusDto` (đề xuất).
