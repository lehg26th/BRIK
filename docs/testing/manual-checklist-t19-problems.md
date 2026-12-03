# Checklist kiểm thử thủ công — Danh sách bài tập (`/Problems/Default.aspx`)

- **Môi trường:** F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã chạy `Update-Database` (có `ConnectionStrings.config`).
- **Phạm vi:** `F-10` (Model Binding, `DataPager`, lọc độ khó/tag/từ khóa qua query string), `F-11` (trạng thái Đã giải / Đã thử), `F-12` (tỉ lệ AC), `GĐ-09` (ẩn Draft/Archived), `GĐ-25` (bỏ qua query string không hợp lệ), `NF-09` (ViewState ≤ 10 KB).
- **Điều kiện trước:** Đã có dữ liệu seed mẫu; để kiểm tra trang 2 của `DataPager` (`PageSize="20"`), cần ≥ 21 bài `Published` trong DB (hoặc seed thêm dữ liệu test tạm thời).

## A. Danh sách công khai & Model Binding (`F-10`, `GĐ-09`)

| # | Kịch bản kiểm thử | Thao tác thực hiện | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| A1 | Hiển thị trang lần đầu | Mở `/Problems/Default.aspx` (hoặc `/Problems/`) khi chưa đăng nhập | HTTP 200, không lỗi DI (`IProblemQueries`, `ITagRepository` resolve thành công). Chỉ thấy bài `Published` (≤ 20 bài/trang); bài `Draft`/`Archived` không xuất hiện; cột **Trạng thái** ẩn | [ ] |
| A2 | Hiển thị tỉ lệ AC (`F-12`) | Quan sát cột **Tỉ lệ AC** với bài chưa có Submit và bài có Submit | Bài chưa có Submit hiện `0%`; bài có Submit chỉ tính `SubmissionKind.Submit`, bỏ qua `Run` | [ ] |
| A3 | Điều hướng chi tiết | Bấm vào tiêu đề một bài tập | Chuyển tới `/Problems/Detail.aspx?slug=<slug>` | [ ] |

## B. Bộ lọc & Query String (`F-10`, `GĐ-25`)

| # | Kịch bản kiểm thử | Thao tác thực hiện | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| B1 | Lọc theo độ khó | Chọn `Easy (Dễ)` rồi bấm **Lọc** | URL chuyển thành `/Problems/Default.aspx?difficulty=Easy`; mọi dòng đều có badge `Easy`; dropdown giữ đúng `Easy` | [ ] |
| B2 | Lọc theo Tag từ dropdown | Chọn tag `Array` trong dropdown Tag rồi bấm **Lọc** | URL có `?tag=Array`; danh sách chỉ gồm các bài gắn tag `Array`; dropdown giữ đúng `Array` | [ ] |
| B3 | Lọc bằng Tag chip trong bảng | Bấm trực tiếp vào chip tag (vd: `Hash Table`) trên một dòng | Chuyển tới `?tag=Hash%20Table` và lọc đúng | [ ] |
| B4 | Tìm kiếm theo tiêu đề + phím Enter | Nhập `sum` vào ô tìm kiếm rồi nhấn **Enter** | `DefaultButton="btnFilter"` kích hoạt **Lọc**; URL có `?q=sum`; chỉ hiển thị bài có tiêu đề chứa `sum` | [ ] |
| B5 | Lọc kết hợp cả 3 tiêu chí | Chọn `Easy`, chọn tag `Array`, nhập `sum`, bấm **Lọc** | URL chứa `difficulty=Easy&tag=Array&q=sum`; danh sách thỏa đồng thời cả 3 điều kiện | [ ] |
| B6 | Chia sẻ link bộ lọc | Copy URL ở B5 mở trong tab mới | Bộ lọc tự điền lại đúng giá trị trên cả 3 ô và hiển thị đúng danh sách lọc | [ ] |
| B7 | Xóa bộ lọc | Bấm nút **Xóa** | Quay về `/Problems/Default.aspx`, toàn bộ bộ lọc trở về mặc định | [ ] |
| B8 | Query string không hợp lệ (`GĐ-25`) | Mở `?difficulty=Abc` và `?tag=KhongTonTai` | Trang trả 200, không crash (`ArgumentOutOfRangeException`); `difficulty=Abc` bị bỏ qua như không lọc; `tag=KhongTonTai` hiện trạng thái rỗng | [ ] |
| B9 | Kết quả rỗng | Tìm `q=khongtontai123` | Hiển thị `"Không có bài nào."`, ẩn thanh `DataPager`, tóm tắt ghi `0 bài tập` | [ ] |
| B10 | Chống XSS ở ô tìm kiếm | Nhập `<script>alert(1)</script>` vào ô tìm kiếm rồi bấm **Lọc** | Không bị lỗi RequestValidation hay chạy script; chữ `<script>...` hiển thị dạng text thuần nếu có | [ ] |

