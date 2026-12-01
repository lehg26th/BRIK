# Audit bảo mật T09 — Parser chữ ký hàm (BR-24) và validator test case (BR-25)

Phạm vi: `BRIK.Application/Problems/Signatures/*.cs`, `DependencyInjection.cs`, `BRIK.Application.csproj`, `BRIK.csproj`, `packages.config`, `Web.config` (bindingRedirect Newtonsoft). Phương pháp: đọc code, thử trực tiếp trên DLL đã build (`BRIK.Application/bin/Debug/net472`) bằng script PowerShell. Không chạy smoke test judge vì T09 không chạy process nào.

## Tóm tắt

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 0 |
| Medium | 2 |
| Low | 4 |
| Khuyến nghị | 4 |

Kết luận: ranh giới tin cậy giữ được. Tên hàm/tham số chỉ có thể là ASCII `[A-Za-z][A-Za-z0-9_]*` (không có `__`), nên không có đường nào đưa ký tự gây injection vào mã C#/Python/C++ sinh ra. Không tìm thấy lỗ hổng khai thác trực tiếp. Các phát hiện còn lại là danh sách tên dành riêng chưa đủ (gây lỗi biên dịch), thiếu giới hạn độ dài test case, và tính an toàn của message khi hiển thị.

## Kết quả kiểm theo từng câu hỏi

### 1. Ký tự/tên nguy hiểm có lọt qua không: không

Thử trên DLL thật (tất cả bị từ chối trừ dòng cuối):

| Đầu vào (name) | Kết quả |
|---|---|
| `f` + chữ số fullwidth U+FF11, viết trực tiếp hoặc `１` | Từ chối |
| `f` + Cyrillic `а` U+0430 (homoglyph) | Từ chối |
| `f` + Kelvin K U+212A, dotless ı U+0131 (khớp `[A-Za-z]` khi bật IgnoreCase) | Từ chối. Regex không có IgnoreCase nên an toàn |
| `ab\n` (so `\z` với `$`) | Từ chối. `\z` đúng |
| `ab\u0000`, ký tự điều khiển | Từ chối |
| `<script>`, `<img onerror=1>` ở name/type | Từ chối |
| BOM U+FEFF đầu chuỗi, U+00A0 | Từ chối (scanner chỉ nhận 4 ký tự whitespace RFC) |
| Khóa lặp (`"name"` hai lần), khóa lạ | Từ chối |
| `fA` (escape ra chữ ASCII hợp lệ) | Chấp nhận thành `fA`. Đúng: giá trị đã được giải mã trước khi kiểm, regex áp lên chuỗi đã giải mã |

Điểm tốt đã xác minh: kiểm tra độ dài trước regex; regex neo `^...\z`, lớp ký tự đơn giản nên không backtrack; so sánh `Reserved` dùng `Ordinal`; `FunctionSignature` và `FunctionParameter` có constructor `internal`, chỉ `Parse` tạo được nên mọi instance đều đã qua BR-24.

### 2. DoS: nhẹ, một điểm cần giới hạn

Đo trên máy này (Windows PowerShell, DLL Debug):

| Case | Thời gian | Ghi chú |
|---|---|---|
| Chữ ký 1 MB, 1M ký tự `a` làm tên | 15 ms | Bị chặn bởi giới hạn 2000 ký tự |
| `[` lặp 1M lần | 46 ms | Scanner dừng ở độ sâu 8 |
| Số nguyên 1M chữ số (long) | 92 ms | Newtonsoft báo lỗi, không bị BigInteger bậc hai |
| Số double 4M chữ số / `1e` + 1M chữ số mũ | 184 ms / 62 ms | OK |
| Khóa lặp, dòng trống 1M | 22–47 ms | OK |
| Chuỗi 1M ký tự | 89 ms | OK |
| **Mảng `int[]` 2M phần tử (4 MB)** | **2.5 s, đỉnh khoảng 300 MB** | Xem M-1 |

Scanner là O(n), đệ quy bị chặn ở 8 tầng nên không có stack overflow. Giữ nguyên MaxDepth 8.

### 3. Message lỗi chèn nguyên văn dữ liệu người dùng: có, nhưng bị giới hạn

