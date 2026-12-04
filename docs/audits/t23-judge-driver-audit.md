# Audit bảo mật T23 — Driver chấm bài + OutputComparer

Nhánh `feature/t23-judge-driver` (chưa commit). Ngày: 2026-12-04. Chỉ đọc code, không sửa, không chạy PoC (xem "Chưa kiểm tra").
Phạm vi: `BRIK.Application/Judging/{JudgeProgramBuilder,IJudgeDriverStrategy,PythonJudgeDriverStrategy,CSharpJudgeDriverStrategy,OutputComparer,JudgeProgramServiceCollectionExtensions}.cs`, `BRIK.Application/Problems/Signatures/IdentifierRules.cs` (diff), `BRIK.Infrastructure/Judging/Profiles/CSharpProfile.cs` (diff, `-main:`).

## Tổng hợp

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 0 |
| Medium | 0 |
| Low | 5 |
| Khuyến nghị / chấp nhận | 4 |

Không có lỗ hổng làm lộ dữ liệu, thoát sandbox hay chèn code vượt quyền. Điểm đáng ghi vào báo cáo là giới hạn "driver chạy cùng process với code người dùng" (L1).

## Phân tích theo câu hỏi

### 1. Giả mạo kết quả (stdout) — L1 (Low, chấp nhận + ghi vào hạn chế)
Driver chạy cùng process với code người dùng nên không bảo vệ được kênh stdout.
- Python (`PythonJudgeDriverStrategy.cs:107-133`): code ở module level hoặc trong `Solution.f` có thể `os.write(1, b"[0,1]\n")`, `sys.__stdout__.write(...)`, rồi `os._exit(0)`, hoặc vá `json.dumps`. C# (`CSharpJudgeDriverStrategy.cs:58-77`): `Console.OpenStandardOutput()` ghi kết quả giả rồi `Environment.Exit(0)`, hoặc ghi trong static constructor/`AppDomain.ProcessExit`.
- Kịch bản: user in đúng ExpectedOutput và thoát trước driver thì được AC. Điều kiện cần là biết ExpectedOutput. ExpectedOutput chỉ nằm trong DB/JudgeWorker, không nằm trong process và không nằm trong stdin (chỉ Input). Hidden test không đoán được, trừ bài kiểu `bool` (xác suất 2^-N cho N test) hoặc hard-code đáp án test công khai (hiện đã làm được bằng cách đọc ví dụ trên đề, giống mọi OJ). Spoof không giúp người dùng vượt khỏi sandbox hay đọc dữ liệu.
- Giảm thiểu KISS (không bắt buộc): nonce do driver sinh ra không bảo vệ được (code người dùng đọc được bộ nhớ/ma trận biến của cùng process). Giải pháp thật sự (chạy driver và code người dùng khác process, hoặc driver in kết quả ra file/handle riêng) đắt, không đáng cho đồ án. Đề xuất: ghi vào phần hạn chế của báo cáo "driver cùng process; tính đúng đắn dựa trên việc ExpectedOutput không nằm trong process". Nếu muốn rào nhẹ: bỏ qua stdout khi exit code ≠ 0 (đã là hành vi hiện tại, verdict RE), và coi output rỗng là WA (đã đúng vì Expected không rỗng, BR-25).
- Liên quan: slot không dọn giữa các test của cùng session (T20 L1) cho phép "nhớ" input các test trước. Vẫn không có expected nên không lợi.
- Kênh dò (oracle): kết quả đúng/sai của từng lần nộp là 1 bit; chặn bằng `IRateLimiter` ở nộp bài. Không thuộc T23.

### 2. Chèn mã qua chữ ký/tên
- Chỉ `signature.Name` được chèn vào code sinh ra (`PythonJudgeDriverStrategy.cs:130` `Solution().<name>(`, `CSharpJudgeDriverStrategy.cs:73-74` `new global::Solution().<PascalName>(`). Tên tham số không được chèn (dùng `_brik_aN`/`argN`), kiểu qua `switch` enum, số qua `InvariantCulture`.
- `IdentifierRules.Check` (`IdentifierRules.cs:~91-104`): regex `^[A-Za-z][A-Za-z0-9_]*\z` (dùng `\z`, không phải `$`, nên không lọt `abc\n`), tối đa 50 ký tự, cấm `__`, cấm từ khóa C#/Python/C++, cấm `Solution/Main/Program/...` ở dạng PascalCase (T23), cấm `solution` mọi kiểu hoa/thường. Đủ để không thoát chuỗi hay chèn câu lệnh. Không có ký tự `(`, `.`, khoảng trắng, dấu nháy, Unicode.
- Phải gọi `FunctionSignatureParser` trước khi sinh: `JudgeProgramBuilder.Build(string json, ...)` đi qua parser (đúng). Overload `Build(FunctionSignature, ...)` nhận đối tượng đã dựng; `FunctionSignature` chỉ tạo qua parser nếu constructor `internal` — nên xác nhận (không kiểm được hết trong phạm vi).
- Nhờ `-main:__BrikJudgeDriver` và `global::` + `__` (tên không thể do BR-24 sinh ra), code người dùng không đè được tên của driver: khai báo lại `__BrikJudgeDriver` gây CS0101 (driver không `partial`).
- Tên hàm có khả năng trùng member `Solution` trong C#: đã chặn `equals/getHashCode/getType/toString/finalize/memberwiseClone/referenceEquals` (đúng).