## C. Phân trang `DataPager` kết hợp Lọc (`F-10`)

| # | Kịch bản kiểm thử | Thao tác thực hiện | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| C1 | Sang trang 2 khi không lọc | (Với ≥ 21 bài Published) Bấm số `2` hoặc `Sau` trên `DataPager` | URL có `?page=2`; hiển thị các bài 21..40; nút `2` active; nút `Đầu`/`Trước` bật, `Sau`/`Cuối` bật hoặc tắt đúng theo tổng số trang | [ ] |
| C2 | Lọc + phân trang giữ nguyên filter | (Với ≥ 21 bài `Easy`) Lọc `difficulty=Easy`, sau đó bấm trang `2` trên `DataPager` | URL là `?difficulty=Easy&page=2`; bộ lọc `Easy` vẫn được giữ, các bài ở trang 2 đều là `Easy` và tổng số trang tính theo tập đã lọc | [ ] |
| C3 | Đổi bộ lọc khi đang ở trang 2 | Từ `?difficulty=Easy&page=2`, đổi sang `Medium` (hoặc nhập `q=...`) rồi bấm **Lọc** | URL bỏ `page=2` (quay về trang 1 của bộ lọc mới), không bị kẹt ở trang 2 rỗng | [ ] |
| C4 | Vượt quá số trang (`page=999`) | Mở `?page=999` | Trang trả 200, không báo lỗi; `DataPager` tự đưa về trang hợp lệ (trang 1) | [ ] |

## D. Trạng thái User & Phi chức năng (`F-11`, `NF-09`)

| # | Kịch bản kiểm thử | Thao tác thực hiện | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| D1 | Trạng thái Đã giải / Đã thử (`F-11`) | Đăng nhập User có 1 bài Submit AC, 1 bài Submit WA, 1 bài chỉ `Run` | Hiện cột **Trạng thái**: bài AC hiện icon xanh (`Đã giải`), bài WA hiện icon vàng (`Đã thử`), bài chỉ `Run` hiện `—` (`Chưa thử`) | [ ] |
| D2 | ViewState nhẹ (`NF-09`) | Mở DevTools / View Source (`Ctrl+U`), kiểm tra độ dài value của `__VIEWSTATE` | Độ dài `__VIEWSTATE` nhỏ hơn 10 KB (`ListView` có `EnableViewState="false"`) | [ ] |
| D3 | Light / Dark theme & Responsive | Chuyển đổi theme sáng/tối; kiểm tra viewport `375px` và `1366px` | Bảng, bộ lọc, badge độ khó, chip tag và `DataPager` hiển thị rõ, tương phản tốt, không vỡ layout, không lỗi Console/Network 404 | [ ] |

## E. Ghi chú kết quả
- Người kiểm: ____  Ngày: ____  Build/commit: ____
- Lỗi phát hiện (mô tả, bước tái hiện): ____
