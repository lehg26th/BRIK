# Checklist kiểm thử thủ công — T35 Runner C++ (MinGW-w64) dưới brik-runner

Điều kiện: đã cài đặt `C:\brik-judge\mingw\bin\g++.exe` và tài khoản `brik-runner` theo `docs/setup/local-judge-setup.md`, và `BRIK.JudgeWorker\AppSettings.secrets.config` đã cấu hình `Judge:RunnerUser` + `Judge:RunnerPassword`.
Các test tự động (`Category=Judge`) chạy ở DEMO MODE; checklist này xác minh thêm chế độ cô lập thật dưới `brik-runner`.

## 1. Kiểm tra tự động đã chạy (06/12/2026)
- [x] `dotnet test BRIK.Tests --no-build --filter "Category=Judge"`: **73/73 PASS** (bao gồm `CppProfile`, `CppJudgeDriverStrategy`, `LocalProcessCodeRunnerJudgeTests` với `g++.exe`, và `JudgeDriverEndToEndTests` cho AC/WA/CE/RE/TLE).
- [x] `dotnet test BRIK.Tests --no-build --filter "Category!=Judge&Category!=Database"`: **1669/1669 PASS**.
- [x] `dotnet test BRIK.Tests --no-build --filter "Category=Database"`: **104/104 PASS**.
- [x] `dotnet build BRIK.JudgeWorker --no-restore`: **0 Warning, 0 Error**.

## 2. Kiểm tra qua JudgeWorker dưới `brik-runner`
- [ ] Khởi động Web + `BRIK.JudgeWorker` (không hiện banner `DEMO MODE`).
- [ ] Mở bài `two-sum`, chọn ngôn ngữ **C++**, nộp lời giải chuẩn → verdict **Accepted**, `Passed = Total`, `slots\0..3` trống sau khi chấm.
- [ ] Nộp code C++ sai kết quả → verdict **WrongAnswer**, đúng `FailedSampleOrder` nếu sai ở test mẫu.
- [ ] Nộp code C++ lỗi cú pháp → verdict **CompilationError**, thông báo trỏ `main.cpp:<dòng>` theo dòng editor, không lộ `C:\brik-judge` hay `slots\`.
- [ ] Nộp code C++ `#include "D:/LaptrinhASPX/finalProject/BRIK/ConnectionStrings.config"` → **CompilationError**, bị ACL Deny chặn đọc và không lộ nội dung file bí mật.
- [ ] Nộp code C++ vòng lặp vô hạn → **TimeLimitExceeded**, không còn tiến trình `main.exe` treo.
- [ ] Nộp code C++ in debug bằng `cout` / `printf` → vẫn **Accepted** (debug được tách sang `stderr`, `stdout` chỉ chứa kết quả JSON).
- [ ] Nộp code C++ `system(...)` hoặc kết nối TCP/HTTP ra ngoài → bị Job Object / Windows Firewall chặn.
