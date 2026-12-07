<%@ Page Title="Quyền riêng tư" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Privacy.aspx.cs" Inherits="BRIK.PrivacyPage" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/info-pages.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="info-page">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li aria-current="page">Quyền riêng tư</li>
            </ol>
        </nav>

        <header class="info-hero">
            <div class="info-hero__text">
                <h1 class="info-hero__title">Chính sách quyền riêng tư</h1>
                <p class="info-hero__lead">
                    BRIK thu thập những gì, dùng vào việc gì và bảo vệ dữ liệu của bạn ra sao khi bạn luyện tập và nộp bài.
                </p>
                <ul class="info-meta">
                    <li>Cập nhật lần cuối: Tháng 12/2026</li>
                    <li>Phiên bản 1.0</li>
                </ul>
            </div>
        </header>

        <div class="info-layout">
            <nav class="info-toc" aria-label="Mục lục chính sách quyền riêng tư">
                <p class="info-toc__title">Trên trang này</p>
                <ol class="info-toc__list">
                    <li><a class="info-toc__link" href="#data-collected">Dữ liệu được lưu</a></li>
                    <li><a class="info-toc__link" href="#data-usage">Mục đích sử dụng</a></li>
                    <li><a class="info-toc__link" href="#visibility">Ai xem được gì</a></li>
                    <li><a class="info-toc__link" href="#passwords">Bảo vệ mật khẩu</a></li>
                    <li><a class="info-toc__link" href="#code-isolation">Chạy mã cách ly</a></li>
                    <li><a class="info-toc__link" href="#cookies">Cookie và lưu trữ trình duyệt</a></li>
                    <li><a class="info-toc__link" href="#sharing">Chia sẻ dữ liệu</a></li>
                    <li><a class="info-toc__link" href="#your-rights">Quyền của bạn</a></li>
                </ol>
            </nav>

            <div class="info-content">
                <div class="info-callout">
                    <p>BRIK chỉ lưu những dữ liệu cần thiết để vận hành tài khoản, chấm bài và hiển thị tiến độ học tập. Chúng tôi không dùng dữ liệu của bạn cho quảng cáo và không bán dữ liệu cho bất kỳ ai.</p>
                </div>

                <section id="data-collected" class="info-section" aria-labelledby="data-collected-title">
                    <h2 id="data-collected-title" class="info-section__title"><span class="info-section__num">1</span>Dữ liệu được lưu</h2>
                    <ul class="info-list">
                        <li><strong>Tài khoản:</strong> tên đăng nhập, email, mật khẩu đã băm (không lưu mật khẩu gốc), vai trò, thời điểm tạo tài khoản, trạng thái khóa và số lần đăng nhập sai gần đây.</li>
                        <li><strong>Bài nộp:</strong> mã nguồn, ngôn ngữ, loại yêu cầu (chạy thử hoặc nộp bài), kết quả chấm, số test vượt qua, thời gian chạy, thông báo biên dịch và thời điểm gửi.</li>
                        <li><strong>Bình luận:</strong> nội dung, bài liên quan, bình luận được trả lời và thời điểm đăng hoặc chỉnh sửa.</li>
                    </ul>
                    <p>BRIK không có đăng nhập qua bên thứ ba và không thu thập ảnh đại diện, số điện thoại hay vị trí của bạn.</p>
                </section>

                <section id="data-usage" class="info-section" aria-labelledby="data-usage-title">
                    <h2 id="data-usage-title" class="info-section__title"><span class="info-section__num">2</span>Mục đích sử dụng</h2>
                    <ul class="info-list">
                        <li>Xác thực đăng nhập và bảo vệ tài khoản, bao gồm khóa tạm thời khi có nhiều lần đăng nhập sai.</li>
                        <li>Chấm bài, lưu lịch sử nộp bài và tính thống kê, chuỗi ngày luyện tập, điểm trên bảng xếp hạng.</li>
                        <li>Hiển thị khu thảo luận của từng bài.</li>
                        <li>Giới hạn tần suất đăng nhập, nộp bài và bình luận để chống lạm dụng. Địa chỉ IP chỉ được dùng tạm thời trong bộ nhớ máy chủ cho việc giới hạn đăng nhập và không được lưu vào cơ sở dữ liệu.</li>
                    </ul>
                </section>

                <section id="visibility" class="info-section" aria-labelledby="visibility-title">
                    <h2 id="visibility-title" class="info-section__title"><span class="info-section__num">3</span>Ai xem được gì</h2>
                    <ul class="info-list">
                        <li><strong>Mọi người:</strong> tên đăng nhập, điểm và số bài đã giải trên bảng xếp hạng; tên đăng nhập và nội dung bình luận trong khu thảo luận.</li>
                        <li><strong>Chỉ bạn và quản trị viên:</strong> email, mã nguồn và chi tiết từng lần nộp bài của bạn.</li>
                        <li><strong>Quản trị viên</strong> truy cập dữ liệu để quản lý bài tập, hỗ trợ người dùng và xử lý vi phạm.</li>
                    </ul>
                </section>

                <section id="passwords" class="info-section" aria-labelledby="passwords-title">
                    <h2 id="passwords-title" class="info-section__title"><span class="info-section__num">4</span>Bảo vệ mật khẩu</h2>
                    <p>Mật khẩu được băm một chiều bằng <strong>PBKDF2</strong> với chuỗi muối ngẫu nhiên riêng cho từng tài khoản và hàng trăm nghìn vòng lặp. BRIK không lưu và không thể khôi phục mật khẩu gốc của bạn; kể cả quản trị viên cũng không xem được.</p>
                    <p>Cookie đăng nhập và các cookie khác của BRIK chỉ được gửi qua kết nối HTTPS, giúp thông tin đăng nhập không bị đọc trộm trên đường truyền.</p>
                </section>

                <section id="code-isolation" class="info-section" aria-labelledby="code-isolation-title">
                    <h2 id="code-isolation-title" class="info-section__title"><span class="info-section__num">5</span>Chạy mã nguồn trong môi trường cách ly</h2>
                    <p>Mã nguồn bạn gửi không bao giờ chạy bên trong máy chủ web. Máy chấm chạy từng bài nộp thành một tiến trình riêng với các lớp bảo vệ:</p>
                    <ul class="info-list">
                        <li>Giới hạn thời gian, bộ nhớ và số tiến trình con bằng Windows Job Object.</li>
                        <li>Chạy dưới một tài khoản Windows có quyền thấp, bị chặn truy cập thư mục của ứng dụng và không kết nối được tới cơ sở dữ liệu.</li>
                        <li>Bị chặn truy cập mạng, nên mã nguồn không thể gửi dữ liệu ra bên ngoài.</li>
                        <li>Thư mục làm việc tạm được dọn sạch trước khi dùng cho lần chấm tiếp theo.</li>
                    </ul>
                </section>

                <section id="cookies" class="info-section" aria-labelledby="cookies-title">
                    <h2 id="cookies-title" class="info-section__title"><span class="info-section__num">6</span>Cookie và lưu trữ trình duyệt</h2>
                    <p>BRIK chỉ dùng cookie cần thiết để trang hoạt động, không dùng cookie quảng cáo hay theo dõi của bên thứ ba.</p>
                    <ul class="info-list">
                        <li><code>.BRIKAUTH</code>: cookie đăng nhập, chỉ gửi qua HTTPS và không đọc được bằng JavaScript. Phiên hết hạn sau 30 phút không hoạt động (thời hạn được gia hạn khi bạn còn dùng trang), hoặc 14 ngày nếu bạn chọn ghi nhớ đăng nhập.</li>
                        <li><code>ASP.NET_SessionId</code>: cookie phiên của máy chủ, dùng cho thông báo ngắn sau khi chuyển trang. Tự xóa khi đóng trình duyệt.</li>
                        <li><code>__AntiXsrfToken</code>: cookie chống giả mạo yêu cầu (CSRF), bảo vệ các biểu mẫu của bạn.</li>
                        <li><code>brik_flash</code>, <code>brik_auth_modal</code>: cookie ngắn hạn để hiện thông báo hoặc mở lại hộp thoại đăng nhập sau khi chuyển trang.</li>
                    </ul>
                    <p>Một số tùy chọn giao diện được lưu trong bộ nhớ trình duyệt (<code>localStorage</code>, <code>sessionStorage</code>) và không gửi về máy chủ: chế độ sáng hoặc tối, kích thước các khung trong trang làm bài và đồng hồ bấm giờ khi luyện tập. Bạn có thể xóa chúng bất cứ lúc nào bằng cách xóa dữ liệu trang web trong trình duyệt.</p>
                </section>

                <section id="sharing" class="info-section" aria-labelledby="sharing-title">
                    <h2 id="sharing-title" class="info-section__title"><span class="info-section__num">7</span>Chia sẻ dữ liệu</h2>
                    <p>BRIK không bán, cho thuê hay trao đổi dữ liệu cá nhân của bạn với bên thứ ba. Trang web không nhúng mã quảng cáo hoặc công cụ phân tích bên ngoài.</p>
                </section>

                <section id="your-rights" class="info-section" aria-labelledby="your-rights-title">
                    <h2 id="your-rights-title" class="info-section__title"><span class="info-section__num">8</span>Quyền của bạn</h2>
                    <ul class="info-list">
                        <li>Xem lại thông tin tài khoản, thống kê và toàn bộ lịch sử nộp bài trong <a href="~/Account/Profile.aspx" runat="server">trang hồ sơ</a>.</li>
                        <li>Đổi mật khẩu bất cứ lúc nào trong mục cài đặt của trang hồ sơ.</li>
                        <li>Sửa hoặc xóa bình luận của chính mình.</li>
                        <li>Liên hệ quản trị viên nếu muốn hỏi về dữ liệu của mình hoặc yêu cầu khóa tài khoản.</li>
                    </ul>
                </section>

                <div class="info-footnote">
                    <p>
                        Xem thêm <a href="~/Terms.aspx" runat="server">Điều khoản sử dụng</a> và <a href="~/Help.aspx" runat="server">Trung tâm trợ giúp</a>.
                    </p>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
