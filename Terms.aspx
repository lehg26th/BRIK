<%@ Page Title="Điều khoản sử dụng" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Terms.aspx.cs" Inherits="BRIK.TermsPage" %>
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
                <li aria-current="page">Điều khoản sử dụng</li>
            </ol>
        </nav>

        <header class="info-hero">
            <div class="info-hero__text">
                <h1 class="info-hero__title">Điều khoản sử dụng</h1>
                <p class="info-hero__lead">
                    Các quy định áp dụng khi bạn tạo tài khoản, luyện tập, nộp bài và tham gia thảo luận trên BRIK.
                </p>
                <ul class="info-meta">
                    <li>Cập nhật lần cuối: Tháng 12/2026</li>
                    <li>Phiên bản 1.0</li>
                </ul>
            </div>
        </header>

        <div class="info-layout">
            <nav class="info-toc" aria-label="Mục lục điều khoản">
                <p class="info-toc__title">Trên trang này</p>
                <ol class="info-toc__list">
                    <li><a class="info-toc__link" href="#acceptance">Chấp nhận điều khoản</a></li>
                    <li><a class="info-toc__link" href="#account">Tài khoản</a></li>
                    <li><a class="info-toc__link" href="#code-execution">Nộp bài và chạy mã</a></li>
                    <li><a class="info-toc__link" href="#fair-play">Trung thực và xếp hạng</a></li>
                    <li><a class="info-toc__link" href="#community">Thảo luận</a></li>
                    <li><a class="info-toc__link" href="#content-ownership">Quyền sở hữu nội dung</a></li>
                    <li><a class="info-toc__link" href="#violations">Xử lý vi phạm</a></li>
                    <li><a class="info-toc__link" href="#disclaimer">Giới hạn trách nhiệm</a></li>
                    <li><a class="info-toc__link" href="#changes">Thay đổi điều khoản</a></li>
                </ol>
            </nav>

            <div class="info-content">
                <div class="info-callout">
                    <p>BRIK là nền tảng luyện thuật toán được xây dựng cho mục đích học tập. Khi đăng ký hoặc sử dụng bất kỳ tính năng nào, bạn đồng ý tuân thủ các điều khoản dưới đây.</p>
                </div>

                <section id="acceptance" class="info-section" aria-labelledby="acceptance-title">
                    <h2 id="acceptance-title" class="info-section__title"><span class="info-section__num">1</span>Chấp nhận điều khoản</h2>
                    <p>Bạn có thể xem danh sách bài, đề bài và bảng xếp hạng mà không cần tài khoản. Các tính năng chạy thử, nộp bài, xem lịch sử và bình luận yêu cầu đăng nhập. Việc tiếp tục sử dụng BRIK đồng nghĩa với việc bạn đã đọc và đồng ý với điều khoản này cùng <a href="~/Privacy.aspx" runat="server">Chính sách quyền riêng tư</a>.</p>
                </section>

                <section id="account" class="info-section" aria-labelledby="account-title">
                    <h2 id="account-title" class="info-section__title"><span class="info-section__num">2</span>Tài khoản</h2>
                    <ul class="info-list">
                        <li>Bạn cung cấp tên đăng nhập và email chính xác khi đăng ký. Mỗi tên đăng nhập và email chỉ dùng cho một tài khoản.</li>
                        <li>Bạn tự bảo quản mật khẩu và chịu trách nhiệm cho mọi hoạt động diễn ra dưới tài khoản của mình.</li>
                        <li>Không chia sẻ, cho mượn hoặc chuyển nhượng tài khoản; không tạo nhiều tài khoản để làm sai lệch bảng xếp hạng.</li>
                        <li>Để chống dò mật khẩu, tài khoản có thể bị khóa tạm thời sau nhiều lần đăng nhập sai.</li>
                    </ul>
                </section>

                <section id="code-execution" class="info-section" aria-labelledby="code-execution-title">
                    <h2 id="code-execution-title" class="info-section__title"><span class="info-section__num">3</span>Nộp bài và chạy mã nguồn</h2>
                    <p>Mã nguồn bạn gửi được biên dịch và chạy tự động trong môi trường cách ly, có giới hạn thời gian, bộ nhớ và không có quyền truy cập mạng. Khi nộp bài, bạn cam kết <strong>không</strong>:</p>
                    <ul class="info-list">
                        <li>Cố ý thoát khỏi môi trường cách ly, đọc hoặc ghi tệp ngoài phạm vi được phép, hay truy cập mạng.</li>
                        <li>Gửi mã độc, mã nhằm làm treo máy chấm hoặc chiếm dụng tài nguyên vượt mức cho phép.</li>
                        <li>Tìm cách đọc dữ liệu test ẩn hoặc can thiệp vào kết quả chấm.</li>
                        <li>Gửi liên tục số lượng lớn yêu cầu để gây quá tải. Hệ thống giới hạn số lần chạy thử và nộp bài trong mỗi phút.</li>
                    </ul>
                </section>

                <section id="fair-play" class="info-section" aria-labelledby="fair-play-title">
                    <h2 id="fair-play-title" class="info-section__title"><span class="info-section__num">4</span>Trung thực và bảng xếp hạng</h2>
                    <p>Bảng xếp hạng phản ánh nỗ lực tự giải bài của mỗi người. Hãy nộp lời giải do chính bạn viết. Sao chép nguyên văn lời giải của người khác để lấy điểm đi ngược tinh thần học tập của nền tảng và có thể bị xử lý theo mục <a href="#violations">Xử lý vi phạm</a>.</p>
                </section>

                <section id="community" class="info-section" aria-labelledby="community-title">
                    <h2 id="community-title" class="info-section__title"><span class="info-section__num">5</span>Thảo luận</h2>
                    <ul class="info-list">
                        <li>Khu thảo luận của mỗi bài chỉ mở cho người đã nộp bài Accepted bài đó.</li>
                        <li>Giữ thái độ tôn trọng; không đăng nội dung xúc phạm, quảng cáo, spam hoặc thông tin cá nhân của người khác.</li>
                        <li>Hạn chế đăng nguyên văn lời giải; nên trao đổi về ý tưởng, độ phức tạp và trường hợp biên.</li>
                        <li>Quản trị viên có thể xóa bình luận vi phạm.</li>
                    </ul>
                </section>

                <section id="content-ownership" class="info-section" aria-labelledby="content-ownership-title">
                    <h2 id="content-ownership-title" class="info-section__title"><span class="info-section__num">6</span>Quyền sở hữu nội dung</h2>
                    <p>Đề bài, bộ test và giao diện của BRIK thuộc về đội ngũ phát triển dự án. Bạn giữ quyền đối với mã nguồn và bình luận do mình viết, đồng thời cho phép BRIK lưu trữ, chấm và hiển thị chúng trong phạm vi các tính năng của nền tảng.</p>
                </section>

                <section id="violations" class="info-section" aria-labelledby="violations-title">
                    <h2 id="violations-title" class="info-section__title"><span class="info-section__num">7</span>Xử lý vi phạm</h2>
                    <p>Tùy mức độ, quản trị viên có thể xóa nội dung vi phạm hoặc khóa tài khoản. Tài khoản bị khóa không thể đăng nhập và không xuất hiện trên bảng xếp hạng cho tới khi được mở khóa. Các hành vi cố ý tấn công hệ thống chấm sẽ bị khóa tài khoản ngay.</p>
                </section>

                <section id="disclaimer" class="info-section" aria-labelledby="disclaimer-title">
                    <h2 id="disclaimer-title" class="info-section__title"><span class="info-section__num">8</span>Giới hạn trách nhiệm</h2>
                    <p>BRIK được cung cấp phục vụ học tập, theo hiện trạng. Chúng tôi cố gắng giữ hệ thống ổn định và kết quả chấm chính xác nhưng không bảo đảm dịch vụ luôn sẵn sàng hoặc không có lỗi. Khi máy chấm gặp sự cố, bài nộp sẽ nhận kết quả Internal Error và bạn có thể nộp lại.</p>
                </section>

                <section id="changes" class="info-section" aria-labelledby="changes-title">
                    <h2 id="changes-title" class="info-section__title"><span class="info-section__num">9</span>Thay đổi điều khoản</h2>
                    <p>Điều khoản có thể được cập nhật khi nền tảng thay đổi. Ngày cập nhật và số phiên bản luôn hiển thị ở đầu trang này.</p>
                </section>

                <div class="info-footnote">
                    <p>
                        Có thắc mắc về điều khoản? Xem <a href="~/Help.aspx" runat="server">Trung tâm trợ giúp</a> hoặc liên hệ quản trị viên của hệ thống.
                    </p>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
