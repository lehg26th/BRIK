# Hướng dẫn setup máy chấm bài cục bộ (T14)

> Áp dụng cho BRIK. Phần chấm bài chạy **cục bộ trên Windows, không dùng Docker**.
> Tài liệu này ghi lại các bước đã làm thành công trên máy của A ngày 02/12/2026.

## 1. Setup để làm gì

`BRIK.JudgeWorker` chạy code người dùng nộp lên. Code này **không đáng tin**, nên được chạy sau nhiều lớp bảo vệ:

| Lớp bảo vệ | Chặn được gì | Do ai tạo |
|---|---|---|
| Windows **Job Object** | Vòng lặp vô hạn (TLE), ăn hết RAM (MLE), tạo process con, crash treo máy | Code runner (`JobObject`, `ProcessRunner`) |
| Tài khoản quyền thấp **`brik-runner`** + ACL Deny | Đọc `Web.config`, `ConnectionStrings.config`, code nguồn; ghi đè file project | `setup-local-judge.ps1` |
| ACL khóa `C:\brik-judge` | Code người dùng sửa `python.exe`/`g++` để lần chạy sau bị cài mã độc | `setup-local-judge.ps1` |
| **Firewall** chặn `python.exe` và `slots\N\main.exe` | Gửi dữ liệu ra ngoài, tấn công mạng nội bộ | `setup-local-judge.ps1` |

Những thay đổi này **chỉ nằm trên máy đã setup**, không có trong git.

## 2. Ai cần setup

| Người / máy | Cần setup? | Ghi chú |
|---|---|---|
| A (Nền tảng + Chấm bài) | ✅ Đầy đủ | Làm JudgeWorker, runner, chạy test `Category=Judge` |
| B (Tài khoản + Admin + Bảo mật) | ❌ Không | Khi chạy test thì bỏ nhóm Judge: `dotnet test BRIK.Tests --filter "Category!=Judge"` |
| C (Bài toán + Nộp bài) | ❌ Không bắt buộc | Muốn tự thử luồng nộp bài → chấm thì dùng **DEMO MODE** (mục 7) |
| Máy demo trước giảng viên | ✅ Đầy đủ | Bắt buộc có đủ các lớp bảo vệ |

## 3. Chuẩn bị

- Windows 10/11, có quyền Administrator.
- Đã clone repo và build được solution.
- Đóng Visual Studio trước khi chạy setup.
- Chọn sẵn **mật khẩu cho `brik-runner`**: dài từ 16 ký tự, ngẫu nhiên. Lưu mật khẩu vào trình quản lý mật khẩu.

> ⚠️ **Không** ghi mật khẩu vào file trong repo (kể cả tài liệu này), không gửi qua chat hay nhóm.
> Mật khẩu chỉ đặt ở `AppSettings.secrets.config` (đã gitignore) dưới key `Judge:RunnerPassword` khi làm JudgeWorker (T29).
> Mỗi máy tự đặt mật khẩu riêng.

## 4. Các bước setup đầy đủ

### Bước 1 — Mở PowerShell quyền Administrator

1. Bấm phím **Windows**, gõ `Windows PowerShell`, chuột phải → **Run as administrator**.
   - Dùng **Windows PowerShell 5.1**. **Không** dùng `pwsh`/PowerShell 7 (lệnh `New-LocalUser` không chạy ổn trên đó).
2. Kiểm tra quyền Admin. Kết quả phải là `True`:
   ```powershell
   ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole("Administrators")
   ```

### Bước 2 — Vào thư mục gốc của repo (bắt buộc)

Thay đường dẫn dưới đây bằng đường dẫn repo **trên máy của bạn**:

```powershell
Set-Location D:\LaptrinhASPX\finalProject\BRIK
Set-ExecutionPolicy -Scope Process Bypass -Force
$s = ".\.claude\skills\code-execution-sandbox\scripts"
Test-Path .\BRIK.slnx      # phải ra True
```

> ⚠️ Script setup lấy thư mục hiện tại làm thư mục project, rồi đặt Deny lên đó.
> Cửa sổ Admin mặc định mở ở `C:\Windows\System32`. Nếu quên `Set-Location`, script sẽ **đặt Deny lên System32** và runner hỏng hẳn.
> Vì vậy các lệnh dưới đây luôn truyền `-ProjectRoot` tường minh.