### 3. Code người dùng phá cấu trúc driver / `#line`
- Driver được nối bằng văn bản (`prefix + userCode + "\n#line default\n" + driver`). Người dùng có thể mở chuỗi verbatim `@"`, comment `/*`, `#if false` hoặc ngoặc không đóng để nuốt phần driver; kết quả là lỗi biên dịch (driver thiếu hoặc không cân ngoặc) nên chỉ tự hại mình (CE). Đã kiểm: driver có `"` đơn nên chuỗi verbatim sẽ đóng giữa chừng và phần còn lại không parse được. Python tương tự (SyntaxError → RE).
- `#line 1`/`#line default`/`#line hidden`/`#line 1 "x"` của người dùng chỉ đổi tên/số dòng trong thông báo của chính họ. Không đọc file. `#pragma checksum` chỉ ghi metadata. `#define` sau `using` prefix gây CS1032 (CE), `#load/#r` không hợp lệ trong `.cs`. `-main:__BrikJudgeDriver` là đối số cố định, không mở đường đọc file; không có `@rsp`, `-resource`, `-analyzer`.
- Điểm nhỏ: `from __future__ import ...` ở đầu code Python sẽ lỗi vì dòng 1 là `from typing import ...` (L3, chức năng chứ không phải bảo mật). Code C# bắt đầu bằng `#define`/`extern alias` cũng CE vì prefix `using` (L3).
- `StripLeadingBom` (`JudgeProgramBuilder.cs:65`) dùng ký tự BOM nguyên bản trong source (vô hình); nên viết `'﻿'` cho rõ (L4).

### 4. Parser JSON tự viết trong driver C# (DoS)
- `JsonReader` không đệ quy: chỉ hỗ trợ `int[]`/`string[]` phẳng, các kiểu còn lại là scalar → không có StackOverflow do lồng sâu. Tiêu thụ O(n) trên tối đa 1.000.000 ký tự/dòng (BR-25d, nhưng validator mới gắn ở T30, xem Q-31). Số quá dài: `int.Parse/long.Parse` ném `OverflowException`, `double.Parse` O(n) rồi từ chối vô cực → RE. Chuỗi 1 MB: `StringBuilder` O(n). `ReadBool` dùng `CompareOrdinal` với độ dài cố định nên không ném khi hết chuỗi. An toàn. Input do admin nhập, không phải người dùng thường.
- Python: `json.loads` chấp nhận `NaN/Infinity` và lồng sâu (RecursionError → RE); chuỗi số > 4300 chữ số bị Python 3.13 từ chối (ValueError). Chỉ xảy ra với test case lỗi do admin, nên phụ thuộc `TestCaseFormatValidator` (T30). Không phải rủi ro bảo mật.

### 5. OutputComparer
- `JsonNumber` regex (`OutputComparer.cs:179-180`) tuyến tính: các nhóm `[0-9]*`, `\.[0-9]+`, `[eE][+-]?[0-9]+` nối tiếp, ngăn cách bởi ký tự khác nhau, không có lượng từ lồng nhau → không ReDoS trên 1 MB. Chưa có `matchTimeout` (L5, defense-in-depth: thêm `TimeSpan.FromSeconds(1)`).
- `double.TryParse` chỉ gọi sau khi regex khớp; .NET Framework xử lý chuỗi số dài bằng cách cắt chữ số có nghĩa, O(n), không treo. Overflow trả false (.NET Framework) hoặc ∞ (runtime mới) và cả hai bị từ chối đúng (`:239-242`).
- `Normalize` O(n), `Matches` so `Ordinal`. Output thực tế bị chặn bởi `MaxOutputBytes` của ProcessRunner. Tolerance `1e-6*max(1,|b|)` đúng Q-32; `NaN/Infinity/+1/.5/1.` bị từ chối. Output `Normalize` nhiều dòng với kiểu khác `double` vẫn khớp nghiêm ngặt từng ký tự (không cho "0, 1" ≠ "0,1").
- Phát hiện nhỏ: chuẩn hóa bỏ dòng trống/khoảng trắng cuối, nên user thêm `\n\n\n` sau kết quả vẫn AC — đúng BR-23, không phải lỗi.

