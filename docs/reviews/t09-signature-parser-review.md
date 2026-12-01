# Review OOP/SOLID — T09: parser chữ ký hàm (BR-24) và validator test case (BR-25)

- Chế độ: **A — Review code**
- Nhánh: `feature/t09-signature-parser` (thay đổi chưa commit)
- Phạm vi: `BRIK.Application/Problems/Signatures/*.cs` (9 file, 1101 dòng), `BRIK.Application/DependencyInjection.cs`, `BRIK.Application/BRIK.Application.csproj`; tham chiếu thêm `BRIK.Domain/Entities/TestCase.cs`, `BRIK.Domain/Entities/Problem.cs`, `docs/specs/SRS.md` (BR-23, BR-24, BR-25, F-14, F-24, Q-31).
- Ngày review: 2026-12-01

## 1. Kết quả kiểm tra tự động

```
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1
Architecture check PASSED (0 warning(s)).
```

Ranh giới layer: Application chỉ thêm `Newtonsoft.Json` (thư viện thuần, không phải hạ tầng) và `InternalsVisibleTo BRIK.Tests`. Không có `System.Web`, `DbContext`, `Process`. Web thêm reference + binding redirect Newtonsoft 13.0.0.0 (`BRIK.csproj`, `Web.config`, `packages.config`) để DLL có trong `bin`, đúng cách cho csproj kiểu cũ.

Chưa thấy test nào cho `FunctionSignatureParser`/`TestCaseFormatValidator` trong `BRIK.Tests` (git status không có thay đổi ở đó). Phần nhận xét về hành vi dưới đây dựa trên đọc code, chưa được test xác nhận.

## 2. Mô hình hiện có

```mermaid
classDiagram
    direction LR
    class FunctionSignatureParser {
        <<sealed, singleton>>
        +MaxParameters = 10
        +Parse(json) Result~FunctionSignature~
        -CheckKeys(obj, where, allowed) string
        -ReadString(obj, key, what, out value) string
    }
    class TestCaseFormatValidator {
        <<sealed, singleton>>
        +ValidateInput(signature, input) Result
        +ValidateExpectedOutput(signature, expected) Result
        -CheckValue(token, type) string
    }
    class FunctionSignature {
        <<sealed, immutable>>
        ~FunctionSignature(name, parameters, returnType)
        +Name string
        +Parameters IReadOnlyList~FunctionParameter~
        +ReturnType SignatureType
    }
    class FunctionParameter {
        <<sealed, immutable>>
        +Name string
        +Type SignatureType
    }
    class SignatureType {
        <<enumeration>>
        Int, Long, Double, Bool, String, IntArray, StringArray
    }
    class SignatureTypeNames {
        <<static>>
        +ToName(type) string
        +TryParse(name, out type) bool
        +IsArray(type) bool
    }
    class StrictJson {
        <<internal static>>
        ~TryParse(text, out JToken, out error) bool
    }
    class IdentifierRules {
        <<internal static>>
        ~Check(name) string
    }
    class SignatureErrorCodes { <<static>> }
    class SignatureText { <<internal static>> }

    FunctionSignatureParser ..> StrictJson
    FunctionSignatureParser ..> IdentifierRules
    FunctionSignatureParser ..> SignatureTypeNames
    FunctionSignatureParser ..> FunctionSignature : creates
    FunctionSignature *-- "0..10" FunctionParameter
    FunctionParameter --> SignatureType
    FunctionSignature --> SignatureType
    TestCaseFormatValidator ..> FunctionSignature
    TestCaseFormatValidator ..> StrictJson
    FunctionSignatureParser ..> SignatureErrorCodes
    TestCaseFormatValidator ..> SignatureErrorCodes
    StrictJson ..> SignatureText
```

## 3. Điểm làm tốt (điểm cộng khi bảo vệ)

