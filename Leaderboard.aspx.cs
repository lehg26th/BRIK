using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.ModelBinding;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;
using BRIK.Domain.Enums;

namespace BRIK
{
    public partial class Leaderboard : Page
    {
        private static readonly int[] AllowedPageSizes = { 10, 20, 50 };
        private const string ChevronLeftSvg = "<svg class=\"pg__icon\" width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\"><polyline points=\"15 18 9 12 15 6\"></polyline></svg>";
        private const string ChevronRightSvg = "<svg class=\"pg__icon\" width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\"><polyline points=\"9 18 15 12 9 6\"></polyline></svg>";

        private readonly ILeaderboardQueries _leaderboard;
        private readonly ICurrentUser _currentUser;

        protected Leaderboard()
        {
        }

        public Leaderboard(ILeaderboardQueries leaderboard, ICurrentUser currentUser)
        {
            if (leaderboard == null) throw new ArgumentNullException("leaderboard");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _leaderboard = leaderboard;
            _currentUser = currentUser;
        }

        protected int TotalRankedCount { get; private set; }

        protected bool HasActiveFilter
        {
            get
            {
                return !string.IsNullOrEmpty(ActiveSearch)
                    || !string.IsNullOrEmpty(ActiveDifficulty)
                    || !string.IsNullOrEmpty(ActiveSort);
            }
        }

        private string ActiveSearch
        {
            get
            {
                string raw = Request.QueryString["q"];
                return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
            }
        }

        private string ActiveDifficulty
        {
            get
            {
                Difficulty? parsed = ParseDifficultyFilter(Request.QueryString["diff"]);
                return parsed.HasValue ? parsed.Value.ToString() : string.Empty;
            }
        }

        private string ActiveSort
        {
            get { return NormalizeSortKey(Request.QueryString["sort"]); }
        }

        private int ActivePageSize
        {
            get { return ParsePageSize(Request.QueryString["size"]); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            pager.PageSize = ActivePageSize;
            phPager.Visible = true;
            divPagerButtons.Visible = true;

            if (!IsPostBack)
            {
                ddlPageSize.SelectedValue = ActivePageSize.ToString(CultureInfo.InvariantCulture);
                txtSearch.Text = ActiveSearch;
                ddlDifficulty.SelectedValue = ActiveDifficulty;
                ddlSort.SelectedValue = ActiveSort;

                RegisterAsyncTask(new PageAsyncTask(LoadSidebarAsync));
            }
        }

        protected void Page_PreRenderComplete(object sender, EventArgs e)
        {
            if (Response.IsRequestBeingRedirected)
            {
                return;
            }

            phPager.Visible = true;
            divPager.Attributes["hidden"] = TotalRankedCount > 0 ? null : "hidden";
            if (TotalRankedCount == 0)
            {
                litPagerRange.Text = "0";
                litPagerTotal.Text = "0";
                return;
            }

            int pageSize = pager.PageSize > 0 ? pager.PageSize : LeaderboardQueries.DefaultPageSize;
            int totalPages = Math.Max(1, (TotalRankedCount + pageSize - 1) / pageSize);
            int currentPage = (pager.StartRowIndex / pageSize) + 1;

            int from = pager.StartRowIndex + 1;
            int to = Math.Min(pager.StartRowIndex + pageSize, TotalRankedCount);

            litPagerRange.Text = currentPage <= totalPages
                ? string.Format(CultureInfo.CurrentCulture, "{0:N0}–{1:N0}", from, to)
                : "0";
            litPagerTotal.Text = TotalRankedCount.ToString("N0", CultureInfo.CurrentCulture);

            divPagerButtons.Visible = true;
            Literal litButtons = FindControlRecursive<Literal>(pager, "litPagerButtons");
            if (litButtons != null)
            {
                int safePage = Math.Min(Math.Max(1, currentPage), totalPages);
                litButtons.Text = BuildPagerHtml(safePage, totalPages);
            }
        }

        /// <summary>
        /// Model Binding SelectMethod: reads filter/sort parameters from query string and paging from DataPager (F-34).
        /// </summary>
        public IEnumerable<LeaderboardEntryDto> GetLeaderboard(
            [QueryString("q")] string search,
            [QueryString("diff")] string rawDifficulty,
            [QueryString("sort")] string rawSort,
            int startRowIndex,
            int maximumRows,
            out int totalRowCount)
        {
            if (Response.IsRequestBeingRedirected)
            {
                TotalRankedCount = 0;
                totalRowCount = 0;
                return Array.Empty<LeaderboardEntryDto>();
            }

            var filter = new LeaderboardFilterOptions
            {
                Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                DifficultyFilter = ParseDifficultyFilter(rawDifficulty),
                Sort = ParseSort(rawSort)
            };

            int safeTake = Math.Min(Math.Max(maximumRows, 1), LeaderboardQueries.MaxPageSize);
            PagedResult<LeaderboardEntryDto> page = _leaderboard.GetPage(filter, startRowIndex, safeTake);

            TotalRankedCount = page.Total;
            totalRowCount = page.Total;
            return page.Items;
        }

        protected void Filter_Click(object sender, EventArgs e)
        {
            RedirectWithFilters(txtSearch.Text, ddlDifficulty.SelectedValue, ddlSort.SelectedValue, ActivePageSize);
        }

        protected void ddlPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            int nextSize = ParsePageSize(ddlPageSize.SelectedValue);
            RedirectWithFilters(txtSearch.Text, ddlDifficulty.SelectedValue, ddlSort.SelectedValue, nextSize);
        }