Các bước 3–4 phải làm **trong cùng cửa sổ này**, vì biến `$s` và `$pw` chỉ tồn tại trong cửa sổ hiện tại.

### Bước 3 — Chạy thử, chưa thay đổi gì

`-DenyPaths` là thư mục cha chứa các project cá nhân trên ổ D:. Thêm vào vì ổ D: thường cho mọi user đọc.

```powershell
& "$s\setup-local-judge.ps1" -ProjectRoot (Get-Location).Path -DenyPaths "D:\LaptrinhASPX" -WhatIf
```

Đọc các dòng `What if: ...` và kiểm tra:
- Thư mục được tạo nằm dưới `C:\brik-judge\` (`python`, `mingw`, `roslyn`, `slots\0..3`).
- Dòng "Deny read/write" chỉ nhắm vào thư mục project và `-DenyPaths`. **Nếu thấy `C:\Windows` thì dừng lại.**
- Có dòng "Recreate firewall rules".

Lần chạy thử có thể báo `Account brik-runner does not exist`. Đó là bình thường.

### Bước 4 — Chạy thật

```powershell
$pw = Read-Host -AsSecureString "Password for brik-runner"
& "$s\setup-local-judge.ps1" -ProjectRoot (Get-Location).Path -DenyPaths "D:\LaptrinhASPX" -RunnerPassword $pw
```

> ⚠️ Phải gọi script bằng `&` như trên. Cách `powershell -File ... -RunnerPassword $pw` (in ở dòng "Next steps" của script) **bị lỗi**,
> vì SecureString bị đổi thành chuỗi khi truyền sang process mới.

Kiểm tra:

```powershell
Get-LocalUser brik-runner | Select-Object Name, Enabled                    # có, Enabled = True
(Get-NetFirewallRule -Group "BRIK Judge").Count                            # 10
icacls (Get-Location).Path | Select-String brik-runner                     # có dòng (DENY)(R,W)
icacls C:\brik-judge                                                       # chỉ Administrators, SYSTEM, user của bạn (F), brik-runner (RX)
icacls C:\Windows\System32 | Select-String brik-runner                     # KHÔNG được có dòng nào
```

### Bước 5 — Tải 3 toolchain

Phiên bản đã dùng và kiểm chứng trên máy A:

| Toolchain | Phiên bản | Link tải | Cách kiểm tra file |
|---|---|---|---|
| Python embeddable | 3.13.17 (amd64) | https://www.python.org/ftp/python/3.13.17/python-3.13.17-embed-amd64.zip | Chữ ký số "Python Software Foundation" trên `python.exe` |
| MinGW-w64 (WinLibs, UCRT, không LLVM) | GCC 16.2.0 r3 | https://github.com/brechtsanders/winlibs_mingw/releases/download/16.2.0posix-23.1.3-14.0.0-ucrt-r3/winlibs-x86_64-posix-seh-gcc-16.2.0-mingw-w64ucrt-14.0.0-r3.zip | SHA-256 phải là `3c69305081e4a647144339a936244fcf7d3d9e558319e1ad7be2cd2886d4b6a1` |
| Roslyn (`Microsoft.Net.Compilers.Toolset`) | 5.12.0 | https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/5.12.0/microsoft.net.compilers.toolset.5.12.0.nupkg | Chữ ký số "Microsoft Corporation" trên `csc.exe` |

Ghi chú:
- **Dùng Python 3.13, không dùng 3.12.** Python 3.12 không còn bản embeddable từ 3.12.11 trở đi; các bản sau chỉ phát hành mã nguồn.
- **Không dùng** Python của msys2, Microsoft Store, Anaconda hay venv. Đó là bản launcher, sẽ tạo process con và bị Job Object chặn.

Tải bằng PowerShell (cửa sổ thường hoặc Admin đều được):

```powershell
$dl = "$env:USERPROFILE\Downloads\brik-judge-dl"
New-Item -ItemType Directory -Force $dl | Out-Null
$ProgressPreference = "SilentlyContinue"     # tải nhanh hơn nhiều trên PowerShell 5.1
Invoke-WebRequest "https://www.python.org/ftp/python/3.13.17/python-3.13.17-embed-amd64.zip" -OutFile "$dl\python-embed.zip"
Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/5.12.0/microsoft.net.compilers.toolset.5.12.0.nupkg" -OutFile "$dl\roslyn.zip"
Invoke-WebRequest "https://github.com/brechtsanders/winlibs_mingw/releases/download/16.2.0posix-23.1.3-14.0.0-ucrt-r3/winlibs-x86_64-posix-seh-gcc-16.2.0-mingw-w64ucrt-14.0.0-r3.zip" -OutFile "$dl\winlibs.zip"

