<%@ Page Title="BRIK - Luyện thuật toán và chấm code tự động" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" CodeBehind="Default.aspx.cs" Inherits="BRIK._Default" MetaDescription="Luyện bài toán thuật toán từ Easy đến Hard bằng C#, Python 3, C++. Hệ thống chấm tự động trên test công khai và test ẩn, trả về verdict AC/WA/TLE/MLE/RE/CE." %>
<%@ MasterType VirtualPath="~/Site.Master" %>
<%@ Import Namespace="BRIK.Common" %>
<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/landing.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="hero" aria-labelledby="hero-title">
        <div class="hero__bg" aria-hidden="true">
            <video class="hero__video" autoplay muted loop playsinline preload="metadata" tabindex="-1">
                <source src="<%: ResolveUrl("~/Content/images/code-screen.mp4") %>" type="video/mp4" />
            </video>
            <div class="hero__scrim"></div>
        </div>
        <div class="hero__inner">
            <div class="hero__copy">
                <h1 id="hero-title" class="hero__title">
                    Luyện thuật toán mỗi ngày.<br />
                    <span class="hero__title-accent">Chấm code tức thì.</span>
                </h1>
                <p class="hero__lead">
                    Viết lời giải bằng C#, Python 3 hoặc C++. Hệ thống chạy code trong sandbox Job Object cách ly,
                    chấm trên test công khai và test ẩn, trả về verdict cùng thời gian chạy.
                </p>
                <div class="hero__actions">
                    <a class="lp-btn lp-btn--accent" href="~/Problems/" runat="server">
                        Bắt đầu luyện tập
                        <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                    </a>
                    <a class="lp-btn lp-btn--outline" href="~/Problems/Detail.aspx?slug=two-sum" runat="server">Thử bài Two Sum</a>
                </div>
                <ul class="hero__trust">
                    <li><i data-lucide="code-xml" class="hero__trust-icon" aria-hidden="true"></i>C#, Python 3, C++17</li>
                    <li><i data-lucide="eye-off" class="hero__trust-icon" aria-hidden="true"></i>Chấm test ẩn</li>
                    <li><i data-lucide="shield-check" class="hero__trust-icon" aria-hidden="true"></i>Sandbox an toàn</li>
                </ul>
            </div>
            <div class="hero__demo">
                <figure class="editor" id="editorDemo">
                    <figcaption class="sr-only">Mô phỏng: viết lời giải bài Two Sum, nộp bài và nhận kết quả chấm.</figcaption>
                    <div class="editor__bar">
                        <span class="editor__dots" aria-hidden="true"><span></span><span></span><span></span></span>
                        <span class="editor__title">1. Two Sum</span>
                        <span class="editor__badge">Easy</span>
                        <div class="editor__langs" role="group" aria-label="Chọn ngôn ngữ">
                            <button type="button" class="editor__lang is-active" data-lang="cpp" aria-pressed="true">C++17</button>
                            <button type="button" class="editor__lang" data-lang="python" aria-pressed="false">Python 3</button>
                            <button type="button" class="editor__lang" data-lang="csharp" aria-pressed="false">C#</button>
                        </div>
                    </div>
                    <pre class="editor__code"><code data-role="code"><span class="tok-kw">class</span> <span class="tok-type">Solution</span> {
<span class="tok-kw">public</span><span class="tok-op">:</span>
    <span class="tok-type">vector</span><span class="tok-op">&lt;</span><span class="tok-type">int</span><span class="tok-op">&gt;</span> <span class="tok-fn">twoSum</span>(<span class="tok-type">vector</span><span class="tok-op">&lt;</span><span class="tok-type">int</span><span class="tok-op">&gt;&amp;</span> <span class="tok-param">nums</span>, <span class="tok-type">int</span> <span class="tok-param">target</span>) {
        <span class="tok-type">unordered_map</span><span class="tok-op">&lt;</span><span class="tok-type">int</span>, <span class="tok-type">int</span><span class="tok-op">&gt;</span> <span class="tok-param">seen</span>;
        <span class="tok-kw">for</span> (<span class="tok-type">int</span> <span class="tok-param">i</span> <span class="tok-op">=</span> <span class="tok-num">0</span>; <span class="tok-param">i</span> <span class="tok-op">&lt;</span> (<span class="tok-type">int</span>)<span class="tok-param">nums</span>.<span class="tok-fn">size</span>(); <span class="tok-param">i</span><span class="tok-op">++</span>) {
            <span class="tok-kw">auto</span> <span class="tok-param">it</span> <span class="tok-op">=</span> <span class="tok-param">seen</span>.<span class="tok-fn">find</span>(<span class="tok-param">target</span> <span class="tok-op">-</span> <span class="tok-param">nums</span>[<span class="tok-param">i</span>]);
            <span class="tok-kw">if</span> (<span class="tok-param">it</span> <span class="tok-op">!=</span> <span class="tok-param">seen</span>.<span class="tok-fn">end</span>()) <span class="tok-kw">return</span> {<span class="tok-param">it</span><span class="tok-op">-&gt;</span><span class="tok-param">second</span>, <span class="tok-param">i</span>};
            <span class="tok-param">seen</span>[<span class="tok-param">nums</span>[<span class="tok-param">i</span>]] <span class="tok-op">=</span> <span class="tok-param">i</span>;
        }
        <span class="tok-kw">return</span> {};
    }
};</code><span class="editor__cursor" aria-hidden="true"></span></pre>
                    <div class="editor__status" data-state="done" role="status" aria-live="polite">
                        <div class="editor__state editor__state--typing">Đang viết lời giải…</div>
                        <div class="editor__state editor__state--pending">
                            <i data-lucide="loader-circle" class="editor__spinner" aria-hidden="true"></i>
                            <span><b>Pending</b> · đã nhận bài nộp</span>
                        </div>
                        <div class="editor__state editor__state--running">
                            <div class="editor__run-row">
                                <span>
                                    <b>Running</b> · test <span aria-hidden="true"><span data-role="test-count">0</span> / 25</span>
                                </span>
                                <span data-role="lang-name">C++17</span>
                            </div>
                            <div class="editor__progress" aria-hidden="true">
                                <span class="editor__progress-fill" data-role="progress"></span>
                            </div>
                        </div>
                        <div class="editor__state editor__state--done">
                            <span class="editor__verdict">
                                <i data-lucide="check" class="editor__verdict-icon" aria-hidden="true"></i>
                                Accepted
                            </span>
                            <span class="editor__metric">25 / 25 test</span>
                            <span class="editor__metric" data-role="runtime">38 ms</span>
                            <span class="editor__metric" data-role="percentile">nhanh hơn 82,5%</span>
                            <button type="button" class="editor__replay" data-role="replay">
                                <i data-lucide="rotate-ccw" class="editor__replay-icon" aria-hidden="true"></i>
                                <span>Xem lại</span>
                            </button>
                        </div>
                    </div>
                </figure>
            </div>
        </div>
    </section>

    <section class="stats" aria-labelledby="stats-title">
        <h2 id="stats-title" class="sr-only">Thông tin hệ thống chấm</h2>
        <dl class="stats__grid">
            <div class="stats__item">
                <dt class="stats__label">ngôn ngữ lập trình</dt>
                <dd class="stats__value">3</dd>
                <dd class="stats__caption">C#, Python 3, C++17</dd>
            </div>
            <div class="stats__item">
                <dt class="stats__label">mức độ khó</dt>
                <dd class="stats__value">3</dd>
                <dd class="stats__caption">Easy · Medium · Hard</dd>
            </div>
            <div class="stats__item">
                <dt class="stats__label">loại verdict</dt>
                <dd class="stats__value">6</dd>
                <dd class="stats__caption">AC, WA, TLE, MLE, RE, CE</dd>
            </div>
            <div class="stats__item">
                <dt class="stats__label">bộ test mỗi bài</dt>
                <dd class="stats__value">2</dd>
                <dd class="stats__caption">test công khai và test ẩn</dd>
            </div>
        </dl>
    </section>

    <section class="lp-section lp-section--muted" aria-labelledby="topics-title">
        <div class="lp-container">
            <div class="section-header">
                <div>
                    <p class="lp-eyebrow">Lộ trình học tập</p>
                    <h2 id="topics-title" class="lp-h2">Chủ đề thuật toán trọng tâm</h2>
                </div>
                <a class="section-link" href="~/Problems/" runat="server">
                    <span>Tất cả bài tập</span>
                    <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                </a>
            </div>
            <div class="roadmap-grid">
                <a class="roadmap-card" href="~/Problems/?tag=Array" runat="server">
                    <div class="roadmap-card__head">
                        <span class="roadmap-card__icon" aria-hidden="true">
                            <i data-lucide="layers" aria-hidden="true"></i>
                        </span>
                        <span class="roadmap-card__num">01</span>
                        <i data-lucide="arrow-up-right" class="roadmap-card__arrow" aria-hidden="true"></i>
                    </div>
                    <h3 class="roadmap-card__title">Mảng &amp; Hash Table</h3>
                    <p class="roadmap-card__desc">Tra cứu O(1), mảng tiền tố và đếm tần suất.</p>
                </a>
                <a class="roadmap-card" href="~/Problems/?tag=Two%20Pointers" runat="server">
                    <div class="roadmap-card__head">
                        <span class="roadmap-card__icon" aria-hidden="true">
                            <i data-lucide="code-xml" aria-hidden="true"></i>
                        </span>
                        <span class="roadmap-card__num">02</span>
                        <i data-lucide="arrow-up-right" class="roadmap-card__arrow" aria-hidden="true"></i>
                    </div>
                    <h3 class="roadmap-card__title">Hai con trỏ &amp; Chuỗi</h3>
                    <p class="roadmap-card__desc">Duyệt hai đầu, cửa sổ trượt (sliding window) tối ưu O(N).</p>
                </a>
                <a class="roadmap-card" href="~/Problems/?tag=Dynamic%20Programming" runat="server">
                    <div class="roadmap-card__head">
                        <span class="roadmap-card__icon" aria-hidden="true">
                            <i data-lucide="cpu" aria-hidden="true"></i>
                        </span>
                        <span class="roadmap-card__num">03</span>
                        <i data-lucide="arrow-up-right" class="roadmap-card__arrow" aria-hidden="true"></i>
                    </div>
                    <h3 class="roadmap-card__title">Quy hoạch động</h3>
                    <p class="roadmap-card__desc">Chia bài toán con, bảng phương án và đệ quy có nhớ.</p>
                </a>
                <a class="roadmap-card" href="~/Problems/?tag=Math" runat="server">
                    <div class="roadmap-card__head">
                        <span class="roadmap-card__icon" aria-hidden="true">
                            <i data-lucide="sigma" aria-hidden="true"></i>
                        </span>
                        <span class="roadmap-card__num">04</span>
                        <i data-lucide="arrow-up-right" class="roadmap-card__arrow" aria-hidden="true"></i>
                    </div>
                    <h3 class="roadmap-card__title">Toán học</h3>
                    <p class="roadmap-card__desc">Số học, ước chung, đồng dư và các mẹo tính nhanh.</p>
                </a>
            </div>
        </div>
    </section>

    <section class="lp-section lp-section--dark" aria-labelledby="tiers-title">
        <div class="lp-container">
            <div class="section-header">
                <div>
                    <p class="lp-eyebrow">Kho bài tập</p>
                    <h2 id="tiers-title" class="lp-h2">Thử sức từ Easy đến Hard</h2>
                </div>
                <a class="section-link" href="~/Problems/" runat="server">
                    <span>Toàn bộ bài tập</span>
                    <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                </a>
            </div>
            <div class="tiers">
                <article class="tier tier--easy">
                    <div class="tier__head">
                        <h3 class="tier__name">Easy</h3>
                        <p class="tier__points"><b>1</b> điểm / bài</p>
                    </div>
                    <p class="tier__summary">Làm quen mảng, chuỗi, hash table.</p>
                    <a class="tier__all" href="~/Problems/?difficulty=Easy" runat="server">
                        <span>Xem bài Easy</span>
                        <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                    </a>
                </article>
                <article class="tier tier--medium">
                    <div class="tier__head">
                        <h3 class="tier__name">Medium</h3>
                        <p class="tier__points"><b>2</b> điểm / bài</p>
                    </div>
                    <p class="tier__summary">Quy hoạch động, hai con trỏ, ngăn xếp.</p>
                    <a class="tier__all" href="~/Problems/?difficulty=Medium" runat="server">
                        <span>Xem bài Medium</span>
                        <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                    </a>
                </article>
                <article class="tier tier--hard">
                    <div class="tier__head">
                        <h3 class="tier__name">Hard</h3>
                        <p class="tier__points"><b>3</b> điểm / bài</p>
                    </div>
                    <p class="tier__summary">Cấu trúc dữ liệu và thuật toán nâng cao.</p>
                    <a class="tier__all" href="~/Problems/?difficulty=Hard" runat="server">
                        <span>Xem bài Hard</span>
                        <i data-lucide="arrow-up-right" class="icon-arrow" aria-hidden="true"></i>
                    </a>
                </article>
            </div>
        </div>
    </section>

    <section class="cta lp-grid" aria-labelledby="cta-title">
        <div class="lp-container">
            <h2 id="cta-title" class="cta__title">Bắt đầu giải bài toán đầu tiên</h2>
            <p class="cta__lead">Không cần cài đặt môi trường. Mở trình duyệt, chọn bài và bắt đầu viết code ngay.</p>
            <div class="cta__actions">
                <a class="lp-btn lp-btn--accent" href="~/Problems/" runat="server">Xem danh sách bài</a>
                <asp:PlaceHolder ID="phCtaRegister" runat="server">
                    <a class="lp-btn lp-btn--outline" href="~/Account/Register.aspx" runat="server" data-auth-modal="register">Tạo tài khoản</a>
                </asp:PlaceHolder>
            </div>
        </div>
    </section>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: Asset.Url("~/Scripts/editor-demo.js") %>"></script>
</asp:Content>
