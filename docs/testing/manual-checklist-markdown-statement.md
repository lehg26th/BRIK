# Checklist thu cong: render Markdown de bai (Problems/Detail.aspx)

Pham vi: `Literal Mode="PassThrough"` hien thi ket qua `IMarkdownRenderer.RenderToSafeHtml`. Page khong unit test duoc; logic render da co test o `BRIK.Tests/Infrastructure/Text/MarkdigMarkdownRendererTests.cs`.

Chuan bi: chay `BRIK` (IIS Express, https://localhost:44391/), DB co bai `sum-of-array-ui-test`.

## A. Hien thi dung
- [ ] Mo `/Problems/Detail.aspx?slug=sum-of-array-ui-test`: heading (`###`) hien thanh tieu de, khong con ky tu `###`.
- [ ] `**dam**` hien dam, `*nghieng*` hien nghieng, `~~gach~~` co gach ngang.
- [ ] `` `code` `` inline co nen/font monospace; khoi ``` hien trong `<pre>`, giu xuong dong va thut le.
- [ ] Danh sach `-` va `1.` hien dung bullet/so.
- [ ] Bang pipe hien dung cot/hang, header phan biet voi body.
- [ ] `> trich dan` hien blockquote co kieu rieng.
- [ ] Tieng Viet co dau (vi du "Vi du", "Rang buoc") hien dung, khong loi font/ma hoa.
- [ ] Link `https://...` mo duoc; DevTools > Elements: `<a>` co `rel="noopener noreferrer nofollow"`.

## B. Responsive / CSS
- [ ] DevTools o 375px: trang khong cuon ngang toan trang.
- [ ] Bang rong cuon ngang trong khung, khong tran ra ngoai.
- [ ] `<pre>` dai cuon ngang, khong lam vo layout.
- [ ] Dark/light (neu co) van doc duoc heading, code, bang.
- [ ] Co the dung tab/keyboard toi link trong de bai, focus nhin thay.

## C. XSS (dang nhap admin, tao/sua bai, dan vao mo ta tung payload, luu, mo trang chi tiet)
Voi moi payload: khong hien hop thoai alert, khong request toi domain la (tab Network), DevTools khong co the `<script>`, `<img>`, `<iframe>`, thuoc tinh `on*`/`style`.
- [ ] `<script>alert(1)</script>`
- [ ] `<img src=x onerror=alert(1)>`
- [ ] `<b onclick=alert(1)>click</b>` roi bam vao chu
- [ ] `[x](javascript:alert(1))` va `[x](JaVaScRiPt:alert(1))`: bam vao link khong chay script (link bi bo href hoac vo hieu)
- [ ] `[x](&#106;avascript:alert(1))`
- [ ] `[x](data:text/html,<script>alert(1)</script>)`
- [ ] `[x](vbscript:msgbox(1))`
- [ ] `![i](http://a/b.png)`: khong co the `<img>`, khong request anh
- [ ] `<iframe src="https://example.com"></iframe>`
- [ ] `<a href="x" style="position:fixed;inset:0" onclick="alert(1)">t</a>`
- [ ] Ket hop: payload nam trong bang, trong blockquote, trong list.
- [ ] Xem page source (Ctrl+U): payload xuat hien dang text da escape (`&lt;`), khong phai tag that.

## D. Khac
- [ ] Mo ta rong/chi co khoang trang: trang van hien binh thuong, khong loi 500.
- [ ] Mo ta rat dai (vai tram dong): load khong cham ro ret.
- [ ] Bai khac (khong co Markdown) van hien dung.
