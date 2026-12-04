# Review thiết kế T26: JudgeService + Template Method (chế độ A)

- **Phạm vi:** `BRIK.Application/Judging/` gồm `IJudgeService.cs`, `JudgeService.cs`, `JudgeTemplate.cs`, `SubmitJudge.cs`, `RunJudge.cs`, `JudgeOutcome.cs`, `JudgeServiceCollectionExtensions.cs`.
- **Đọc thêm để hiểu ngữ cảnh:** `ICodeRunner`, `ISandboxSession`, `RunResult`, `OutputComparer`, `Submission.Complete`, `Problem.TestCases/SampleTests/Publish`, `IProblemRepository`, `ProblemRepository`, `UnitOfWork`.
- **Quyết định đã chốt (không chấm lại):** Template Method với một hook `SelectTests`. So sánh output không làm hook (Q-32). Chọn template bằng `switch` (KISS). Lỗi dự kiến trả `JudgeOutcome.InternalError`.
- **Kiểm tra ranh giới layer:** `check-architecture.ps1` cho kết quả **PASSED (1 warning)**. Warning duy nhất nằm ở `Problems\Default.aspx:120` (`<%# %>` chưa encode), không thuộc T26.

## 1. Kết luận nhanh

Thiết kế **đạt và bảo vệ được trước hội đồng**. Template Method được cài đúng bản chất: thuật toán bất biến nằm trong method không virtual, chỉ có một hook trừu tượng, các lớp con `sealed` và chỉ khác nhau đúng ở điểm khác biệt thật (F-22). Không có phát hiện mức **Cao**. Ba điểm nên cải thiện là độ dài `JudgeTemplate.JudgeAsync`, việc dùng repository "ForUpdate" cho một luồng chỉ đọc, và nội dung log `ex.ToString()`.

## 2. Sơ đồ lớp (các class thật sự tồn tại)

```mermaid
classDiagram
    direction LR
    class IJudgeService {
        <<interface>>
        +JudgeAsync(submissionId, ct) Task
    }
    class JudgeService {
        <<sealed>>
        -ISubmissionRepository _submissions
        -IProblemRepository _problems
        -ICodeRunner _runner
        -IJudgeProgramBuilder _programBuilder
        -FunctionSignatureParser _signatureParser
        -IUnitOfWork _unitOfWork
        -IClock _clock
        +JudgeAsync(submissionId, ct) Task
        ~CreateTemplate(kind) JudgeTemplate
        -RunTemplateAsync(submission, problem, ct) Task~JudgeOutcome~
        -Complete(submission, outcome) void
    }
    class JudgeTemplate {
        <<abstract>>
        +MaxOutputBytes int$
        +JudgeAsync(submission, problem, ct) Task~JudgeOutcome~
        #SelectTests(problem)* IEnumerable~TestCase~
        ~Classify(run, expected, returnType)$ Verdict?
    }
    class SubmitJudge {
        <<sealed>>
        #SelectTests(problem) IEnumerable~TestCase~
    }
    class RunJudge {
        <<sealed>>
        #SelectTests(problem) IEnumerable~TestCase~
    }
    class JudgeOutcome {
        <<sealed>>
        +Accepted(total, runtimeMs)$
        +Failed(verdict, passed, total, runtimeMs, failedSampleOrder)$
        +CompilationError(total, compileOutput)$
        +InternalError(diagnostic)$
    }
    class ICodeRunner { <<interface>> }
    class ISandboxSession { <<interface>> }
    class IJudgeProgramBuilder { <<interface>> }
    class OutputComparer { <<static>> }

    IJudgeService <|.. JudgeService
    JudgeTemplate <|-- SubmitJudge
    JudgeTemplate <|-- RunJudge
    JudgeService ..> JudgeTemplate : creates (switch on Kind)
    JudgeService ..> JudgeOutcome
    JudgeTemplate ..> JudgeOutcome : returns
    JudgeTemplate --> ICodeRunner
    JudgeTemplate --> IJudgeProgramBuilder
    ICodeRunner ..> ISandboxSession : StartAsync
    JudgeTemplate ..> OutputComparer : Classify
```