Các nơi chèn: tên hàm/tham số/kiểu/khóa qua `SignatureText.Shorten` (cắt 40 ký tự, thay ký tự điều khiển bằng `?`); `Describe(c)` chèn 1 ký tự. `Shorten` KHÔNG mã hóa HTML. Đã xác minh message chứa nguyên `'<script>'` và `'<img onerror=1>'`. Xem L-1, L-2.

Tên tham số chèn không qua `Shorten` ở `FunctionSignatureParser.cs:85,87` và `TestCaseFormatValidator.cs:62,68` là an toàn, vì chỉ chèn sau khi tên đã qua `IdentifierRules` (ASCII, tối đa 50 ký tự).

### 4. Newtonsoft.Json 13.0.3

- CVE-2024-21907 (DoS do StackOverflow khi lồng sâu) ảnh hưởng bản dưới 13.0.1, nên 13.0.3 đã vá. Đồng thời code đã chặn sâu 8 ở cả scanner và `reader.MaxDepth`. Tôi không có kết nối mạng nên không tra được advisory sau thời điểm kiến thức của mình; nên chạy `dotnet list package --vulnerable` hoặc kiểm tra GitHub advisory khi có mạng.
- TypeNameHandling: không dùng `JsonSerializer`/`JsonConvert`, chỉ `JToken.ReadFrom(JsonTextReader)`, nên không có giải mã `$type` và không có gadget deserialization. Khóa `$type` nếu xuất hiện chỉ là khóa thường và bị `CheckKeys` từ chối ở chữ ký; ở test case thì object bị `CheckValue` từ chối.
- `DateParseHandling.None`, `FloatParseHandling.Double`, `DuplicatePropertyNameHandling.Error` đặt đúng.
- Binding redirect `0.0.0.0-13.0.0.0 -> 13.0.0.0` khớp assembly version của 13.0.3 (assembly version vẫn là 13.0.0.0), `publicKeyToken` đúng. HintPath `lib\net45` hợp lệ cho net472.

### 5. Danh sách từ khóa

C#, Python 3 và C++ keyword đã phủ khá đủ. Phần thiếu là tên **thư viện/macro/builtin** gây lỗi biên dịch hoặc ghi đè builtin mà driver dùng (xem M-2). Không tìm thấy tên nào cho phép chiếm quyền trong code sinh ra, vì tên chỉ là định danh ASCII. Tuy vậy hàm do Admin nhập và code người dùng vốn đã tùy ý, nên ranh giới cần giữ ở đây là **không phá driver/chương trình sinh ra** và **không thoát ra khỏi ngữ cảnh định danh**.

## Phát hiện

### M-1 [Medium] Validator test case không giới hạn độ dài, khuếch đại bộ nhớ lớn
`TestCaseFormatValidator.cs:32,85` không kiểm tra độ dài `input`/`expectedOutput`. Máy chưa có `maxRequestLength` trong `Web.config` nên mặc định 4 MB.
- Kịch bản: Admin (hoặc kẻ chiếm tài khoản Admin) gửi Input `int[]` dạng `[0,0,...]` 4 MB. Đã đo: 2.5 s CPU và đỉnh khoảng 300 MB cho một request (JToken cấp phát một object mỗi phần tử, tỷ lệ khoảng 75x). Vài request song song làm IIS Express/App Pool thiếu RAM.
- Mức Medium vì chỉ Admin tới được, nhưng chạy trong chính tiến trình web.
- Đề xuất: (a) giới hạn độ dài ở validator (ví dụ Input và Expected tối đa 64 KB, dùng cùng hằng số với entity `TestCase` ở T30), trả `Error.Validation`; (b) hoặc đếm phần tử trong Scanner và dừng khi quá ngưỡng (ví dụ 10 000 phần tử/mảng); (c) đặt `<httpRuntime maxRequestLength>` hợp lý cho trang Admin. Thêm test cho giới hạn.