1. **"Always-valid object" cho `FunctionSignature`** — `FunctionSignature.cs:15` và `FunctionParameter.cs:6` có constructor `internal`, thuộc tính chỉ đọc, `Parameters` bọc trong `ReadOnlyCollection` (`FunctionSignature.cs:20`, có sao chép `ToList()` nên caller không sửa được list gốc). Cách duy nhất để có instance là `FunctionSignatureParser.Parse` (`FunctionSignatureParser.cs:111`). T16 và T23 nhận `FunctionSignature` thì không phải kiểm tra lại. Đây là ví dụ đóng gói rất dễ giải thích trước hội đồng: "kiểu dữ liệu tự đảm bảo invariant BR-24".
2. **Ẩn Newtonsoft sau API công khai** — `StrictJson` là `internal` (`StrictJson.cs:24`); API public của parser/validator chỉ dùng `string`, `Result`, `FunctionSignature`, `SignatureType`. Không có `JToken` nào lọt ra ngoài Application. Sau này đổi thư viện JSON không ảnh hưởng T16/T23 (che giấu thông tin, DIP ở mức kiểu dữ liệu).
3. **Tách trách nhiệm hợp lý (SRP)**: cú pháp JSON (`StrictJson`) / luật tên an toàn (`IdentifierRules`) / hình dạng chữ ký (`FunctionSignatureParser`) / định dạng test (`TestCaseFormatValidator`) / ánh xạ tên kiểu (`SignatureTypeNames`) / mã lỗi (`SignatureErrorCodes`). Mỗi class có một lý do để thay đổi. Một parser duy nhất ở Application đúng BR-24.
4. **Xác định rõ ranh giới chống chèn mã** — `IdentifierRules.cs:7-17,23`: regex `^[A-Za-z][A-Za-z0-9_]*\z` (dùng `\z` thay `$` có ghi lý do ở dòng 22), cấm `__` và `_` đầu, cấm từ khóa 3 ngôn ngữ. Tên hàm/tham số sẽ được dán vào mã nguồn sinh ra ở F-14/F-24, nên đây là chỗ kiểm soát đúng (validate tại biên, một lần).
5. **Không tạo interface cho hai service** — hợp lý. Đây là hàm thuần, tất định, không I/O; không có implementation thứ hai; test dùng thẳng class thật. Thêm `IFunctionSignatureParser` chỉ để "cho có" là vi phạm YAGNI. Đăng ký singleton (`DependencyInjection.cs:22-25`) đúng vì không có trạng thái, và service scoped vẫn phụ thuộc được vào singleton. Nếu hội đồng hỏi "sao không có interface, vi phạm DIP?" thì trả lời: DIP áp dụng cho phụ thuộc *biến động* (I/O, hạ tầng); đây là luật nghiệp vụ ổn định, cùng layer.
6. **Thông báo lỗi chất lượng**: có vị trí ký tự, rút gọn input của người dùng (`SignatureText.Shorten`, chặn tràn form và ký tự điều khiển), mã lỗi ổn định cho từng trường (`SignatureErrorCodes`). Dùng `Result<T>` thay vì ném exception cho lỗi validation, đúng quy ước dự án.
7. **Chặn số tràn kiểu đúng chỗ**: `int` không nhận `1.0`/`1e3` (`TestCaseFormatValidator.cs:142-145`), kiểm tra phạm vi `Int32`/`Int64` kể cả khi Newtonsoft trả `BigInteger` (dòng 148-155). Driver C#/C++ sẽ không gặp input tràn kiểu.

## 4. Phát hiện (sắp xếp Cao → Thấp)

### [Cao] H1 — Mâu thuẫn invariant giữa Application và Domain với hàm 0 tham số
`BRIK.Application/Problems/Signatures/TestCaseFormatValidator.cs:43-48` ↔ `BRIK.Domain/Entities/TestCase.cs:48` (`Guard.RequiredVerbatim`, `BRIK.Domain/Common/Guard.cs:31-35`)

