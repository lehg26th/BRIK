<%@ Page Title="Sơ đồ trang" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true"
    CodeBehind="Sitemap.aspx.cs" Inherits="BRIK.SitemapPage" %>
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
                <li aria-current="page">Sơ đồ trang</li>
            </ol>
        </nav>

        <header class="info-hero">
            <div class="info-hero__text">
                <h1 class="info-hero__title">Sơ đồ trang</h1>
                <p class="info-hero__lead">
                    Toàn bộ các khu vực của BRIK ở cùng một nơi: kho bài tập, bảng xếp hạng, tài khoản, hướng dẫn và các trang chính sách.
                </p>
            </div>
        </header>

        <div class="sm-grid">
            <section class="sm-card" aria-labelledby="smPracticeTitle">
                <div class="sm-card__head">
                    <h2 id="smPracticeTitle" class="sm-card__title">Luyện tập</h2>
                    <p class="sm-card__desc">Kho bài tập và thứ hạng cộng đồng</p>
                </div>
                <ul class="sm-list">
                    <li>
                        <a class="sm-link" href="~/Problems/" runat="server">
                            <span class="sm-link__label">Tất cả bài tập</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Problems/?difficulty=Easy" runat="server">
                            <span class="sm-link__label">Bài cơ bản</span>
                            <span class="brik-badge brik-badge--easy">Easy</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Problems/?difficulty=Medium" runat="server">
                            <span class="sm-link__label">Bài trung cấp</span>
                            <span class="brik-badge brik-badge--medium">Medium</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Problems/?difficulty=Hard" runat="server">
                            <span class="sm-link__label">Bài nâng cao</span>
                            <span class="brik-badge brik-badge--hard">Hard</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Leaderboard.aspx" runat="server">
                            <span class="sm-link__label">Bảng xếp hạng</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                </ul>
            </section>

            <section class="sm-card" aria-labelledby="smAccountTitle">
                <div class="sm-card__head">
                    <h2 id="smAccountTitle" class="sm-card__title">Tài khoản</h2>
                    <p class="sm-card__desc">Hồ sơ, tiến độ và cài đặt cá nhân</p>
                </div>
                <ul class="sm-list">
                    <asp:PlaceHolder ID="phGuestLinks" runat="server">
                        <li>
                            <a class="sm-link" href="~/Account/Login.aspx" runat="server" data-auth-modal="login">
                                <span class="sm-link__label">Đăng nhập</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Account/Register.aspx" runat="server" data-auth-modal="register">
                                <span class="sm-link__label">Đăng ký tài khoản</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                    </asp:PlaceHolder>
                    <asp:PlaceHolder ID="phMemberLinks" runat="server" Visible="false">
                        <li>
                            <a class="sm-link" href="~/Account/Profile.aspx" runat="server">
                                <span class="sm-link__label">Hồ sơ cá nhân</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Account/Profile.aspx#submissions" runat="server">
                                <span class="sm-link__label">Lịch sử nộp bài</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Account/Profile.aspx#settings" runat="server">
                                <span class="sm-link__label">Cài đặt tài khoản</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                    </asp:PlaceHolder>
                </ul>
            </section>

            <section class="sm-card" aria-labelledby="smGuideTitle">
                <div class="sm-card__head">
                    <h2 id="smGuideTitle" class="sm-card__title">Hướng dẫn</h2>
                    <p class="sm-card__desc">Những điều cần biết trước khi nộp bài</p>
                </div>
                <ul class="sm-list">
                    <li>
                        <a class="sm-link" href="~/Help.aspx#getting-started" runat="server">
                            <span class="sm-link__label">Bắt đầu nhanh</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Help.aspx#verdicts" runat="server">
                            <span class="sm-link__label">Ý nghĩa kết quả chấm</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Help.aspx#languages" runat="server">
                            <span class="sm-link__label">Ngôn ngữ hỗ trợ</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Help.aspx#scoring" runat="server">
                            <span class="sm-link__label">Cách tính điểm</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Help.aspx#faq" runat="server">
                            <span class="sm-link__label">Câu hỏi thường gặp</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                </ul>
            </section>

            <section class="sm-card" aria-labelledby="smLegalTitle">
                <div class="sm-card__head">
                    <h2 id="smLegalTitle" class="sm-card__title">Hỗ trợ và chính sách</h2>
                    <p class="sm-card__desc">Trợ giúp, điều khoản và quyền riêng tư</p>
                </div>
                <ul class="sm-list">
                    <li>
                        <a class="sm-link" href="~/Help.aspx" runat="server">
                            <span class="sm-link__label">Trung tâm trợ giúp</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Terms.aspx" runat="server">
                            <span class="sm-link__label">Điều khoản sử dụng</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                    <li>
                        <a class="sm-link" href="~/Privacy.aspx" runat="server">
                            <span class="sm-link__label">Quyền riêng tư</span>
                            <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                        </a>
                    </li>
                </ul>
            </section>

            <asp:PlaceHolder ID="phAdminGroup" runat="server" Visible="false">
                <section class="sm-card" aria-labelledby="smAdminTitle">
                    <div class="sm-card__head">
                        <h2 id="smAdminTitle" class="sm-card__title">Quản trị</h2>
                        <p class="sm-card__desc">Chỉ hiển thị với quản trị viên</p>
                    </div>
                    <ul class="sm-list">
                        <li>
                            <a class="sm-link" href="~/Admin/Default.aspx" runat="server">
                                <span class="sm-link__label">Tổng quan</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Admin/Problems.aspx" runat="server">
                                <span class="sm-link__label">Bài toán</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Admin/TestCases.aspx" runat="server">
                                <span class="sm-link__label">Test cases</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Admin/Tags.aspx" runat="server">
                                <span class="sm-link__label">Tags</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Admin/Users.aspx" runat="server">
                                <span class="sm-link__label">Người dùng</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                        <li>
                            <a class="sm-link" href="~/Admin/Submissions.aspx" runat="server">
                                <span class="sm-link__label">Toàn bộ bài nộp</span>
                                <i data-lucide="arrow-up-right" class="sm-link__arrow" aria-hidden="true"></i>
                            </a>
                        </li>
                    </ul>
                </section>
            </asp:PlaceHolder>
        </div>
    </div>
</asp:Content>
