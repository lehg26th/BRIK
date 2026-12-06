<%@ Page Title="Bảng điều khiển quản trị" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="BRIK.Admin.Default" Async="true" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div data-adm-page="overview">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title">Bảng điều khiển quản trị</h1>
                <p class="adm-page-sub">Tổng quan tình trạng dữ liệu, tài nguyên và hoạt động hệ thống BRIK</p>
            </div>
            <div class="adm-page-actions">
                <a href="<%: ResolveUrl("~/Admin/ProblemEdit.aspx") %>" class="adm-btn-primary">
                    <i data-lucide="plus" aria-hidden="true"></i>
                    <span>Thêm bài toán mới</span>
                </a>
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="adm-alert adm-alert--danger" role="alert">
            <i data-lucide="circle-alert" class="adm-alert__icon" aria-hidden="true"></i>
            <span class="adm-alert__text"><asp:Literal ID="litError" runat="server" Mode="Encode" /></span>
            <button type="button" class="adm-alert__close" data-adm-alert-close="true" aria-label="Đóng thông báo" title="Đóng thông báo">
                <i data-lucide="x" aria-hidden="true"></i>
            </button>
        </asp:Panel>

        <asp:Panel ID="pnlOverview" runat="server">
            <div class="adm-stats-grid">
                <div class="adm-stat-card">
                    <span class="adm-stat-card__lbl">Bài toán trong kho</span>
                    <div class="adm-stat-card__val">
                        <asp:Literal ID="litProblemCount" runat="server" Mode="Encode" Text="0" />
                    </div>
                    <div class="adm-stat-card__desc">
                        <span class="adm-stat-chip"><asp:Literal ID="litPublishedCount" runat="server" Mode="Encode" Text="0" /> xuất bản</span>
                        <span class="adm-stat-chip"><asp:Literal ID="litDraftCount" runat="server" Mode="Encode" Text="0" /> nháp</span>
                        <span class="adm-stat-chip"><asp:Literal ID="litArchivedCount" runat="server" Mode="Encode" Text="0" /> lưu trữ</span>
                    </div>
                    <div class="adm-stat-card__footer">
                        <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-stat-card__link">
                            <span>Quản lý bài toán</span>
                            <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                        </a>
                    </div>
                </div>

                <div class="adm-stat-card">
                    <span class="adm-stat-card__lbl">Người dùng đã đăng ký</span>
                    <div class="adm-stat-card__val">
                        <asp:Literal ID="litUserCount" runat="server" Mode="Encode" Text="0" />
                    </div>
                    <div class="adm-stat-card__desc">
                        <span class="adm-stat-chip"><asp:Literal ID="litAdminUserCount" runat="server" Mode="Encode" Text="0" /> quản trị</span>
                        <span class="adm-stat-chip"><asp:Literal ID="litLockedUserCount" runat="server" Mode="Encode" Text="0" /> đang khóa</span>
                    </div>
                    <div class="adm-stat-card__footer">
                        <a href="<%: ResolveUrl("~/Admin/Users.aspx") %>" class="adm-stat-card__link">
                            <span>Quản lý tài khoản</span>
                            <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                        </a>
                    </div>
                </div>

                <div class="adm-stat-card">
                    <span class="adm-stat-card__lbl">Lượt nộp bài chấm điểm</span>
                    <div class="adm-stat-card__val">
                        <asp:Literal ID="litSubmissionCount" runat="server" Mode="Encode" Text="0" />
                    </div>
                    <div class="adm-stat-card__desc">
                        <span class="adm-stat-chip"><asp:Literal ID="litCompletedSubmitCount" runat="server" Mode="Encode" Text="0" /> đã chấm</span>
                        <span class="adm-stat-chip">Tỉ lệ AC <asp:Literal ID="litAcceptanceRate" runat="server" Mode="Encode" Text="0" />%</span>
                    </div>
                    <div class="adm-stat-card__footer">
                        <a href="<%: ResolveUrl("~/Admin/Submissions.aspx") %>" class="adm-stat-card__link">
                            <span>Xem tất cả bài nộp</span>
                            <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                        </a>
                    </div>
                </div>

                <div class="adm-stat-card">
                    <span class="adm-stat-card__lbl">Chủ đề thuật toán</span>
                    <div class="adm-stat-card__val">
                        <asp:Literal ID="litTagCount" runat="server" Mode="Encode" Text="0" />
                    </div>
                    <div class="adm-stat-card__desc">Thẻ phân loại kỹ năng bài toán</div>
                    <div class="adm-stat-card__footer">
                        <a href="<%: ResolveUrl("~/Admin/Tags.aspx") %>" class="adm-stat-card__link">
                            <span>Quản lý tags</span>
                            <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                        </a>
                    </div>
                </div>
            </div>

            <div class="adm-card">
                <div class="adm-card__header">
                    <h2 class="adm-card__title">
                        <span>Lối tắt nhanh</span>
                    </h2>
                </div>
                <div class="adm-quick-grid">
                    <a href="<%: ResolveUrl("~/Admin/ProblemEdit.aspx") %>" class="adm-quick-card" title="Khởi tạo đề bài, thiết lập giới hạn thời gian &amp; bộ nhớ">
                        <div class="adm-quick-card__icon adm-quick-card__icon--primary">
                            <i data-lucide="plus-circle" aria-hidden="true"></i>
                        </div>
                        <span class="adm-quick-card__title">Thêm bài toán mới</span>
                        <i data-lucide="arrow-up-right" class="adm-quick-card__arrow" aria-hidden="true"></i>
                    </a>

                    <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-quick-card" title="Chỉnh sửa nội dung, xuất bản hoặc lưu trữ bài toán">
                        <div class="adm-quick-card__icon adm-quick-card__icon--sky">
                            <i data-lucide="code-2" aria-hidden="true"></i>
                        </div>
                        <span class="adm-quick-card__title">Danh sách bài toán</span>
                        <i data-lucide="arrow-up-right" class="adm-quick-card__arrow" aria-hidden="true"></i>
                    </a>

                    <a href="<%: ResolveUrl("~/Admin/TestCases.aspx") %>" class="adm-quick-card" title="Cập nhật dữ liệu kiểm thử input/output cho các bài tập">
                        <div class="adm-quick-card__icon adm-quick-card__icon--emerald">
                            <i data-lucide="flask-conical" aria-hidden="true"></i>
                        </div>
                        <span class="adm-quick-card__title">Test cases</span>
                        <i data-lucide="arrow-up-right" class="adm-quick-card__arrow" aria-hidden="true"></i>
                    </a>

                    <a href="<%: ResolveUrl("~/Admin/Tags.aspx") %>" class="adm-quick-card" title="Tạo, đổi tên và xóa các chủ đề thuật toán">
                        <div class="adm-quick-card__icon adm-quick-card__icon--amber">
                            <i data-lucide="tags" aria-hidden="true"></i>
                        </div>
                        <span class="adm-quick-card__title">Tags</span>
                        <i data-lucide="arrow-up-right" class="adm-quick-card__arrow" aria-hidden="true"></i>
                    </a>

                    <a href="<%: ResolveUrl("~/Admin/Users.aspx") %>" class="adm-quick-card" title="Khóa/mở khóa tài khoản, phân quyền quản trị viên">
                        <div class="adm-quick-card__icon">
                            <i data-lucide="users" aria-hidden="true"></i>
                        </div>
                        <span class="adm-quick-card__title">Người dùng</span>
                        <i data-lucide="arrow-up-right" class="adm-quick-card__arrow" aria-hidden="true"></i>
                    </a>
                </div>
            </div>

            <div class="adm-card">
                <div class="adm-card__header">
                    <h2 class="adm-card__title">
                        <span>Trạng thái hệ thống</span>
                    </h2>
                    <div class="adm-sys-header-meta">
                        <span class="adm-sys-timestamp">
                            <asp:Literal ID="litSystemCheckedAt" runat="server" Mode="Encode" />
                        </span>
                        <button type="button" class="adm-refresh-btn adm-refresh-btn--sm" data-adm-refresh="true" title="Làm mới dữ liệu" aria-label="Làm mới dữ liệu">
                            <i data-lucide="rotate-cw" aria-hidden="true"></i>
                        </button>
                    </div>
                </div>
                <div class="adm-sys-status">
                    <div class="adm-sys-item">
                        <div class="adm-sys-icon">
                            <i data-lucide="cpu" aria-hidden="true"></i>
                        </div>
                        <div class="adm-sys-info">
                            <span class="adm-sys-lbl">Bộ chấm</span>
                            <span class="adm-sys-val">
                                <span id="dotJudgeStatus" runat="server" class="adm-dot adm-dot--online"></span>
                                <asp:Literal ID="litJudgeStatus" runat="server" Mode="Encode" />
                            </span>
                        </div>
                    </div>

                    <div class="adm-sys-item">
                        <div class="adm-sys-icon">
                            <i data-lucide="database" aria-hidden="true"></i>
                        </div>
                        <div class="adm-sys-info">
                            <span class="adm-sys-lbl">Cơ sở dữ liệu</span>
                            <span class="adm-sys-val">
                                <span id="dotDbStatus" runat="server" class="adm-dot adm-dot--online"></span>
                                <asp:Literal ID="litDbStatus" runat="server" Mode="Encode" />
                            </span>
                        </div>
                    </div>

                    <div class="adm-sys-item">
                        <div class="adm-sys-icon">
                            <i data-lucide="layers" aria-hidden="true"></i>
                        </div>
                        <div class="adm-sys-info">
                            <span class="adm-sys-lbl">Hàng đợi</span>
                            <span class="adm-sys-val">
                                <span id="dotQueueStatus" runat="server" class="adm-dot adm-dot--online"></span>
                                <asp:Literal ID="litQueueStatus" runat="server" Mode="Encode" />
                            </span>
                        </div>
                    </div>

                    <div class="adm-sys-item">
                        <div class="adm-sys-icon">
                            <i data-lucide="shield-check" aria-hidden="true"></i>
                        </div>
                        <div class="adm-sys-info">
                            <span class="adm-sys-lbl">Bảo mật</span>
                            <span class="adm-sys-val">
                                <span class="adm-dot adm-dot--online"></span>
                                <span><span class="sr-only">Đang bật </span>CSRF &amp; Auth</span>
                            </span>
                        </div>
                    </div>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