        protected string RowCssClass(int userId)
        {
            if (_currentUser.IsAuthenticated && _currentUser.UserId.HasValue && _currentUser.UserId.Value == userId)
            {
                return "lb-row is-current-user";
            }

            return "lb-row";
        }

        protected static string GetRankCssClass(int rank)
        {
            if (rank == 1) return "lb-rank-num lb-rank-num--1";
            if (rank == 2) return "lb-rank-num lb-rank-num--2";
            if (rank == 3) return "lb-rank-num lb-rank-num--3";
            return "lb-rank-num";
        }

        protected static string GetAvatarInitial(string userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                return "U";
            }

            return userName.Trim().Substring(0, 1).ToUpperInvariant();
        }

        private async Task LoadSidebarAsync(CancellationToken cancellationToken)
        {
            LeaderboardCommunityStatsDto stats = await _leaderboard.GetCommunityStatsAsync(cancellationToken);
            if (stats != null)
            {
                litStatRankedUsers.Text = stats.RankedUsers.ToString("N0", CultureInfo.CurrentCulture);
                litStatSubmissions.Text = stats.JudgedSubmissions.ToString("N0", CultureInfo.CurrentCulture);
                litStatTotalProblems.Text = stats.PublishedProblems.ToString("N0", CultureInfo.CurrentCulture);
            }

            if (!_currentUser.IsAuthenticated)
            {
                phMyRankAuth.Visible = false;
                phMyRankGuest.Visible = true;
                lnkMyRankQuick.HRef = ResolveUrl("~/Account/Login.aspx?ReturnUrl=" + Uri.EscapeDataString("~/Leaderboard.aspx"));
                lnkMyRankQuick.Attributes["data-auth-modal"] = "login";
                return;
            }

            phMyRankAuth.Visible = true;
            phMyRankGuest.Visible = false;

            string currentUserName = _currentUser.UserName ?? "user";
            litMyAvatarInitial.Text = GetAvatarInitial(currentUserName);
            litMyName.Text = currentUserName;

            UserRankSummaryDto summary = await _leaderboard.GetCurrentUserRankAsync(cancellationToken);
            if (summary == null)
            {
                litMyRole.Text = _currentUser.IsAdmin ? "Quản trị viên (không xếp hạng)" : "Chưa xếp hạng";
                litMyRank.Text = "--";
                litMyPoints.Text = "--";
                litMySolved.Text = "--";
                if (_currentUser.IsAdmin)
                {
                    lnkMyRankCta.HRef = ResolveUrl("~/Admin/");
                    lnkMyRankCta.InnerText = "Về trang quản trị";
                }
                else
                {
                    lnkMyRankCta.HRef = ResolveUrl("~/Problems/");
                    lnkMyRankCta.InnerText = "Giải thêm bài";
                }

                lnkMyRankQuick.HRef = "#";
                lnkMyRankQuick.Attributes["data-lb-unranked"] = "true";
                return;
            }

            litMyRole.Text = "Thành viên";
            litMyRank.Text = "#" + summary.Rank.ToString(CultureInfo.InvariantCulture);
            litMyPoints.Text = summary.TotalPoints.ToString("N0", CultureInfo.CurrentCulture);
            litMySolved.Text = (summary.EasyCount + summary.MediumCount + summary.HardCount).ToString("N0", CultureInfo.CurrentCulture);
            lnkMyRankCta.HRef = ResolveUrl("~/Problems/");
            lnkMyRankCta.InnerText = "Giải thêm bài";

            int pageSize = ActivePageSize;
            int targetPage = ((summary.Rank - 1) / pageSize) + 1;
            lnkMyRankQuick.HRef = BuildPageUrl(targetPage, pageSize, string.Empty, string.Empty, string.Empty)
                + "#rank-" + summary.Rank.ToString(CultureInfo.InvariantCulture);
        }

