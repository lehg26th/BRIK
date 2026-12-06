using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;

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
                RegisterAsyncTask(new PageAsyncTask(LoadCurrentUserRankAsync));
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
        /// Model Binding SelectMethod: reads paging parameters from DataPager (F-34).
        /// </summary>
        public IEnumerable<LeaderboardEntryDto> GetLeaderboard(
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

            int safeTake = Math.Min(Math.Max(maximumRows, 1), LeaderboardQueries.MaxPageSize);
            PagedResult<LeaderboardEntryDto> page = _leaderboard.GetPage(startRowIndex, safeTake);

            TotalRankedCount = page.Total;
            totalRowCount = page.Total;
            return page.Items;
        }

        protected void ddlPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            int nextSize = ParsePageSize(ddlPageSize.SelectedValue);
            Response.Redirect(BuildPageUrl(1, nextSize), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected string RowCssClass(int userId)
        {
            if (_currentUser.IsAuthenticated && _currentUser.UserId.HasValue && _currentUser.UserId.Value == userId)
            {
                return "lb-row is-current-user";
            }

            return "lb-row";
        }

        protected string RenderRankCell(int rank)
        {
            if (rank >= 1 && rank <= 3)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "<span class=\"lb-medal lb-medal--{0}\" aria-label=\"Hạng {0}\">{0}</span>",
                    rank);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "<span class=\"lb-rank-num\">{0}</span>",
                rank);
        }

        private async Task LoadCurrentUserRankAsync(CancellationToken cancellationToken)
        {
            UserRankSummaryDto summary = await _leaderboard.GetCurrentUserRankAsync(cancellationToken);
            if (summary == null)
            {
                pnlMyRank.Visible = false;
                return;
            }

            pnlMyRank.Visible = true;
            litMyRank.Text = "#" + summary.Rank.ToString(CultureInfo.InvariantCulture);
            litMySummary.Text = FormatUserRankSummary(summary);

            int pageSize = ActivePageSize;
            int targetPage = ((summary.Rank - 1) / pageSize) + 1;
            lnkJumpToMyRank.HRef = BuildPageUrl(targetPage, pageSize) + "#rank-" + summary.Rank.ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatUserRankSummary(UserRankSummaryDto summary)
        {
            var breakdown = new List<string>();
            if (summary.EasyCount > 0) breakdown.Add(summary.EasyCount.ToString(CultureInfo.InvariantCulture) + " Easy");
            if (summary.MediumCount > 0) breakdown.Add(summary.MediumCount.ToString(CultureInfo.InvariantCulture) + " Medium");
            if (summary.HardCount > 0) breakdown.Add(summary.HardCount.ToString(CultureInfo.InvariantCulture) + " Hard");

            string detail = breakdown.Count > 0
                ? string.Join(", ", breakdown)
                : "0 bài đã giải";

            return string.Format(
                CultureInfo.CurrentCulture,
                "{0} · {1} điểm · {2}",
                summary.UserName,
                summary.TotalPoints,
                detail);
        }

        private string BuildPageUrl(int pageNumber, int pageSize)
        {
            var queryParts = new List<string>();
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

            if (currentPage > 1)
            {
                sb.Append("<a class=\"pg__nav\" href=\"")
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage - 1, pageSize)))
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
                      .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(pageNumber, pageSize)))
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
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage + 1, pageSize)))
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