- Vi phạm: tính nhất quán của invariant giữa hai layer (một luật nghiệp vụ, hai nơi nói ngược nhau).
- Bằng chứng: parser cho phép `params: []` (0..10, `FunctionSignatureParser.cs:62`); validator yêu cầu Input **rỗng** cho hàm 0 tham số; Domain `TestCase.Create` ném `DomainException(Required)` khi Input rỗng hoặc chỉ khoảng trắng.
- Hậu quả: bài có hàm 0 tham số **không thể có test case hợp lệ nào**, nên cũng không thể Publish (BR-17 cần ≥ 1 test mẫu + ≥ 1 test ẩn). Admin nhập chữ ký hợp lệ nhưng bị kẹt ở bước sau, và lỗi hiện ra là lỗi Domain chung chung chứ không phải lỗi BR-25.
- Đề xuất (KISS, khuyến nghị): **BR-24 yêu cầu 1..10 tham số**. Bài kiểu LeetCode hầu như luôn có tham số; hàm 0 tham số chỉ trả về hằng số, không có giá trị chấm. Sửa một dòng trong parser + một câu trong SRS BR-24, không phải đụng Domain/DB/driver. Phương án còn lại (cho phép Input rỗng ở Domain) phải sửa invariant đã chốt trong SRS 3.5.2, sửa `Guard`, validation control ở trang Admin, và driver phải xử lý stdin rỗng, tốn hơn mà không có lợi ích demo.
  ```csharp
  // FunctionSignatureParser (đề xuất)
  public const int MinParameters = 1;
  public const int MaxParameters = 10;
  ...
  if (paramArray.Count < MinParameters || paramArray.Count > MaxParameters)
  {
      return Fail("hàm cần từ " + MinParameters + " đến " + MaxParameters + " tham số");
  }
  ```
  Sau đó nhánh `parameters.Count == 0` ở `TestCaseFormatValidator.cs:43-48` trở thành code chết, có thể xóa. Cần người dùng chốt (đổi BR-24).

### [Cao] H2 — Validator chấp nhận nhiều cách viết mà so sánh text theo BR-23/BR-25 sẽ chấm WA (câu hỏi mở 2)
`TestCaseFormatValidator.cs:85-111` (đặc biệt dòng 95-105, 158-171) ↔ SRS BR-25 "output được so với ExpectedOutput sau chuẩn hóa BR-23"

- Vi phạm: hai luật trong cùng một hệ thống định nghĩa "giá trị đúng" theo hai cách khác nhau (validator: theo **giá trị JSON**; judge: theo **chuỗi ký tự**). Đây là lỗ hổng thiết kế, không phải bug của T09, nhưng T09 là nơi phải chốt.
- Bằng chứng: validator chấp nhận `[0, 1]`, `[0,\n1]` (StrictJson cho phép whitespace JSON), `"A"` thay cho `"A"`, `2` cho kiểu `double`, `1e2`, `0.10`. Driver in ra một dạng cố định, nên các test này luôn WA dù code người dùng đúng.
- Hậu quả nặng nhất là kiểu `double`: Python in `0.3333333333333333`, C++ `std::cout` mặc định in `0.333333`, C# `ToString()` trên .NET Framework in `0.333333333333333` (15 chữ số). **Không có ExpectedOutput nào đúng cho cả 3 ngôn ngữ** nếu so text, trừ khi ba driver định dạng số giống hệt nhau. Chuỗi Unicode cũng vậy (`json.dumps` của Python mặc định escape non-ASCII thành `\uXXXX`).
- Hai phương án:
  - **A. Giữ so text, validator ép dạng chuẩn (canonical)**: từ chối expected có whitespace ngoài chuỗi, quy định định dạng số/escape, và 3 driver phải in đúng dạng đó. Đơn giản ở phía so sánh nhưng phải đồng bộ 3 bộ in JSON viết tay; `double` và Unicode vẫn mong manh.
  - **B. So theo giá trị JSON (khuyến nghị)**: `OutputComparer` (đề xuất, T23) parse stdout bằng chính `StrictJson`, kiểm kiểu bằng chính luật `CheckValue` theo `ReturnType`, rồi so `JToken.DeepEquals` cho int/long/bool/string/mảng và so với sai số (ví dụ `|a-b| <= 1e-6 * max(1,|b|)`) cho `double`. Tận dụng 90% code T09 đã có, driver chỉ cần "in JSON hợp lệ" chứ không cần in đúng từng ký tự. Dễ giải thích: "chấm theo giá trị, không theo cách viết". Chi phí: khoảng 40-60 dòng và sửa câu cuối BR-25 trong SRS (BR-23 vẫn dùng làm bước tiền xử lý stdout).
- Khuyến nghị: **B**, và chốt với người dùng trước T23. Nếu chọn A thì phải sửa validator ngay ở T09 (từ chối `[0, 1]`), không để đến lúc chấm.

### [Trung bình] M1 — API chưa đủ cho T23 tái sử dụng: luật kiểu và luật tách dòng đang là `private`
`TestCaseFormatValidator.cs:36-40` (tách dòng, bỏ dòng trống cuối), `:114-184` (`CheckValue`, `CheckInteger`, `CheckDouble`, `CheckArray`)