        private void RedirectWithFilters(string search, string rawDifficulty, string rawSort, int pageSize)
        {
            Difficulty? diff = ParseDifficultyFilter(rawDifficulty);
            string diffParam = diff.HasValue ? diff.Value.ToString() : string.Empty;
            string sortParam = NormalizeSortKey(rawSort);
            string trimmedSearch = string.IsNullOrWhiteSpace(search) ? string.Empty : search.Trim();

            string url = BuildPageUrl(1, pageSize, trimmedSearch, diffParam, sortParam);
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string BuildPageUrl(int pageNumber, int pageSize, string search, string difficulty, string sort)
        {
            var queryParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                queryParts.Add("q=" + Uri.EscapeDataString(search.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(difficulty))
            {
                queryParts.Add("diff=" + Uri.EscapeDataString(difficulty));
            }

            if (!string.IsNullOrWhiteSpace(sort))
            {
                queryParts.Add("sort=" + Uri.EscapeDataString(sort));
            }

            if (pageSize != LeaderboardQueries.DefaultPageSize && Array.IndexOf(AllowedPageSizes, pageSize) >= 0)
            {
                queryParts.Add("size=" + pageSize.ToString(CultureInfo.InvariantCulture));
            }

            if (pageNumber > 1)
            {
                queryParts.Add("page=" + pageNumber.ToString(CultureInfo.InvariantCulture));
            }

            string url = ResolveUrl("~/Leaderboard.aspx");
            if (queryParts.Count > 0)
            {
                url += "?" + string.Join("&", queryParts);
            }

            return url;
        }

        private string BuildPagerHtml(int currentPage, int totalPages)
        {
            var sb = new StringBuilder();
            int pageSize = ActivePageSize;
            string search = ActiveSearch;
            string difficulty = ActiveDifficulty;
            string sort = ActiveSort;

            if (currentPage > 1)
            {
                sb.Append("<a class=\"pg__nav\" href=\"")
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage - 1, pageSize, search, difficulty, sort)))
                  .Append("\" aria-label=\"Trang trước\">")
                  .Append(ChevronLeftSvg)
                  .Append("<span class=\"pg__nav-text\">Trước</span></a>");
            }
            else
            {
                sb.Append("<a class=\"pg__nav aspNetDisabled\" aria-label=\"Trang trước\" aria-disabled=\"true\">")
                  .Append(ChevronLeftSvg)
                  .Append("<span class=\"pg__nav-text\">Trước</span></a>");
            }