# Kiểm tra MinGW: phải in True
(Get-FileHash "$dl\winlibs.zip" -Algorithm SHA256).Hash -eq "3C69305081E4A647144339A936244FCF7D3D9E558319E1AD7BE2CD2886D4B6A1"
```

File MinGW nặng khoảng 270 MB. Nếu tải bị đứt (`Connection was reset`), chạy lại đúng lệnh đó.

### Bước 6 — Giải nén vào `C:\brik-judge`

> ⚠️ Chỉ dùng `Expand-Archive` / `Copy-Item`. **Không kéo thả hay Cut/Move.** File bị move giữ quyền cũ của thư mục Downloads,
> và `brik-runner` sẽ không chạy được chúng.

```powershell
$dl  = "$env:USERPROFILE\Downloads\brik-judge-dl"
$tmp = "$dl\x"

# Python -> C:\brik-judge\python\python.exe
Expand-Archive "$dl\python-embed.zip" -DestinationPath C:\brik-judge\python -Force

# Roslyn: nupkg là file zip, chỉ lấy tasks\net472 -> C:\brik-judge\roslyn\csc.exe
Expand-Archive "$dl\roslyn.zip" -DestinationPath "$tmp\roslyn" -Force
Copy-Item "$tmp\roslyn\tasks\net472\*" C:\brik-judge\roslyn -Recurse -Force

# MinGW: trong zip có thư mục mingw64 -> copy nội dung vào C:\brik-judge\mingw (có bin\g++.exe)
Expand-Archive "$dl\winlibs.zip" -DestinationPath "$tmp\mingw" -Force
Copy-Item "$tmp\mingw\mingw64\*" C:\brik-judge\mingw -Recurse -Force