- Vi phạm: DRY/SRP ở mức thiết kế cho tương lai gần (đã có trong SRS F-24, không phải đoán).
- Hậu quả: nếu chọn phương án B ở H2, `OutputComparer` cần đúng hàm "đọc một giá trị JSON theo `SignatureType`"; hiện chỉ có `Result` (đúng/sai), không trả giá trị đã parse. Luật tách dòng Input (CRLF/CR/LF, bỏ dòng trống cuối, cho phép space/tab quanh giá trị) cũng chỉ nằm trong validator. Nếu JudgeService đưa Input thô cho driver, 3 driver phải tự cài lại đúng luật này. Lệch một chút (ví dụ C++ driver không bỏ dòng trống cuối) là test được validator duyệt nhưng chấm ra RE/IE.
- Đề xuất: khi làm T23 (không cần làm ngay ở T09, YAGNI), tách một class `internal` dùng chung, và cho JudgeService đưa Input **đã chuẩn hóa** (các dòng nối bằng `\n`) vào stdin, để driver chỉ cần đọc đúng N dòng:
  ```csharp
  // (đề xuất) BRIK.Application/Problems/Signatures/SignatureValues.cs
  internal static class SignatureValues
  {
      /// <summary>Null on success; otherwise a Vietnamese reason. value is the parsed token.</summary>
      internal static string TryRead(string text, SignatureType type, out JToken value)
      {
          string error;
          if (!StrictJson.TryParse(text, out value, out error)) return "JSON không hợp lệ, " + error;
          error = CheckValue(value, type); // moved from TestCaseFormatValidator
          if (error != null) value = null;
          return error;
      }

      /// <summary>BR-25 line rule shared by the validator and the judge.</summary>
      internal static IList<string> SplitInputLines(string input) { /* moved from ValidateInput */ }
  }
  ```
  `TestCaseFormatValidator` gọi lại `SignatureValues`, hành vi không đổi.

### [Trung bình] M2 — `StrictJson` 475 dòng: phân tích cú pháp hai lần, ba lớp phòng thủ (KISS)
`StrictJson.cs:33-92` (Scanner → Newtonsoft `JToken.ReadFrom` → `ContainsLenientToken`), `:126-473` (Scanner)