### M-2 [Medium] Danh sách tên dành riêng chưa đủ, tên hợp lệ có thể phá mã sinh ra
`IdentifierRules.cs:25-57`. Đã xác nhận các tên sau được chấp nhận (`Check` trả null):
- C++ (macro/hàm thư viện, gây lỗi biên dịch hoặc xung đột khai báo): `printf`, `scanf`, `system`, `exit`, `abort`, `stdin`, `stdout`, `size_t`, `int64_t`, `string_view`. Chưa thử nhưng cùng loại: `stderr`, `EOF`, `errno`, `assert`, `INT_MAX`, `INFINITY`, `NAN`, `uint8_t`, `map`, `set`, `pair`, `min`, `max`, `abs` (nhập nhằng với `std::` khi có `using namespace std`), `linux`, `unix` (macro predefined của g++ ở chế độ gnu++, thành `1`).
- C#: `Object`, `Math`, `Array`, `Exception`, `Convert`, `Environment`, `Task`, `Func`, `Action`, `Type`, `Equals`, `ToString`, `GetType`, `GetHashCode`, `Finalize`, `MemberwiseClone`, `ReferenceEquals`, `Dispose`, `Run`, `Test`, `Driver`, `Json`, `JsonConvert`, `Newtonsoft`, `Linq`, `Enumerable`. Dùng làm tên tham số/hàm trong `class Solution` có thể che tên mà driver gọi (ví dụ tham số `Math` rồi driver gọi `Math.Abs`) hoặc gây CS0108/CS0114/CS0465.
- Python: `input`, `open`, `eval`, `len`, `range`, `str`, `list`, `sum`, `min`, `max`, `abs`, `sorted`, `math`, `os`, `subprocess`, `Counter`.
- Kịch bản: Admin đặt tên tham số là `len` hoặc `str`. Template F-14 hiển thị `def f(len): ...` còn driver F-24 gọi `len(...)` hay `str(...)` trong cùng phạm vi, nên driver crash hoặc chạy sai và mọi bài nộp ra RE/CE dù đúng. Nặng hơn: nếu driver `import os, subprocess` ở cấp module và hàm tên `os`/`subprocess` được `def` sau đó thì mã driver bị che. Đây là lỗi chức năng và độ tin cậy, không phải leo quyền, vì code người dùng vốn đã chạy tùy ý trong sandbox.
- Đề xuất: đừng cố liệt kê hết. Chuyển sang cách làm bền hơn: (1) driver F-24 và template F-14 dùng tên nội bộ có tiền tố `_brik` (đã cấm tên bắt đầu bằng `_`, nên không va chạm) và gọi builtin/ thư viện bằng tên đầy đủ (`System.Math.Abs`, `builtins.len`, `std::`); (2) thêm các nhóm tên trên vào `Reserved` như lớp bảo vệ thứ hai; (3) thêm test "biên dịch template mẫu với từng tên trong danh sách" ở T16/T23 (compile thử bằng toolchain trong sandbox, mỗi tên một lần).

### L-1 [Low] Message chứa dữ liệu thô không mã hóa HTML
`SignatureText.cs:12`, dùng ở `FunctionSignatureParser.cs:57,82,95,108,121` và `StrictJson.cs:262`. Comment nói "messages are HTML-encoded on display anyway" là giả định, không có gì bảo đảm.
- Kịch bản: Admin nhập tên hàm `<script>alert(1)</script>`; message `"tên hàm '<script>alert(1)</scr…' chỉ gồm..."`. Nếu trang Admin T-xx gán `lblError.Text = result.Error.Message` (Label không tự mã hóa, đúng như CLAUDE.md cảnh báo) hoặc dùng `<%= %>`, đó là XSS lưu vào phiên/hiển thị cho chính Admin (reflected, tự gây). Với 40 ký tự cắt chỉ đủ payload ngắn như `<svg onload=alert(1)>`.
- Đề xuất: hiển thị message qua `Literal Mode="Encode"`, `ValidationSummary` với `HtmlEncode` mặc định hoặc `<%#: %>`; thêm vào checklist review ở T-xx. Không nên tự mã hóa trong Application (sẽ mã hóa hai lần ở các kênh khác).

### L-2 [Low] `Shorten` còn lọt ký tự định dạng và cắt giữa surrogate
`SignatureText.cs:15-19`. `char.IsControl` bỏ sót U+2028/U+2029 (Zl/Zp), bidi override U+202E/U+2066-2069 (Cf), U+200B. Cắt `Substring(0, 40)` có thể tách một cặp surrogate, để lại surrogate đơn trong message.
- Kịch bản: tên hàm chứa U+202E làm message hiển thị đảo chiều, gây nhầm lẫn khi đọc log; surrogate đơn có thể làm `Encoding.UTF8` thay bằng U+FFFD, không crash.
- Đề xuất: thay mọi ký tự không phải ASCII in được (0x20-0x7E) bằng `?` hoặc `U+XXXX`; cắt ở ranh giới cặp surrogate.