## 3. Sơ đồ tuần tự (luồng thật trong code)

```mermaid
sequenceDiagram
    participant W as JudgeWorker
    participant S as JudgeService
    participant T as JudgeTemplate (SubmitJudge/RunJudge)
    participant R as ICodeRunner / ISandboxSession
    participant D as Submission (Domain)
    participant U as IUnitOfWork
    W->>S: JudgeAsync(id, ct)
    S->>S: load Submission (skip nếu null / không Running)
    S->>S: load Problem (skip nếu null)
    S->>S: CreateTemplate(submission.Kind)
    S->>T: JudgeAsync(submission, problem, ct)
    T->>T: Parse signature → SelectTests (hook) → Build program
    T->>R: StartAsync → CompileAsync
    loop mỗi test theo Order
        T->>R: RunAsync(input)
        T->>T: Classify (TLE → MLE → RE → WA)
    end
    T-->>S: JudgeOutcome (hoặc exception → S đổi thành InternalError)
    S->>D: Complete(...) (DomainException → Complete(InternalError))
    S->>U: SaveChangesAsync (dispatch SubmissionJudgedEvent)
```

## 4. Điểm làm tốt (điểm cộng)

| # | Điểm tốt | Bằng chứng | Vì sao đáng giá |
|---|---|---|---|
| G1 | **Template Method đúng bản chất.** Method khung không virtual, hook `protected abstract`, lớp con `sealed`, constructor base `protected`. | `JudgeTemplate.cs:49`, `:110`; `SubmitJudge.cs:8`; `RunJudge.cs:8`; `JudgeTemplate.cs:34` | Lớp con không thể đổi thứ tự bước hay bỏ bước chấm. Luật BR-11/BR-12 chỉ có một bản. Mỗi lớp con chỉ 1 dòng logic, nên rất dễ giải thích trước giảng viên. |
| G2 | **Hook đặt đúng chỗ khác biệt thật, không "hook cho có".** So sánh output được giữ cố định qua `OutputComparer` (Q-32). | `JudgeTemplate.cs:17-18`, `:124` | Tránh hai luật so sánh lệch nhau giữa Run và Submit. Đây là YAGNI có lý do. |
| G3 | **Phân vai SRP rõ.** `JudgeTemplate` lo luật chấm và không đổi `Submission` (`:47`). `JudgeService` lo nạp dữ liệu, chính sách lỗi (NF-14, BR-09), `Complete` và `SaveChanges`. | `JudgeService.cs:57-90`, `:106-138` | Test được template bằng runner giả mà không cần repository/UoW. Chính sách "submission không bao giờ kẹt Running" nằm ở một nơi. |
| G4 | **Chính sách hủy chuẩn.** Chỉ ném lại `OperationCanceledException` khi đúng `ct` bị hủy. Timeout nội bộ khác thì chuyển thành InternalError. | `JudgeService.cs:112-120`, `JudgeTemplate.cs:84` | Worker dừng thì job được xếp lại. Lỗi runner thì job vẫn kết thúc. Đây là chi tiết tinh tế, đáng nêu trong báo cáo. |
| G5 | **`JudgeOutcome` bất biến, có factory theo verdict.** Constructor `private`. `Diagnostic` chỉ dùng cho log, không lưu DB. | `JudgeOutcome.cs:13`, `:40-43`, `:46-77` | Đóng gói tốt. Không làm lộ dữ liệu test ẩn (BR-12, BR-19). Rule nhất quán vẫn để Domain giữ (`Submission.cs:125`), không bị lặp. |
| G6 | **DIP và ranh giới layer.** Tất cả phụ thuộc là interface (`ICodeRunner`, `IJudgeProgramBuilder`, repository, `IUnitOfWork`, `IClock`), kèm guard null. Không dùng `System.Web`/`DbContext`/`Process`. Thời gian lấy từ `IClock`. | `JudgeService.cs:28-55`, `:125`; `JudgeTemplate.cs:30-43` | check-architecture PASSED. Process thật chỉ có ở Infrastructure, đúng quy tắc "code người dùng không chạy trong worker". |
| G7 | **Sandbox session luôn được giải phóng.** `using` bao quanh compile và run. | `JudgeTemplate.cs:71` | Slot được trả lại kể cả khi CE, khi return sớm hoặc khi có exception. |