- Đánh giá: **lý do hợp lệ, nhưng mức đầu tư ở ngưỡng trên**. File dài khoảng gấp đôi con số "250 dòng" được báo.
  - Lý do hợp lệ: dữ liệu đã duyệt sẽ được 3 driver (C#, Python, C++) đọc lại bằng 3 bộ parser khác nhau. "JSON chuẩn RFC 8259" là mẫu số chung duy nhất mà cả ba chắc chắn đọc giống nhau. Newtonsoft dễ dãi thật (nháy đơn, comment, `NaN`, `012`, `[1,,2]`...), và phần lớn các lỗi này không nhìn thấy được qua token, nên chỉ hậu kiểm token là không đủ. Đây là câu trả lời tốt khi hội đồng hỏi "sao không dùng thư viện".
  - Chỗ thừa: sau khi Scanner đã nhận dạng trọn ngữ pháp và bắt khóa trùng (`:259-263`), các kiểm tra `DuplicatePropertyNameHandling.Error` (`:59`), `reader.Read()` sau giá trị (`:66-71`) và `ContainsLenientToken` (`:95-123`) chỉ là "phòng thủ chiều sâu" cho cùng một điều. Đổi lại là thêm code và thêm nhánh không test được (không thể tạo input đi qua Scanner rồi lại bị `ContainsLenientToken` bắt).
  - Phương án đơn giản hơn: `System.Text.Json` (`JsonDocument`, hỗ trợ net472 qua netstandard2.0) mặc định đã strict RFC 8259 (từ chối comment, dấu phẩy thừa, nháy đơn, NaN, số 0 đứng đầu). Khi đó gần như không cần Scanner, chỉ còn kiểm khóa trùng. Tuy nhiên người dùng đã chọn Newtonsoft 13.0.3, và Scanner đã viết xong, nên **không khuyến nghị đổi bây giờ**.
- Đề xuất:
  1. Giữ Scanner, nhưng ghi quyết định này thành một đoạn ngắn trong tài liệu thiết kế (ADR một đoạn: vấn đề, lựa chọn đã cân nhắc, lý do chọn), vì đây là câu hỏi hội đồng chắc chắn hỏi.
  2. Có test dạng bảng (`[Theory]`) cho từng trường hợp dễ dãi liệt kê ở `StrictJson.cs:13-17`. Nếu không có test, 350 dòng parser tự viết là rủi ro lớn nhất của T09.
  3. Không thêm lớp phòng thủ nào nữa. Có thể bỏ `ContainsLenientToken` nếu muốn gọn, hoặc giữ nhưng ghi rõ là "không bao giờ kích hoạt nếu Scanner đúng".

### [Trung bình] M3 — Thông báo `catch (JsonException)` giả định chỉ có một nguyên nhân
`StrictJson.cs:74-81`

- Vi phạm: nuốt exception và gắn một nguyên nhân cố định.
- Hậu quả: mọi `JsonException` (ví dụ do giới hạn depth của Newtonsoft được đếm khác Scanner, hoặc một khác biệt ngữ pháp mà Scanner chưa bắt) đều hiện ra là "có số vượt quá phạm vi biểu diễn". Admin sẽ được dẫn sai hướng, và lỗi thật của Scanner bị che mất.
- Đề xuất: thông báo trung tính ("không đọc được giá trị JSON") hoặc phân biệt theo loại; có một test xác nhận `1e400` đi đúng nhánh này.

### [Thấp] L1 — `FunctionSignatureParser.Parse` dài khoảng 78 dòng
`FunctionSignatureParser.cs:34-112` (ngưỡng tham khảo 30 dòng)

- Code tuyến tính, dễ đọc, nhưng vòng lặp tham số (dòng 69-99) chứa 6 bước kiểm tra. Extract Method `ParseParameter(JObject paramObj, int index, string functionName, ISet<string> names, out FunctionParameter parameter)` trả về `string error` sẽ đưa `Parse` xuống khoảng 40 dòng, mỗi method có đúng một mức trừu tượng.

### [Thấp] L2 — Bất biến thật nên dùng auto-property chỉ có getter
`FunctionSignature.cs:24,27,29`, `FunctionParameter.cs:13,15`

- `{ get; private set; }` vẫn cho chính class gán lại. C# 6+ (hợp lệ trong 7.3) có `public string Name { get; }`, compiler đảm bảo chỉ gán trong constructor. Đổi chi phí 0, nói "bất biến" trong báo cáo sẽ chính xác hơn.

### [Thấp] L3 — Độ dài kiểm ở parser và ở Domain không cùng một chuỗi
`FunctionSignatureParser.cs:37` (độ dài chuỗi thô) ↔ `BRIK.Domain/Entities/Problem.cs:245` (`Guard.RequiredTrimmed`, độ dài sau trim)

- Chuỗi có khoảng trắng đầu/cuối: parser đo trên chuỗi thô, Domain đo sau trim. Chỉ lệch ở biên (1999 ký tự + khoảng trắng). Service gọi ở T30 nên trim trước rồi mới `Parse`, để hai bên dùng cùng một chuỗi.

### [Thấp] L4 — Chi tiết nhỏ trong Scanner
- `StrictJson.cs:186`: so sánh với ký tự BOM được viết **trực tiếp** (ký tự vô hình) trong mã nguồn; nên viết `'﻿'` để người đọc và công cụ diff nhìn thấy.
- `StrictJson.cs:450`: `Convert.ToInt32(h.ToString(), 16)` cấp phát chuỗi cho mỗi chữ số hex; tính bằng phép trừ ký tự là đủ.
- `StrictJson.cs:386`: `System.Text.StringBuilder` viết tên đầy đủ, nên thêm `using System.Text;`.
- `StrictJson.cs:262` phụ thuộc `SignatureText.Shorten`. Khi T23 dùng `StrictJson` cho output, nên chuyển cả hai sang `Common/Json` (hiện chưa cần).

### [Thấp] L5 — Danh sách tên dành riêng không thể đầy đủ
`IdentifierRules.cs:25-57`

- Regex mới là chốt an ninh thật (không thể chèn mã); danh sách từ khóa chỉ để mã sinh ra **biên dịch được**. Một vài tên vẫn lọt và có thể gây lỗi biên dịch: macro C++ như `EOF`, `INT_MAX`, `stdin`, `stdout`, `errno`; builtin Python như `len`, `list`, `str`, `input` (không lỗi biên dịch, nhưng che builtin trong code người dùng). Không cần cố cho đầy đủ (YAGNI). Nên thêm vài macro C++ phổ biến, và ghi rõ trong comment rằng danh sách nhằm "biên dịch được", không phải biên an ninh, để không ai hiểu nhầm.

## 5. Về các câu hỏi được giao

| Câu hỏi | Kết luận |
|---|---|
| Mô hình có đủ cho T16 không? | **Đủ.** T16 chỉ cần `Name`, `Parameters` (thứ tự, tên, kiểu), `ReturnType`. Strategy nên đặt theo **ngôn ngữ** (mỗi profile ánh xạ `SignatureType` → tên kiểu C#/Python/C++), không theo kiểu dữ liệu. Các `switch` theo `SignatureType` (`SignatureType.cs:34,50`, `TestCaseFormatValidator.cs:118`, và sắp tới 3 profile) **không phải smell OCP**: tập 7 kiểu do BR-24 chốt cứng, thêm kiểu là đổi đặc tả và kiểu nào cũng phải sửa ở mọi ngôn ngữ. Strategy theo kiểu ở đây là over-engineering. |
| Mô hình có đủ cho T23 không? | **Đủ cho sinh driver**, **chưa đủ cho so sánh output** nếu chọn so theo giá trị (H2-B): cần tách `CheckValue` + luật tách dòng thành API `internal` trả về giá trị đã parse (M1). Làm việc này khi bắt đầu T23, không cần làm trước. |
| Tự viết scanner có quá mức không? | Hợp lý về lý do (mẫu số chung cho 3 driver, Newtonsoft dễ dãi không phát hiện được qua token), nhưng ở ngưỡng trên của KISS (M2). Giữ nguyên, bổ sung ADR + test dạng bảng, không thêm lớp phòng thủ. |
| Không dùng interface? | **Đúng** (xem Điểm tốt 5). |
| SRP giữa StrictJson / IdentifierRules / validator? | **Tốt.** Tách đúng theo lý do thay đổi. Điểm duy nhất nên gom lại là phần luật giá trị/tách dòng khi T23 cần (M1). |
| Câu hỏi mở 1 (0 tham số) | Mâu thuẫn invariant thật (H1). Khuyến nghị BR-24 tối thiểu 1 tham số. |
| Câu hỏi mở 2 (`[0, 1]`) | Lỗ hổng thiết kế thật (H2). Khuyến nghị so theo giá trị JSON, có sai số cho `double`; cần chốt trước T23. |

## 6. Khả năng giải thích trước hội đồng

Câu chuyện thiết kế T09 dễ trình bày:
1. *Đóng gói*: `FunctionSignature` bất biến, chỉ tạo qua parser, nên luôn hợp lệ.
2. *SRP*: mỗi luật (cú pháp JSON, tên an toàn, hình dạng chữ ký, định dạng test) nằm ở một class.
3. *Che giấu thông tin*: Newtonsoft là chi tiết nội bộ, không lộ ra API.
4. *YAGNI*: không có interface vì không có biến thể và không có I/O.
5. *Bảo mật theo thiết kế*: tên hàm/tham số là điểm chèn vào mã sinh ra, nên được whitelist bằng regex ngay tại biên.

Hai điểm sẽ bị hỏi và cần có câu trả lời sẵn: "Sao lại tự viết parser JSON?" (M2, cần ADR) và "So output thế nào khi `double` in khác nhau giữa 3 ngôn ngữ?" (H2).

## 7. Việc cần làm tiếp (gợi ý thứ tự)

1. Người dùng chốt H1 (min 1 tham số) và H2 (so theo giá trị hay theo text), cập nhật SRS BR-24/BR-25.
2. `feature-developer`: sửa H1 (nếu được chốt), M3, L2 và L4. Đều là sửa nhỏ, không đổi API.
3. `test-writer`: test dạng bảng cho StrictJson (M2), parser, validator, gồm cả `1e400`, `[0, 1]`, hàm 0 tham số.
4. Khi làm T23: M1 (tách `SignatureValues`), sau đó cài `OutputComparer` theo phương án đã chốt ở H2.