            List<int?> items = BuildPageItems(currentPage, totalPages);
            foreach (int? item in items)
            {
                if (!item.HasValue)
                {
                    sb.Append("<span class=\"pg__ellipsis\" aria-hidden=\"true\">…</span>");
                    continue;
                }

                int pageNumber = item.Value;
                string label = pageNumber.ToString(CultureInfo.CurrentCulture);
                if (pageNumber == currentPage)
                {
                    sb.Append("<a class=\"pg__num is-current\" aria-current=\"page\" aria-label=\"Trang ")
                      .Append(label)
                      .Append("\">")
                      .Append(label)
                      .Append("</a>");
                }
                else
                {
                    sb.Append("<a class=\"pg__num\" href=\"")
                      .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(pageNumber, pageSize, search, difficulty, sort)))
                      .Append("\" aria-label=\"Trang ")
                      .Append(label)
                      .Append("\">")
                      .Append(label)
                      .Append("</a>");
                }
            }

            if (currentPage < totalPages)
            {
                sb.Append("<a class=\"pg__nav\" href=\"")
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage + 1, pageSize, search, difficulty, sort)))
                  .Append("\" aria-label=\"Trang sau\"><span class=\"pg__nav-text\">Sau</span>")
                  .Append(ChevronRightSvg)
                  .Append("</a>");
            }
            else
            {
                sb.Append("<a class=\"pg__nav aspNetDisabled\" aria-label=\"Trang sau\" aria-disabled=\"true\"><span class=\"pg__nav-text\">Sau</span>")
                  .Append(ChevronRightSvg)
                  .Append("</a>");
            }

            return sb.ToString();
        }

        private static List<int?> BuildPageItems(int page, int totalPages)
        {
            var numbers = new List<int> { 1, totalPages, page - 1, page, page + 1 };

            if (page <= 3)
            {
                numbers.AddRange(new[] { 2, 3, 4 });
            }

            if (page >= totalPages - 2)
            {
                numbers.AddRange(new[] { totalPages - 1, totalPages - 2, totalPages - 3 });
            }

            List<int> sorted = numbers
                .Where(n => n >= 1 && n <= totalPages)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            var items = new List<int?>();
            for (int i = 0; i < sorted.Count; i++)
            {
                if (i > 0 && sorted[i] - sorted[i - 1] > 1)
                {
                    items.Add(null);
                }

                items.Add(sorted[i]);
            }

            return items;
        }

        private static T FindControlRecursive<T>(Control root, string id) where T : Control
        {
            if (root == null) return null;

            T match = root.FindControl(id) as T;
            if (match != null) return match;

            foreach (Control child in root.Controls)
            {
                T nested = FindControlRecursive<T>(child, id);
                if (nested != null) return nested;
            }

            return null;
        }

        private static Difficulty? ParseDifficultyFilter(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            Difficulty parsed;
            if (Enum.TryParse(raw.Trim(), true, out parsed) && Enum.IsDefined(typeof(Difficulty), parsed))
            {
                return parsed;
            }

            return null;
        }

        private static string NormalizeSortKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return string.Empty;
            }

            string normalized = raw.Trim().ToLowerInvariant();
            if (normalized == "points" || normalized == "solved" || normalized == "hard")
            {
                return normalized;
            }

            return string.Empty;
        }

        private static LeaderboardSort ParseSort(string raw)
        {
            switch (NormalizeSortKey(raw))
            {
                case "points":
                    return LeaderboardSort.PointsDesc;
                case "solved":
                    return LeaderboardSort.SolvedDesc;
                case "hard":
                    return LeaderboardSort.HardDesc;
                default:
                    return LeaderboardSort.Rank;
            }
        }

        private static int ParsePageSize(string raw)
        {
            int parsed;
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                && Array.IndexOf(AllowedPageSizes, parsed) >= 0)
            {
                return parsed;
            }

            return LeaderboardQueries.DefaultPageSize;
        }
    }
}