## 5. Phát hiện

### Cao
Không có.

### Trung bình

**M1. `JudgeTemplate.JudgeAsync` dài khoảng 55 dòng, nên khung thuật toán khó "đọc ra" thành các bước** (`JudgeTemplate.cs:49-104`)
- *Nguyên tắc:* Long Method / SRP ở mức method. Quy ước dự án đặt ngưỡng khoảng 20 dòng (CLAUDE.md, mục Quy ước code).
- *Hậu quả:* Giá trị chính của Template Method là nhìn vào method khung thấy ngay các bước. Hiện tại vòng lặp chấm test (`:79-102`) và phần lọc/sắp xếp test (`:58-61`) nằm chung với phần điều phối. Khi trình bày, sinh viên phải giải thích 55 dòng thay vì 6 bước. Sau này sửa vòng lặp (ví dụ thêm tổng thời gian) cũng dễ làm lẫn sang phần khác.
- *Đề xuất (đề xuất):* Tách ra 2 method `private`. Hành vi giữ nguyên và không thêm pattern.
  ```csharp
  // (đề xuất) – C# 7.3
  public async Task<JudgeOutcome> JudgeAsync(Submission submission, Problem problem, CancellationToken ct)
  {
      // guard null ...
      var signature = _signatureParser.Parse(problem.FunctionSignature);
      if (signature.IsFailure) return JudgeOutcome.InternalError("...");

      var tests = SelectOrderedTests(problem);              // gọi hook SelectTests bên trong
      if (tests.Count == 0) return JudgeOutcome.InternalError("...");

      var program = _programBuilder.Build(signature.Value, submission.SourceCode, submission.Language);
      if (program.IsFailure) return JudgeOutcome.InternalError("...");

      var limits = new SandboxLimits(problem.TimeLimitMs, problem.MemoryLimitMb, MaxOutputBytes);
      using (var session = await _runner.StartAsync(submission.Language, program.Value, limits, ct).ConfigureAwait(false))
      {
          // kiểm tra session/compile null ...
          var compile = await session.CompileAsync(ct).ConfigureAwait(false);
          if (!compile.Success) return JudgeOutcome.CompilationError(tests.Count, compile.Message);
          return await RunTestsAsync(session, tests, signature.Value.ReturnType, ct).ConfigureAwait(false);
      }
  }

  private List<TestCase> SelectOrderedTests(Problem problem) { /* :58-61 */ }

  private static async Task<JudgeOutcome> RunTestsAsync(ISandboxSession session, List<TestCase> tests,
                                                        SignatureType returnType, CancellationToken ct)
  { /* vòng lặp :80-102 */ }
  ```

**M2. Luồng chỉ đọc `Problem` nhưng lại dùng `GetForUpdateAsync`, nên nạp và track toàn bộ aggregate kèm `TagSet`** (`JudgeService.cs:74`; `ProblemRepository.cs:27-29`, `:66-71`)
- *Nguyên tắc:* Intention-revealing interface / ISP ở mức method. Tên "ForUpdate" cho người đọc hiểu là sẽ sửa Problem.
- *Hậu quả:* (1) Người đọc và giảng viên sẽ hỏi "chấm bài sửa Problem à?". (2) `Problem` và các `TestCase` đều nằm trong change tracker của cùng UoW, nên `SaveChangesAsync` ở `:89` sẽ flush cả những thay đổi lỡ tay trên Problem nếu sau này có. Hiện tại template không ghi gì nên chưa thành bug. (3) Nạp `TagSet` vô ích cho mỗi job chấm.
- *Đề xuất (đề xuất):* Chấp nhận như hiện tại nếu không muốn đụng Domain/Infrastructure ở T26. Khi đó chỉ cần thêm một dòng comment ở `JudgeService.cs:74` giải thích lý do: cần cả test ẩn và chỉ đọc. Nếu muốn sạch hơn: thêm `IProblemRepository.GetWithTestCasesAsync(id, ct)` (Include `TestCaseSet`, `AsNoTracking`). Cách này nhỏ, không cần pattern mới. Không nên tạo DTO/projection riêng cho judge vì `SubmitJudge`/`RunJudge` đang dựa vào `Problem.TestCases/SampleTests`, đúng luật BR-19.

