# Checklist thu cong - T23 driver cham bai + OutputComparer (duoi brik-runner)

Lam sau khi worker T29 xong va da setup `brik-runner` (xem manual-checklist-t20-code-runner.md). Test tu dong (Category=Judge) chi chay o DEMO MODE.

- [ ] twoSum Python va C# (`[2,7,11,15]` / `9`) duoc cham AC end-to-end qua worker duoi `brik-runner`.
- [ ] C# compile voi `-main:__BrikJudgeDriver` thanh cong duoi `brik-runner` (csc ghi `main.exe` trong slot).
- [ ] Code C# co `static void Main()` trong `Solution`: van AC.
- [ ] Code in debug (`print` / `Console.WriteLine`): van AC, stdout chi co ket qua; khong thay debug trong ket qua so sanh.
- [ ] Chuoi tieng Viet va emoji: AC o ca hai ngon ngu (kiem tra output hien thi dung tren trang bai nop).
- [ ] Bai tra ve double (vd 1/3 vs `0.333333`): AC (Q-32, sai so 1e-6).
- [ ] Loi cu phap C#: verdict CE, thong bao chi dong theo code nguoi dung (`main.cs(3,...)`), khong lo `C:\brik-judge`.
- [ ] Loi cu phap Python / ham nem exception: verdict RE, khong co stdout.
- [ ] Input test thieu dong so voi chu ky: RE (khong AC/WA).
- [ ] C++: nop bai bao "chua ho tro" (Judge.LanguageNotSupported), khong treo worker.
- [ ] Sau moi lan cham `C:\brik-judge\slots\0..N` rong.

Ghi chu da biet: stdout cua Python tren Windows ket thuc bang `\r\n` (text mode); OutputComparer.Normalize bo qua. Driver Python khong kiem kieu input (chi C# nem loi); dua vao TestCaseFormatValidator luc tao test.
