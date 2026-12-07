<%@ Page Title="Trung tâm trợ giúp" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Help.aspx.cs" Inherits="BRIK.HelpPage" %>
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
                <li aria-current="page">Trợ giúp</li>
            </ol>
        </nav>

        <header class="info-hero">
            <div class="info-hero__text">
                <h1 class="info-hero__title">Trung tâm trợ giúp</h1>
                <p class="info-hero__lead">
                    Hướng dẫn làm bài, ý nghĩa kết quả chấm, ngôn ngữ được hỗ trợ, cách tính điểm và giải đáp các câu hỏi thường gặp khi luyện tập trên BRIK.
                </p>
            </div>
        </header>

        <div class="info-layout">
            <nav class="info-toc" aria-label="Mục lục trang trợ giúp">
                <p class="info-toc__title">Trên trang này</p>
                <ol class="info-toc__list">
                    <li><a class="info-toc__link" href="#getting-started">Bắt đầu nhanh</a></li>
                    <li><a class="info-toc__link" href="#run-and-submit">Chạy thử và nộp bài</a></li>
                    <li><a class="info-toc__link" href="#verdicts">Kết quả chấm</a></li>
                    <li><a class="info-toc__link" href="#languages">Ngôn ngữ hỗ trợ</a></li>
                    <li><a class="info-toc__link" href="#limits">Giới hạn và so khớp</a></li>
                    <li><a class="info-toc__link" href="#scoring">Điểm và xếp hạng</a></li>
                    <li><a class="info-toc__link" href="#discussion">Thảo luận</a></li>
                    <li><a class="info-toc__link" href="#faq">Câu hỏi thường gặp</a></li>
                </ol>
            </nav>

            <div class="info-content">
                <section id="getting-started" class="info-section" aria-labelledby="getting-started-title">
                    <h2 id="getting-started-title" class="info-section__title"><span class="info-section__num">1</span>Bắt đầu nhanh</h2>
                    <p>Bạn có thể xem danh sách bài và đọc đề khi chưa đăng nhập. Để chạy thử, nộp bài và lưu tiến độ, hãy tạo tài khoản rồi làm theo các bước sau:</p>
                    <ol class="info-steps">
                        <li>
                            <span class="info-steps__title">Chọn bài tập</span>
                            <span class="info-steps__desc">Vào trang <a href="~/Problems/" runat="server">Bài tập</a>, lọc theo độ khó Easy, Medium, Hard hoặc theo tag, rồi mở bài phù hợp với bạn.</span>
                        </li>
                        <li>
                            <span class="info-steps__title">Đọc đề và ví dụ</span>
                            <span class="info-steps__desc">Đọc kỹ mô tả, các ví dụ minh họa và giới hạn thời gian, bộ nhớ của bài.</span>
                        </li>
                        <li>
                            <span class="info-steps__title">Viết lời giải vào hàm mẫu</span>
                            <span class="info-steps__desc">Chọn ngôn ngữ và hoàn thiện hàm có sẵn trong trình soạn thảo. Bạn chỉ cần trả về kết quả; hệ thống tự đọc dữ liệu vào và so sánh giá trị trả về.</span>
                        </li>
                        <li>
                            <span class="info-steps__title">Chạy thử với test mẫu</span>
                            <span class="info-steps__desc">Nhấn <strong>Chạy thử</strong> để kiểm tra nhanh trên các test mẫu trước khi nộp.</span>
                        </li>
                        <li>
                            <span class="info-steps__title">Nộp bài và xem kết quả</span>
                            <span class="info-steps__desc">Nhấn <strong>Nộp bài</strong> để chấm trên toàn bộ test, kể cả test ẩn. Kết quả được lưu trong lịch sử nộp bài ở trang hồ sơ của bạn.</span>
                        </li>
                    </ol>
                </section>

                <section id="run-and-submit" class="info-section" aria-labelledby="run-and-submit-title">
                    <h2 id="run-and-submit-title" class="info-section__title"><span class="info-section__num">2</span>Chạy thử và nộp bài</h2>
                    <div class="info-tiles">
                        <div class="info-tile">
                            <div class="info-tile__head">Chạy thử</div>
                            <p>Chỉ chạy trên các test mẫu của đề. Phù hợp để kiểm tra nhanh cú pháp và logic. Kết quả chạy thử không được tính điểm.</p>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head">Nộp bài</div>
                            <p>Chấm trên toàn bộ test, gồm test mẫu và test ẩn. Lần nộp Accepted đầu tiên của mỗi bài được tính vào bảng xếp hạng.</p>
                        </div>
                    </div>
                    <ul class="info-list">
                        <li>Các test được chạy lần lượt và dừng ngay ở test sai đầu tiên.</li>
                        <li>Nếu test sai là test mẫu, bạn sẽ thấy dữ liệu vào và kết quả mong đợi. Test ẩn không bao giờ bị tiết lộ.</li>
                        <li>Để giữ hệ thống ổn định, mỗi tài khoản được chạy thử hoặc nộp bài tối đa 5 lần trong một phút.</li>
                    </ul>
                </section>

                <section id="verdicts" class="info-section" aria-labelledby="verdicts-title">
                    <h2 id="verdicts-title" class="info-section__title"><span class="info-section__num">3</span>Kết quả chấm</h2>
                    <p>Sau khi chấm xong, mỗi lần chạy thử hoặc nộp bài nhận một trong các kết quả sau:</p>
                    <table class="info-table">
                        <thead>
                            <tr>
                                <th scope="col" class="info-table__verdict">Kết quả</th>
                                <th scope="col">Ý nghĩa</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr>
                                <td><span class="brik-badge brik-badge--ac">AC</span><span class="info-table__name">Accepted</span></td>
                                <td>Lời giải vượt qua mọi test được chấm trong giới hạn thời gian và bộ nhớ.</td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--wa">WA</span><span class="info-table__name">Wrong Answer</span></td>
                                <td>
                                    Giá trị trả về khác kết quả mong đợi ở ít nhất một test.
                                    <span class="info-table__tip">Kiểm tra lại trường hợp biên, mảng rỗng, số âm và tràn số.</span>
                                </td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--tle">TLE</span><span class="info-table__name">Time Limit Exceeded</span></td>
                                <td>
                                    Chương trình chạy quá giới hạn thời gian của bài.
                                    <span class="info-table__tip">Thường do vòng lặp vô hạn hoặc thuật toán có độ phức tạp quá lớn.</span>
                                </td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--mle">MLE</span><span class="info-table__name">Memory Limit Exceeded</span></td>
                                <td>
                                    Chương trình dùng nhiều bộ nhớ hơn mức cho phép.
                                    <span class="info-table__tip">Tránh cấp phát mảng quá lớn hoặc đệ quy quá sâu.</span>
                                </td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--re">RE</span><span class="info-table__name">Runtime Error</span></td>
                                <td>
                                    Chương trình dừng bất thường khi đang chạy.
                                    <span class="info-table__tip">Ví dụ: ngoại lệ không được xử lý, chia cho 0, truy cập ngoài mảng, tràn ngăn xếp.</span>
                                </td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--ce">CE</span><span class="info-table__name">Compilation Error</span></td>
                                <td>
                                    Mã nguồn C# hoặc C++ không biên dịch được.
                                    <span class="info-table__tip">Thông báo của trình biên dịch hiển thị trong trang chi tiết bài nộp.</span>
                                </td>
                            </tr>
                            <tr>
                                <td><span class="brik-badge brik-badge--ie">IE</span><span class="info-table__name">Internal Error</span></td>
                                <td>
                                    Hệ thống chấm gặp sự cố, không phải lỗi trong lời giải của bạn.
                                    <span class="info-table__tip">Hãy thử nộp lại sau ít phút. Nếu lỗi lặp lại, vui lòng báo quản trị viên.</span>
                                </td>
                            </tr>
                        </tbody>
                    </table>
                </section>

                <section id="languages" class="info-section" aria-labelledby="languages-title">
                    <h2 id="languages-title" class="info-section__title"><span class="info-section__num">4</span>Ngôn ngữ hỗ trợ</h2>
                    <p>Mã nguồn được biên dịch và chạy trong môi trường cách ly trên máy chấm, với bộ công cụ cố định sau:</p>
                    <div class="info-tiles">
                        <div class="info-tile">
                            <div class="info-tile__head">C#</div>
                            <ul class="info-tile__specs">
                                <li><span>Trình biên dịch</span>Roslyn <code>csc</code></li>
                                <li><span>Phiên bản</span>C# 7.3</li>
                                <li><span>Nền tảng</span>.NET Framework 4.x</li>
                                <li><span>Tùy chọn</span><code>-optimize+</code></li>
                            </ul>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head">Python 3</div>
                            <ul class="info-tile__specs">
                                <li><span>Trình thông dịch</span>CPython 3</li>
                                <li><span>Bản phân phối</span>Embeddable</li>
                                <li><span>Chế độ</span><code>-I -B -X utf8</code></li>
                                <li><span>Thư viện</span>Thư viện chuẩn</li>
                            </ul>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head">C++</div>
                            <ul class="info-tile__specs">
                                <li><span>Trình biên dịch</span>MinGW-w64 <code>g++</code></li>
                                <li><span>Chuẩn</span>C++17</li>
                                <li><span>Tối ưu</span><code>-O2</code></li>
                                <li><span>Liên kết</span><code>-static</code></li>
                            </ul>
                        </div>
                    </div>
                    <p>Lệnh in ra màn hình trong lời giải, như <code>print</code> hoặc <code>Console.WriteLine</code>, không ảnh hưởng tới kết quả chấm. Hệ thống chỉ so sánh giá trị mà hàm trả về.</p>
                </section>

                <section id="limits" class="info-section" aria-labelledby="limits-title">
                    <h2 id="limits-title" class="info-section__title"><span class="info-section__num">5</span>Giới hạn và so khớp kết quả</h2>
                    <div class="info-tiles">
                        <div class="info-tile">
                            <div class="info-tile__head">Thời gian</div>
                            <span class="info-tile__value">2000<span class="info-tile__unit">ms</span></span>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head">Bộ nhớ</div>
                            <span class="info-tile__value">256<span class="info-tile__unit">MB</span></span>
                        </div>
                    </div>
                    <ul class="info-list">
                        <li>Đây là giới hạn mặc định cho mỗi test. Quản trị viên có thể đặt giới hạn riêng cho từng bài, hiển thị ngay trên trang đề bài.</li>
                        <li>Mã nguồn mỗi lần nộp dài tối đa 65.536 ký tự.</li>
                        <li>Khi so khớp, khoảng trắng thừa ở cuối dòng và dòng trống ở cuối kết quả được bỏ qua.</li>
                        <li>Với kết quả kiểu số thực, đáp án được chấp nhận nếu sai số tương đối không vượt quá <code>1e-6</code>.</li>
                    </ul>
                </section>

                <section id="scoring" class="info-section" aria-labelledby="scoring-title">
                    <h2 id="scoring-title" class="info-section__title"><span class="info-section__num">6</span>Điểm và bảng xếp hạng</h2>
                    <p>Mỗi bài giải đúng mang lại điểm theo độ khó:</p>
                    <div class="info-tiles">
                        <div class="info-tile">
                            <div class="info-tile__head"><span class="brik-badge brik-badge--easy">Easy</span></div>
                            <span class="info-tile__value">1<span class="info-tile__unit">điểm</span></span>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head"><span class="brik-badge brik-badge--medium">Medium</span></div>
                            <span class="info-tile__value">2<span class="info-tile__unit">điểm</span></span>
                        </div>
                        <div class="info-tile">
                            <div class="info-tile__head"><span class="brik-badge brik-badge--hard">Hard</span></div>
                            <span class="info-tile__value">3<span class="info-tile__unit">điểm</span></span>
                        </div>
                    </div>
                    <ul class="info-list">
                        <li>Mỗi bài chỉ được tính một lần, tại lần <strong>Nộp bài</strong> Accepted đầu tiên. Nộp lại bài đã giải không cộng thêm điểm.</li>
                        <li>Khi bằng điểm, người đạt tổng điểm đó sớm hơn xếp trên; nếu vẫn bằng nhau thì tài khoản tạo sớm hơn xếp trên.</li>
                        <li>Tài khoản quản trị và tài khoản đang bị khóa không xuất hiện trên <a href="~/Leaderboard.aspx" runat="server">bảng xếp hạng</a>.</li>
                    </ul>
                </section>

                <section id="discussion" class="info-section" aria-labelledby="discussion-title">
                    <h2 id="discussion-title" class="info-section__title"><span class="info-section__num">7</span>Thảo luận</h2>
                    <ul class="info-list">
                        <li>Mỗi bài có khu thảo luận riêng. Bạn chỉ có thể bình luận và trả lời sau khi đã nộp bài Accepted bài đó, để tránh lộ lời giải cho người chưa làm.</li>
                        <li>Bạn có thể sửa hoặc xóa bình luận của chính mình. Mỗi bình luận dài tối đa 2.000 ký tự.</li>
                        <li>Mỗi tài khoản được gửi tối đa 5 bình luận trong một phút. Hãy thảo luận lịch sự và không đăng nguyên văn lời giải.</li>
                    </ul>
                </section>

                <section id="faq" class="info-section" aria-labelledby="faq-title">
                    <h2 id="faq-title" class="info-section__title"><span class="info-section__num">8</span>Câu hỏi thường gặp</h2>
                    <div class="info-faq">
                        <details>
                            <summary><span>Lời giải chạy đúng trên máy tôi nhưng lại bị Wrong Answer?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Test ẩn thường bao gồm các trường hợp biên như mảng rỗng, số âm, giá trị rất lớn. Hãy kiểm tra tràn số (dùng <code>long</code> hoặc <code>long long</code>) và chắc chắn hàm trả về đúng kiểu dữ liệu mà đề yêu cầu.</p>
                            </div>
                        </details>
                        <details>
                            <summary><span>Vì sao Chạy thử được Accepted mà Nộp bài lại sai?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Chạy thử chỉ dùng test mẫu, còn Nộp bài chấm thêm các test ẩn lớn và khó hơn. Accepted khi chạy thử chưa đảm bảo lời giải đúng hoàn toàn.</p>
                            </div>
                        </details>
                        <details>
                            <summary><span>Bài nộp của tôi ở trạng thái chờ chấm khá lâu?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Các bài nộp được xếp hàng và chấm lần lượt. Khi nhiều người nộp cùng lúc, bạn có thể phải chờ thêm vài giây. Trang chi tiết bài nộp tự cập nhật khi có kết quả.</p>
                            </div>
                        </details>
                        <details>
                            <summary><span>Tôi có thể xem lại mã nguồn các lần nộp trước không?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Có. Mở trang hồ sơ và chọn mục lịch sử nộp bài để xem mã nguồn, kết quả và thời gian chạy của từng lần nộp. Chỉ bạn và quản trị viên xem được mã nguồn của bạn.</p>
                            </div>
                        </details>
                        <details>
                            <summary><span>Tôi bị khóa tài khoản sau khi đăng nhập sai nhiều lần?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Để chống dò mật khẩu, tài khoản bị khóa tạm thời 15 phút nếu đăng nhập sai 5 lần trong vòng 15 phút. Hãy chờ hết thời gian khóa rồi thử lại, hoặc liên hệ quản trị viên nếu cần hỗ trợ.</p>
                            </div>
                        </details>
                        <details>
                            <summary><span>Làm sao để đổi mật khẩu?</span><i data-lucide="chevron-down" class="info-faq__chevron" aria-hidden="true"></i></summary>
                            <div class="info-faq__answer">
                                <p>Đăng nhập, mở trang hồ sơ và chọn mục cài đặt. Bạn cần nhập mật khẩu hiện tại và mật khẩu mới dài từ 8 đến 128 ký tự.</p>
                            </div>
                        </details>
                    </div>
                </section>

                <div class="info-footnote">
                    <p>
                        Gặp sự cố kỹ thuật hoặc phát hiện lỗi? Vui lòng liên hệ quản trị viên của hệ thống. Xem thêm
                        <a href="~/Terms.aspx" runat="server">Điều khoản sử dụng</a> và
                        <a href="~/Privacy.aspx" runat="server">Chính sách quyền riêng tư</a>.
                    </p>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
