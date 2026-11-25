# SRS — BRIK / Mini LeetCode (template)

> Copy file này sang `docs/specs/SRS.md` rồi điền. Xóa phần hướng dẫn trong `<...>`.

## 1. Giới thiệu
### 1.1 Mục đích
<Tài liệu mô tả yêu cầu cho hệ thống Mini LeetCode (BRIK) xây dựng bằng ASP.NET Web Forms, đồ án môn Lập trình ASP.NET.>
### 1.2 Phạm vi
- In scope: <...>
- Out of scope: <...>
### 1.3 Thuật ngữ
| Thuật ngữ | Định nghĩa |
|---|---|
| Problem | Bài toán lập trình gồm đề, ràng buộc, ví dụ, chữ ký hàm và bộ test |
| Test case | Cặp (input, expected output). `IsHidden` = không hiển thị cho user |
| Submission | Một lần nộp code cho một Problem (`Kind = Run` là chạy thử, `Kind = Submit` là nộp thật) |
| Verdict | Kết quả chấm: AC, WA, TLE, MLE, RE, CE, IE |
| Judge Worker | Tiến trình nền `BRIK.JudgeWorker` chạy code người dùng thành process con bị giới hạn (Job Object, tài khoản brik-runner) và so kết quả |
| Postback | Form Web Forms gửi lại chính trang đó khi người dùng bấm nút |

### 1.4 Tài liệu tham chiếu
<Đề bài, rubric giảng viên, slide môn học...>

## 2. Mô tả tổng quan
### 2.1 Bối cảnh sản phẩm
<Sơ đồ ngữ cảnh: Browser → IIS (BRIK Web Forms) → SQL Server ← BRIK.JudgeWorker → process con (Job Object, brik-runner)>
### 2.2 Actor
| Actor | Mô tả | Quyền chính |
|---|---|---|
| Guest | Chưa đăng nhập | Xem danh sách bài, xem đề, xem bảng xếp hạng |
| User | Đã đăng nhập | Chạy thử, nộp bài, xem lịch sử của mình, bình luận (sau khi AC) |
| Admin | Quản trị | Quản lý bài/test case/tag/user, xem mọi submission, xóa bình luận |
| Judge (system) | Tiến trình nền | Chấm submission |
### 2.3 Ràng buộc
<.NET Framework 4.7.2, ASP.NET Web Forms, C# 7.3, EF6, SQL Server, xUnit, kiến trúc phân lớp, bắt buộc UML, Master Page...>
### 2.4 Giả định & phụ thuộc
| Mã | Giả định | Trạng thái |
|---|---|---|
| GĐ-01 | <...> | Chờ xác nhận |

## 3. Yêu cầu chức năng
| Mã | Module | Mô tả | Ưu tiên | Nguồn |
|---|---|---|---|---|
| F-01 | Account | <...> | Must | <đề bài tr.2> |

## 4. Use case chi tiết
### UC-xx <Tên>
| Mục | Nội dung |
|---|---|
| Actor chính | |
| Trang | `/...aspx` |
| Mô tả | |
| Tiền điều kiện | |
| Kích hoạt | <nút / liên kết> |
| Luồng chính | 1. ... |
| Luồng thay thế | A1 (tại bước n): ... |
| Ngoại lệ | E1: <điều kiện> → <thông báo trên giao diện / trang lỗi / trạng thái> |
| Hậu điều kiện | |
| Business rule | BR-xx |
| Yêu cầu liên quan | F-xx, NF-xx |

## 5. Business rules
| Mã | Quy tắc |
|---|---|
| BR-01 | Slug bài toán là duy nhất, chỉ gồm `a-z0-9-` |

## 6. Yêu cầu phi chức năng (phải đo được)
| Mã | Loại | Yêu cầu | Cách kiểm chứng |
|---|---|---|---|
| NF-01 | Hiệu năng | Trang danh sách bài render ≤ 500ms với 1.000 bài (server time, p95) | Đo bằng `Trace.axd` / Stopwatch log |
| NF-02 | Hiệu năng | ViewState trang danh sách ≤ 10KB | Xem nguồn trang |
| NF-03 | Bảo mật | Code người dùng chạy trong Job Object (RAM ≤ 256MB, 1 process), dưới tài khoản quyền thấp, không có mạng, không đọc được thư mục project | Review + `local-sandbox-smoke-test.ps1` |
| NF-04 | Bảo mật | Mật khẩu băm bằng PBKDF2 (≥ 100.000 vòng) | Review |
| NF-05 | Bảo mật | Cookie xác thực `HttpOnly`, `Secure`; mọi form chống CSRF | Review `Web.config`, `Site.Master` |
| NF-06 | Khả năng kiểm thử | Coverage Domain + Application ≥ 70% | `dotnet test --collect` |

## 7. Mô hình dữ liệu / Domain model
```mermaid
classDiagram
  <...>
```

## 8. Sơ đồ trang (thay cho API)
| Trang | Actor | Hành động (nút/postback/query) | Kết quả |
|---|---|---|---|

## 9. Câu hỏi mở
| # | Câu hỏi | Ảnh hưởng tới | Người trả lời |
|---|---|---|---|

## 10. Ma trận truy vết
| Yêu cầu | US/UC | Domain | Application | Trang .aspx | Test |
|---|---|---|---|---|---|