### Thấp

**L1. Log toàn bộ `ex.ToString()`, có thể mâu thuẫn với cam kết "Logs never contain source code, test data or compiler output"** (`JudgeService.cs:24`, `:119`, `:84`)
- *Hậu quả:* Message của exception từ runner/builder do Infrastructure quyết định. Nếu sau này một exception đính kèm stdin/stdout hay đường dẫn slot, nội dung đó sẽ đi vào Trace mà class này không kiểm soát được. Về thiết kế, đây là cam kết trong XML doc chưa được code bảo đảm.
- *Đề xuất (đề xuất):* Log `ex.GetType().FullName` + stack trace, hoặc giữ nguyên và ghi rõ đây là ràng buộc với implementer của `ICodeRunner`. Chuyển `security-auditor` xác nhận.

**L2. `JudgeService` nhận 3 dependency chỉ để truyền tiếp vào template** (`JudgeService.cs:30-32`, `:98`, `:100`)
- *Hậu quả:* Constructor có 7 tham số. Thêm một dependency cho template sẽ phải sửa 4 chỗ (base, 2 lớp con, service). Mức độ thấp vì đây là cái giá có chủ đích của quyết định KISS (không đăng ký template vào DI).
- *Đề xuất:* **Giữ nguyên** (YAGNI). Chỉ cân nhắc tiêm `Func<SubmissionKind, JudgeTemplate>` nếu xuất hiện Kind thứ ba. Khi bảo vệ, nêu rằng `CreateTemplate` là *Simple Factory*, OCP bị nới có ý thức cho 2 biến thể cố định, và `default:` ném lỗi rồi được `RunTemplateAsync` chuyển thành InternalError.

**L3. `CreateTemplate` nằm ngoài khối try của chính sách lỗi về mặt đọc hiểu** (`JudgeService.cs:110`)
- Thực tế `CreateTemplate` được gọi *bên trong* `try`, nên Kind lạ vẫn ra InternalError. Đây là ghi nhận đúng chứ không phải lỗi. Chỉ cần có test xác nhận hành vi này (giao `test-writer`), vì nếu ai đó tách `CreateTemplate` ra trước `try` thì submission sẽ kẹt Running.

**L4. `JudgeTemplate` là `public abstract`, nên assembly khác có thể kế thừa** (`JudgeTemplate.cs:25`)
- *Hậu quả:* Mở rộng bề mặt OCP ngoài ý định. Hook nhận `Problem` đầy đủ (có test ẩn), nên một lớp con bên ngoài có thể chọn test tùy ý.
- *Đề xuất (đề xuất):* Có thể đổi thành `internal` (kèm `SubmitJudge`/`RunJudge`) nếu `BRIK.Tests` đã có `InternalsVisibleTo`. `Classify` và `CreateTemplate` đã là `internal`, nên phần này đã sẵn. Không bắt buộc.

**L5. Đăng ký DI chưa đồng nhất và dựa vào thứ tự gọi** (`JudgeServiceCollectionExtensions.cs:20-21`)
- `AddScoped` cho `IJudgeService` trong khi parser dùng `TryAdd`. `IJudgeProgramBuilder`/`ICodeRunner` phải được đăng ký ở nơi khác, nếu quên thì chỉ lỗi lúc resolve trong worker. Đã có doc ở `:10-12`. Có thể dùng `TryAddScoped` cho đồng nhất. Mức độ rất thấp.

