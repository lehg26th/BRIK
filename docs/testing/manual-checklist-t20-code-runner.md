# Checklist thu cong - T20 LocalProcessCodeRunner (chay duoi brik-runner)

Dieu kien: da chay `setup-local-judge.ps1` (PowerShell Administrator): co `C:\brik-judge\{python,roslyn,slots\0..N}` va tai khoan `brik-runner`.
Cac test tu dong (Category=Judge) chi chay o DEMO MODE (user hien tai); checklist nay kiem chung che do that.

## 1. Chuan bi
- [ ] Copy `BRIK.JudgeWorker\AppSettings.secrets.example.config` thanh `BRIK.JudgeWorker\AppSettings.secrets.config`.
- [ ] Dien `Judge:RunnerUser` = `brik-runner` va `Judge:RunnerPassword` (mat khau da dat luc setup). File nay da gitignore: `git status` khong duoc hien no.
- [ ] Build lai `BRIK.JudgeWorker` (file config duoc copy ra thu muc output).

## 2. Smoke test co tai khoan
```powershell
# Goi bang '&' trong CUNG cua so PowerShell (powershell -File se bien SecureString thanh string va loi)
Set-ExecutionPolicy -Scope Process Bypass -Force
$pw = Read-Host -AsSecureString "brik-runner password"
& .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
```
- [ ] Moi muc PASS, ke ca muc mang va ACL (doc thu muc project bi Deny, ket noi mang bi chan).
- [ ] Neu FAIL: ghi lai ten muc va thong bao loi.

## 3. C# duoi brik-runner
- [ ] Chay worker (hoac mot doan code goi `ICodeRunner`) voi bai C# hello world: compile thanh cong, `C:\brik-judge\slots\<N>\main.exe` duoc tao boi `brik-runner` (xem Owner: `Get-Acl C:\brik-judge\slots\0\main.exe` trong luc chay, hoac dung `icacls`).
- [ ] Output dung (`Hello ...`), ExitCode = 0.
- [ ] Code C# co loi cu phap: thong bao co `error CS...`, KHONG chua `C:\brik-judge` hay `slots\`.
- [ ] Code C# thu `File.ReadAllText(@"D:\...\ConnectionStrings.config")` (duong dan project that): bi UnauthorizedAccess (ACL Deny).
- [ ] Code C# thu mo ket noi TCP/HTTP ra ngoai: that bai (firewall chan `main.exe`).

## 4. Worker xoa duoc file do brik-runner tao
- [ ] Chay bai Python/C# tao file trong thu muc cwd (`open('x.txt','w')`, tao thu muc con, dat thuoc tinh ReadOnly).
- [ ] Sau khi session Dispose, `C:\brik-judge\slots\<N>` rong (`Get-ChildItem`), khong con file/thu muc con.
- [ ] Lan chay ke tiep tren cung slot khong thay file cua lan truoc.
- [ ] (Nang cao) code tao junction `mklink /J slots\N\x D:\thu-muc-thu` (neu brik-runner duoc phep): sau Clean, thu muc dich VAN con nguyen noi dung.

## 5. Gioi han
- [ ] Python `while True: pass`, TL 1000 ms: TimedOut, ket thuc < ~3 s, khong con tien trinh `python.exe` treo (`Get-Process python`).
- [ ] Python cap phat bo nho lon (vuot gioi han): RuntimeError/OOM, khong lam cham may.
- [ ] Code sinh tien trinh con (`subprocess`, `Process.Start`): bi chan boi gioi han 1 active process.
- [ ] Dung worker bang Ctrl+C giua luc dang cham: khong con `main.exe`/`python.exe` mo coi.

Ket qua: ngay chay ____ ; nguoi chay ____ ; muc FAIL ____