### 6. stderr và rò rỉ thông tin
- `print`/`Console.Out` bị chuyển sang stderr; `LocalSandboxSession.RunAsync` chỉ trả `result.Stdout` trong `RunResult` (stderr bị bỏ), `ProcessRunner` giới hạn stderr 64 KB và có đọc đồng thời (không deadlock). Người dùng không nhìn thấy stderr của lần chạy. Không rò thông tin nội bộ theo đường này.
- Compile message: vẫn qua `SanitizeCompilerMessage` (T20). Do `#line 1` không kèm tên file nên tên file vẫn là `main.cs` đường dẫn slot, bị xóa bởi sanitize. Lỗi nằm trong phần driver (sau `#line default`) hiện số dòng thật và nội dung thông báo như `CS0029 ... new global::Solution().TwoSum(...)` — lộ cấu trúc driver, vốn là mã nguồn mở của repo nên không nhạy cảm (L2: người dùng thấy số dòng lệch/thông báo khó hiểu khi đổi kiểu trả về; nên thay bằng thông báo thân thiện nếu lỗi nằm sau `#line default`).
- Mức tin cậy: các test chạy dưới Job Object, brik-runner, không mạng (T17/T20); T23 không thêm quyền nào.

### 7. Điểm khác
- Python `-I -B -X utf8` giữ nguyên trong `PythonProfile` (không đổi ở T23). `from typing import ...` ở dòng 1 làm số dòng lỗi Python lệch 1 so với editor; `Prefix` đúng một dòng như tài liệu.
- Giới hạn kích thước mã nguồn: `Submission.MaxSourceLength = 65536` ở Domain; `JudgeProgramBuilder` không tự giới hạn nhưng nhận từ entity. OK.
- Driver chỉ được đăng ký ở `AddJudgePrograms` cho JudgeWorker ("web không cần driver"). Không phát hiện web gọi.

## Phát hiện Low

| ID | Mức | Nội dung | Vị trí | Đề xuất |
|---|---|---|---|---|
| L1 | Low | Driver cùng process với code người dùng, có thể in kết quả giả + thoát (cần biết expected; hidden test không thể đoán, bài `bool` 2^-N) | Python driver 107-133; C# driver 58-77 | Ghi vào hạn chế báo cáo; không cần sửa |
| L2 | Low | Lỗi biên dịch nằm trong phần driver (sau `#line default`) lộ số dòng thật/mã driver; khó hiểu cho người dùng | `CSharpJudgeDriverStrategy.cs:52` | Nếu lỗi có dòng > số dòng code người dùng, báo "Lỗi chữ ký/kiểu của hàm" thay vì thông báo gốc |
| L3 | Low | `from __future__`, `#define`, `extern alias` ở đầu code người dùng bị lỗi vì prefix một dòng | `Prefix` của hai driver | Ghi chú trong hướng dẫn; hoặc chuyển import vào cuối nếu muốn hỗ trợ |
| L4 | Low | Ký tự BOM vô hình trong source `StripLeadingBom` | `JudgeProgramBuilder.cs:65` | Dùng `'﻿'` |
| L5 | Low | Regex `JsonNumber` không có `matchTimeout` | `OutputComparer.cs:179` | Thêm timeout 1s (dự phòng) |

## Chưa kiểm tra
- Không chạy PoC giả mạo stdout qua `ICodeRunner`: kết luận L1 dựa trên đọc code và hiểu biết về hành vi Python/CLR. Máy chưa có `slots\0..3` (T20 audit), nên chạy qua runner cần `setup-local-judge.ps1` do người dùng thực hiện trước.
- Chưa xác minh `FunctionSignature` chỉ tạo được qua parser (constructor có `internal` hay không) và chưa kiểm tra `TestCaseFormatValidator` đã gắn vào service lưu test (T30).
- Chưa kiểm tra `JudgeService`/Program của JudgeWorker (chưa có trong phạm vi): cách xử lý exit code 0 + stdout rỗng, hay verdict cho kết quả giả.