Remove-Item $tmp -Recurse -Force
```

Kiểm tra:

```powershell
foreach ($f in "C:\brik-judge\python\python.exe", "C:\brik-judge\roslyn\csc.exe") {
    $sig = Get-AuthenticodeSignature $f; "{0}: {1} / {2}" -f $f, $sig.Status, $sig.SignerCertificate.Subject   # Status = Valid
}
& C:\brik-judge\python\python.exe --version                         # Python 3.13.17
& C:\brik-judge\mingw\bin\g++.exe --version | Select-Object -First 1 # ... 16.2.0
& C:\brik-judge\roslyn\csc.exe -version                             # 5.12.0-...
icacls C:\brik-judge\python\python.exe                              # có brik-runner:(I)(RX)
```

Xong bước này có thể xóa thư mục `Downloads\brik-judge-dl`.

### Bước 7 — Smoke test

Chạy ở thư mục gốc repo, trong Windows PowerShell **thường** (không cần Admin).

**7a. Không kèm tài khoản.** Đây là tiêu chí đạt của T14.

```powershell
Set-Location D:\LaptrinhASPX\finalProject\BRIK
Set-ExecutionPolicy -Scope Process Bypass -Force
& .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1
```

Kết quả đúng (kết quả thực tế trên máy A):

```
PASS  Toolchain: g++ (MinGW)
PASS  Toolchain: csc (Roslyn)
PASS  Firewall: outbound block rules (group 'BRIK Judge')  5 rule(s)
PASS  Baseline: normal program runs
PASS  Infinite loop is killed (TLE)
PASS  Memory limit enforced
PASS  Cannot start child processes
PASS  Crash terminates without hanging (no WER dialog)
PASS  No outbound network (needs firewall rule)
FAIL  Cannot read project files (needs runner account + deny ACL)        <- dự kiến
FAIL  Cannot write outside workspace (needs runner account + deny ACL)   <- dự kiến
```

- Hai dòng FAIL cuối là **đúng**, vì lần này code chạy dưới user của bạn chứ không phải `brik-runner`.
- "5 rule(s)" là đúng: script chỉ đếm 5 rule chặn chiều ra (tổng cộng có 10 rule).

**7b. Có tài khoản `brik-runner`.** Tiêu chí của T33; **tất cả phải PASS**.

```powershell
$pw = Read-Host -AsSecureString "brik-runner password"
& .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
Remove-Variable pw
```

Dòng cuối phải là `All local sandbox checks passed.`

### Bước 8 — Dọn dẹp

```powershell
Remove-Variable pw -ErrorAction SilentlyContinue
```

Đóng cửa sổ Admin. Xóa thư mục `Downloads\brik-judge-dl`.

## 5. Sự cố thường gặp

| Triệu chứng | Cách xử lý |
|---|---|
| `Cannot convert the "System.Security.SecureString" value of type "System.String"` | Đã gọi script bằng `powershell -File`. Gọi bằng `& "<đường dẫn script>" ...` như ở Bước 4 |
| `New-LocalUser`: mật khẩu không đạt yêu cầu | Dùng mật khẩu dài hơn, có chữ hoa, chữ thường, số, ký tự đặc biệt; chạy lại Bước 4 (chạy lại nhiều lần vẫn an toàn) |
| 7b báo `The user name or password is incorrect` | Nhập lại `$pw`, hoặc đặt lại mật khẩu trong cửa sổ Admin: `Set-LocalUser brik-runner -Password (Read-Host -AsSecureString)` |
| 7b: dòng Baseline FAIL kèm `Access is denied` | Toolchain thiếu quyền (do kéo thả/move). Sửa trong cửa sổ Admin: `icacls C:\brik-judge\python /reset /T /Q` (làm tương tự với `mingw`, `roslyn`) |
| Smoke test in `WARN ... falling back to C:\msys64\...\python.exe` | Chưa có `C:\brik-judge\python\python.exe`. Làm lại Bước 6 |
| Firewall báo `0 rule(s)` | Chạy lại Bước 4 trong cửa sổ Admin |
| Bài đúng bị chấm RE/CE, hoặc InternalError | Đọc console JudgeWorker: mọi lần chạy thoát khác 0 đều có dòng `Program exited with code 0x... stderr: ...`; lỗi khởi động process (vd `0xC0000142`) có dòng `process failed to start`. Console UTF-8 (`chcp 65001`) được worker tự xử lý (bỏ BOM khỏi stdin, log `had a preamble; replaced ...`). Với code page không phải Unicode (437, 1252), ký tự không ASCII trong test có thể thành `?`: chạy worker với `chcp 65001` |

## 6. Gỡ bỏ toàn bộ (khi cần làm lại từ đầu)

Chạy trong PowerShell **Administrator**:

```powershell
icacls D:\LaptrinhASPX\finalProject\BRIK /remove:d brik-runner /T /Q
icacls D:\LaptrinhASPX /remove:d brik-runner /T /Q
Get-NetFirewallRule -Group "BRIK Judge" | Remove-NetFirewallRule
Remove-LocalUser brik-runner
Remove-Item C:\brik-judge -Recurse -Force
```

## 7. DEMO MODE (cho B/C muốn thử chấm bài trên máy mình)

Chỉ làm **Bước 5 và 6**, không cần Admin, không tạo `brik-runner`. Cũng không đặt `Judge:RunnerUser` trong `AppSettings.secrets.config`.

- JudgeWorker vẫn chạy và **vẫn có giới hạn của Job Object**: TLE, MLE, cấm tạo process con.
- Nhưng code chạy dưới user của bạn: **vẫn ra được mạng và đọc được file trên máy**. Khi khởi động, worker sẽ in cảnh báo DEMO MODE.
- Chỉ dùng để thử code của chính nhóm, **không** dùng cho người ngoài và không dùng khi demo trước giảng viên.

## 8. Bước tiếp theo

- **T29 (JudgeWorker):** đặt `Judge:JudgeRoot = C:\brik-judge`, `Judge:Slots = 4` (phải khớp `-Slots` của setup, mặc định 4),
  `Judge:RunnerUser = brik-runner` và `Judge:RunnerPassword` trong file secrets đã gitignore.
- **T33:** chạy 7b, dán kết quả vào PR/ghi chú checklist.
- Script và mã nguồn liên quan: `.claude/skills/code-execution-sandbox/` (`SKILL.md`, `scripts/`, `references/judge-implementation.md`).