**L6. LSP/hợp đồng hook: `RunJudge` trả rỗng thì thành InternalError** (`JudgeTemplate.cs:62-63`, `RunJudge.cs:17`)
- Domain đã bảo đảm một bài Published có ít nhất 1 test mẫu (`Problem.cs:125-133`), nên trường hợp này chỉ là phòng thủ. Hợp đồng của hook đã ghi rõ ở `JudgeTemplate.cs:106-109`, nên **LSP được giữ**: hai lớp con đều tôn trọng hậu điều kiện "trả tập test, template tự sắp xếp".

## 6. Đối chiếu tiêu chí được giao

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Template Method: bất biến / hook | Đạt | Khung không virtual (`JudgeTemplate.cs:49`), một hook trừu tượng (`:110`), `Classify` cố định (`:116`). |
| SRP JudgeService vs JudgeTemplate | Đạt | Service: I/O + chính sách lỗi + persist. Template: luật chấm, không side-effect lên entity. |
| LSP | Đạt | Lớp con không yếu hóa tiền điều kiện, không ném `NotSupportedException`. |
| OCP | Đạt có chủ đích | Thêm cách chọn test thì thêm lớp con. Thêm Kind thì sửa `switch` (chấp nhận, KISS). |
| DIP | Đạt | Mọi phụ thuộc hạ tầng là interface. `FunctionSignatureParser` là class cụ thể nhưng thuần Application và không có I/O, nên chấp nhận được. |
| Ranh giới layer | Đạt | check-architecture PASSED. Không dùng `System.Web`/`DbContext`/`Process`. `System.Diagnostics.Trace` thuộc `System.dll` và đã được dùng ở nơi khác trong Application (`SubmissionJudgedLogHandler.cs:20`). |
| Độ dài method | Chưa đạt một chỗ | `JudgeTemplate.JudgeAsync` dài khoảng 55 dòng (M1). `JudgeService.JudgeAsync` dài khoảng 33 dòng nhưng chủ yếu là guard và log, chấp nhận được. |
| Giải thích trước giảng viên | Tốt | Xem mục 8. |

## 7. Top 3 đề xuất (theo thứ tự ưu tiên)

1. **Tách `JudgeTemplate.JudgeAsync`** thành khung khoảng 6 bước + `SelectOrderedTests` + `RunTestsAsync` (M1). Chỉ là refactor nội bộ, không đổi API, tăng giá trị trình bày của pattern.
2. **Làm rõ việc nạp Problem chỉ để đọc** (M2). Tối thiểu thêm comment. Nếu được thì dùng method repository `AsNoTracking` chỉ Include test case.
3. **Bổ sung test chính sách lỗi** (giao `test-writer`): Kind lạ dẫn tới InternalError (L3). `Complete` bị Domain từ chối dẫn tới fallback InternalError. Runner ném `TaskCanceledException` khi `ct` chưa hủy dẫn tới InternalError. `ct` bị hủy thì không Save.

## 8. Đoạn mô tả dùng cho báo cáo đồ án

> Quy trình chấm bài (UC-07) được cài bằng mẫu **Template Method**. Lớp trừu tượng `JudgeTemplate` định nghĩa method khung `JudgeAsync` không virtual, cố định thứ tự các bước: phân tích chữ ký hàm → chọn test → sinh chương trình driver → khởi tạo sandbox → biên dịch → chạy từng test theo thứ tự → phân loại verdict (TLE → MLE → RE → WA) và dừng ở test sai đầu tiên. Hai lớp con `SubmitJudge` (nộp bài, chạy mọi test kể cả test ẩn) và `RunJudge` (chạy thử, chỉ test mẫu) chỉ ghi đè một hook duy nhất là `SelectTests`. Nhờ vậy luật chấm và luật so sánh output chỉ tồn tại một bản, và lớp con không thể bỏ qua bước nào. `JudgeService` đóng vai điều phối: chọn template theo loại submission bằng một simple factory, gọi template, ghi kết quả qua `Submission.Complete` rồi lưu bằng Unit of Work. Mọi lỗi ngoài dự kiến được chuyển thành verdict InternalError để submission không bao giờ bị kẹt ở trạng thái Running.