### L-3 [Low] Thông báo lỗi sai khi số nguyên rất dài
`StrictJson.cs:74-81`. Số 1M chữ số hay `1e400` đều có `JsonException` và được báo "có số vượt quá phạm vi biểu diễn". Thực tế đúng với 1e400, nhưng catch `JsonException` quá rộng sẽ che luôn lỗi khác (ví dụ MaxDepth của reader). Không phải lỗ hổng; chỉ ảnh hưởng chẩn đoán. Đề xuất: bắt `JsonReaderException` và dùng `ex.Message` nội bộ (không hiện cho người dùng) để log.

### L-4 [Low] Chênh lệch ngữ nghĩa giữa validator và driver
Validator dùng Newtonsoft, driver T23 dùng parser khác (Python `json`, C++ tự viết). Điểm lệch đã quan sát: `-0` chấp nhận làm int; `1e-400` chấp nhận (underflow về 0); số double 1M chữ số hữu hạn như `0.999...9` chấp nhận (C++ `stod` hay Python vẫn xử lý được, nhưng thời gian đọc không nhỏ); Python `json.loads` chấp nhận `NaN`, `Infinity` và surrogate đơn, còn validator thì từ chối nên an toàn theo hướng chặt hơn.
- Đề xuất: dữ liệu hợp lệ hôm nay phải là tập con của những gì driver đọc được; thêm test chéo "mọi input đã qua validator đều được driver đọc ra cùng giá trị".

## Khuyến nghị (không có kịch bản khai thác)

1. **Dùng đối tượng đã parse, không parse lại chuỗi thô.** T16/T23 phải nhận `FunctionSignature` từ `FunctionSignatureParser.Parse` (hoặc parse lại ở mọi điểm dùng, đừng tin cột `FunctionSignature` trong DB). Hiện `Problem.FunctionSignature` chỉ là chuỗi (`Problem.cs:245`); nếu ai sửa DB trực tiếp thì ranh giới bị vượt. Parse là rẻ.
2. **Generator tự kiểm lại**: trước khi nhúng tên vào mã, gọi một `Debug.Assert`/guard kiểm `^[A-Za-z][A-Za-z0-9_]*\z` (defense in depth), và nhúng kiểu từ `enum` qua bảng ánh xạ cố định, không bao giờ từ chuỗi `type` gốc.
3. **Không nhúng giá trị test vào mã nguồn.** Input/Expected phải đi qua stdin hoặc file dữ liệu và được driver đọc bằng parser JSON, không `eval`/chèn literal vào source. Chuỗi hợp lệ vẫn có thể chứa `"`, `\`, `\u0000`, U+2028, tức là phá literal nếu bị nối chuỗi.
4. **Ghi chú vào báo cáo hạn chế**: Q-31 cho biết validator chưa nối vào use case lưu nào (T30). Cho đến lúc đó không có điểm vào web, nên rủi ro hiện là tiềm năng. T30 phải gọi `ValidateInput` và `ValidateExpectedOutput` ở service, kèm giới hạn M-1.

## Những gì không có vấn đề (xác minh)

- `\z` đúng, không có `$` nào.
- Không có chuyển đổi chữ hoa/thường hay chuẩn hóa Unicode nào trước/sau khi kiểm tra (không có TOCTOU theo normalize).
- Số tham số tối đa 10, tên tham số khác nhau và khác tên hàm (so sánh Ordinal, `a` và `A` được coi là khác nhau, đúng với cả 3 ngôn ngữ).
- `TypeNameHandling` không dùng. Parser là singleton, không có trạng thái chung (thread-safe).
- Không có secret nào trong các file đổi.

## Chưa kiểm tra được

- Không chạy smoke test judge (ngoài phạm vi, T09 không chạy process).
- Không tra advisory Newtonsoft mới nhất vì không được gửi request ra internet.
- Chưa thử biên dịch template thật với các tên nêu ở M-2, vì F-14/F-24 chưa tồn tại (T16/T23).
- Đo thời gian trên bản Debug bằng PowerShell; bản Release/IIS có thể khác nhưng cùng bậc độ lớn.
