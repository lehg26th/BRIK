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
using BRIK.Application.Problems;
using BRIK.Common;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;

namespace BRIK.Problems
{
    public partial class Default : Page
    {
        private static readonly int[] AllowedPageSizes = { 10, 20, 50 };
        private const string ChevronLeftSvg = "<svg class=\"pg__icon\" width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\"><polyline points=\"15 18 9 12 15 6\"></polyline></svg>";
        private const string ChevronRightSvg = "<svg class=\"pg__icon\" width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\"><polyline points=\"9 18 15 12 9 6\"></polyline></svg>";

        private const string PickOnePickingMessage = "Đang chọn ngẫu nhiên một bài…";
        private const string PickOneEmptyMessage = "Không có bài nào khớp bộ lọc để chọn.";
        private const string PickOneSuccessPrefix = "Đã chọn ngẫu nhiên: ";
        private const string PickOneQueryValue = "1";

        private static readonly Random PickRandom = new Random();
        private static readonly object PickRandomLock = new object();

        private readonly IProblemQueries _problems;
        private readonly ICurrentUser _currentUser;
        private readonly ITagRepository _tags;

        // Required by Visual Studio Web Forms Design View / IntelliSense (1_Problems_Default.aspx);
        // ASP.NET runtime still generates only the public DI constructor below.
        protected Default()
        {
        }

        public Default(IProblemQueries problems, ICurrentUser currentUser, ITagRepository tags)
        {
            if (problems == null) throw new ArgumentNullException("problems");
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (tags == null) throw new ArgumentNullException("tags");

            _problems = problems;
            _currentUser = currentUser;
            _tags = tags;
        }

        protected int TotalMatchedCount { get; private set; }

        private string SelectedDifficulty
        {
            get { return (string)ViewState["Difficulty"] ?? string.Empty; }
            set { ViewState["Difficulty"] = value ?? string.Empty; }
        }

        private string ActiveTag
        {
            get
            {
                string raw = Request.QueryString["tag"];
                return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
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

        private string ActiveStatus
        {
            get
            {
                ProblemProgressFilter? parsed = ProblemFilter.ParseProgress(Request.QueryString["status"]);
                return parsed.HasValue ? parsed.Value.ToString() : string.Empty;
            }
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
                ddlStatus.SelectedValue = ActiveStatus;
                Difficulty? parsedDifficulty = ProblemFilter.ParseDifficulty(Request.QueryString["difficulty"]);
                SelectedDifficulty = parsedDifficulty.HasValue ? parsedDifficulty.Value.ToString() : string.Empty;
                txtSearch.Text = Request.QueryString["q"] ?? string.Empty;

                if (string.Equals(Request.QueryString["pick"], PickOneQueryValue, StringComparison.Ordinal))
                {
                    RegisterAsyncTask(new PageAsyncTask(PickFromEntryAsync));
                    return;
                }

                RegisterAsyncTask(new PageAsyncTask(LoadSidebarAsync));
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            if (Response.IsRequestBeingRedirected)
            {
                return;
            }
            var pills = new Dictionary<string, LinkButton>
            {
                { string.Empty, btnDiffAll },
                { Difficulty.Easy.ToString(), btnDiffEasy },
                { Difficulty.Medium.ToString(), btnDiffMedium },
                { Difficulty.Hard.ToString(), btnDiffHard }
            };

            foreach (KeyValuePair<string, LinkButton> pill in pills)
            {
                bool active = string.Equals(pill.Key, SelectedDifficulty, StringComparison.OrdinalIgnoreCase);
                pill.Value.CssClass = active ? "pl-pill is-active" : "pl-pill";
                pill.Value.Attributes["aria-pressed"] = active ? "true" : "false";
            }

            bool hasActiveTag = !string.IsNullOrEmpty(ActiveTag);
            lnkAllQuickTag.Attributes["class"] = hasActiveTag ? "pl-quick-tag" : "pl-quick-tag is-active";
            lnkAllQuickTag.HRef = BuildFilterUrl(SelectedDifficulty, null, ActiveSearch, ActiveStatus, ActivePageSize);

            spnTopicCount.Visible = !hasActiveTag;
            lnkClearTopic.Visible = hasActiveTag;
            if (hasActiveTag)
            {
                lnkClearTopic.HRef = BuildFilterUrl(SelectedDifficulty, null, ActiveSearch, ActiveStatus, ActivePageSize);
            }
        }

        protected void Page_PreRenderComplete(object sender, EventArgs e)
        {
            if (Response.IsRequestBeingRedirected)
            {
                return;
            }

            phPager.Visible = true;
            divPager.Attributes["hidden"] = TotalMatchedCount > 0 ? null : "hidden";
            if (TotalMatchedCount == 0)
            {
                litSummary.Text = "0 bài tập";
                litPagerRange.Text = "0";
                litPagerTotal.Text = "0";
                return;
            }

            int pageSize = pager.PageSize > 0 ? pager.PageSize : ProblemQueries.DefaultPageSize;
            int totalPages = Math.Max(1, (TotalMatchedCount + pageSize - 1) / pageSize);
            int currentPage = (pager.StartRowIndex / pageSize) + 1;

            int from = pager.StartRowIndex + 1;
            int to = Math.Min(pager.StartRowIndex + pageSize, TotalMatchedCount);

            litSummary.Text = currentPage <= totalPages
                ? string.Format("Tổng {0} bài tập · Trang {1}/{2}", TotalMatchedCount, currentPage, totalPages)
                : string.Format("Tổng {0} bài tập", TotalMatchedCount);
            litPagerRange.Text = currentPage <= totalPages
                ? string.Format(CultureInfo.CurrentCulture, "{0:N0}-{1:N0}", from, to)
                : "0";
            litPagerTotal.Text = TotalMatchedCount.ToString("N0", CultureInfo.CurrentCulture);

            divPagerButtons.Visible = true;
            Literal litButtons = FindControlRecursive<Literal>(pager, "litPagerButtons");
            if (litButtons != null)
            {
                int safePage = Math.Min(Math.Max(1, currentPage), totalPages);
                litButtons.Text = BuildPagerHtml(safePage, totalPages);
            }
        }

        public IEnumerable<ProblemListItemDto> GetProblems(
            [QueryString("difficulty")] string rawDifficulty,
            [QueryString("tag")] string tag,
            [QueryString("q")] string search,
            [QueryString("status")] string rawStatus,
            int startRowIndex,
            int maximumRows,
            out int totalRowCount)
        {
            if (Response.IsRequestBeingRedirected)
            {
                TotalMatchedCount = 0;
                totalRowCount = 0;
                return Array.Empty<ProblemListItemDto>();
            }

            var difficulty = ProblemFilter.ParseDifficulty(rawDifficulty);
            var progress = ProblemFilter.ParseProgress(rawStatus);
            var filter = new ProblemFilter(difficulty, tag, search, progress);
            var safeTake = Math.Min(Math.Max(maximumRows, 1), ProblemQueries.MaxPageSize);
            var page = _problems.Search(filter, startRowIndex, safeTake);

            TotalMatchedCount = page.Total;
            totalRowCount = page.Total;
            return page.Items;
        }

        protected void Filter_Click(object sender, EventArgs e)
        {
            RedirectWithFilters(SelectedDifficulty, ddlTag.SelectedValue, txtSearch.Text, ddlStatus.SelectedValue, ActivePageSize);
        }

        protected void ddlPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            int nextSize = ParsePageSize(ddlPageSize.SelectedValue);
            RedirectWithFilters(SelectedDifficulty, ddlTag.SelectedValue, txtSearch.Text, ddlStatus.SelectedValue, nextSize);
        }

        protected void Difficulty_Command(object sender, CommandEventArgs e)
        {
            string argument = e.CommandArgument as string;
            Difficulty? parsed = ProblemFilter.ParseDifficulty(argument);
            string difficulty = parsed.HasValue ? parsed.Value.ToString() : string.Empty;

            RedirectWithFilters(difficulty, ddlTag.SelectedValue, txtSearch.Text, ddlStatus.SelectedValue, ActivePageSize);
        }

        protected void btnPickOne_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(PickOneAsync));
        }

        protected void btnPickOne_PreRender(object sender, EventArgs e)
        {
            btnPickOne.Attributes["data-toast-picking"] = PickOnePickingMessage;
            btnPickOne.Attributes["data-toast-empty"] = PickOneEmptyMessage;
        }

        protected bool IsTagActive(string tagName)
        {
            return !string.IsNullOrEmpty(ActiveTag)
                && string.Equals(ActiveTag, tagName, StringComparison.OrdinalIgnoreCase);
        }

        protected string TopicToggleUrl(string tagName)
        {
            string nextTag = IsTagActive(tagName) ? null : tagName;
            return BuildFilterUrl(SelectedDifficulty, nextTag, ActiveSearch, ActiveStatus, ActivePageSize);
        }

        protected string StatusIcon(bool isSolved, bool isAttempted)
        {
            if (isSolved)
            {
                return "<svg class=\"st-icon st-icon--solved\" width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" role=\"img\" aria-label=\"Đã giải\">"
                    + "<circle cx=\"12\" cy=\"12\" r=\"10\"/>"
                    + "<path d=\"M7.5 12.5l3 3 6-6.5\" stroke-width=\"2.2\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>";
            }

            if (isAttempted)
            {
                return "<svg class=\"st-icon st-icon--attempted\" width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" role=\"img\" aria-label=\"Đã thử\">"
                    + "<circle cx=\"12\" cy=\"12\" r=\"9\" stroke-width=\"2\" fill=\"none\" stroke-dasharray=\"3 3\"/></svg>";
            }

            return "<svg class=\"st-icon st-icon--untried\" width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" role=\"img\" aria-label=\"Chưa thử\">"
                + "<circle cx=\"12\" cy=\"12\" r=\"9\" stroke-width=\"1.5\" fill=\"none\"/></svg>";
        }

        protected string RenderTags(IReadOnlyList<string> tags)
        {
            if (tags == null || tags.Count == 0)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (string tag in tags.Take(3))
            {
                sb.Append("<span class=\"pl-tag-badge\">")
                  .Append(HttpUtility.HtmlEncode(tag))
                  .Append("</span>");
            }

            if (tags.Count > 3)
            {
                sb.Append("<span class=\"pl-tag-more\">+")
                  .Append(tags.Count - 3)
                  .Append("</span>");
            }

            return sb.ToString();
        }

        private void RedirectWithFilters(string rawDifficulty, string rawTag, string rawSearch, string rawStatus, int pageSize)
        {
            string url = BuildFilterUrl(rawDifficulty, rawTag, rawSearch, rawStatus, pageSize);
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string BuildFilterUrl(string rawDifficulty, string rawTag, string rawSearch, string rawStatus, int pageSize, int pageNumber = 1)
        {
            var queryParts = new List<string>();

            var difficulty = ProblemFilter.ParseDifficulty(rawDifficulty);
            if (difficulty.HasValue)
            {
                queryParts.Add("difficulty=" + Uri.EscapeDataString(difficulty.Value.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(rawTag))
            {
                queryParts.Add("tag=" + Uri.EscapeDataString(rawTag.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(rawSearch))
            {
                queryParts.Add("q=" + Uri.EscapeDataString(rawSearch.Trim()));
            }

            var progress = ProblemFilter.ParseProgress(rawStatus);
            if (progress.HasValue)
            {
                queryParts.Add("status=" + Uri.EscapeDataString(progress.Value.ToString()));
            }

            if (pageSize != ProblemQueries.DefaultPageSize && Array.IndexOf(AllowedPageSizes, pageSize) >= 0)
            {
                queryParts.Add("size=" + pageSize.ToString(CultureInfo.InvariantCulture));
            }

            if (pageNumber > 1)
            {
                queryParts.Add("page=" + pageNumber.ToString(CultureInfo.InvariantCulture));
            }

            string url = ResolveUrl("~/Problems/Default.aspx");
            if (queryParts.Count > 0)
            {
                url += "?" + string.Join("&", queryParts);
            }

            return url;
        }

        private string BuildPageUrl(int pageNumber)
        {
            return BuildFilterUrl(SelectedDifficulty, ActiveTag, ActiveSearch, ActiveStatus, ActivePageSize, pageNumber);
        }

        private async Task PickFromEntryAsync(CancellationToken cancellationToken)
        {
            if (!await TryPickAndRedirectAsync(new ProblemFilter(), cancellationToken))
            {
                await LoadSidebarAsync(cancellationToken);
            }
        }

        private async Task PickOneAsync(CancellationToken cancellationToken)
        {
            var filter = new ProblemFilter(
                ProblemFilter.ParseDifficulty(SelectedDifficulty),
                ddlTag.SelectedValue,
                txtSearch.Text,
                ProblemFilter.ParseProgress(ddlStatus.SelectedValue));

            await TryPickAndRedirectAsync(filter, cancellationToken);
        }

        private async Task<bool> TryPickAndRedirectAsync(ProblemFilter filter, CancellationToken cancellationToken)
        {
            var result = await _problems.SearchAsync(filter, 0, ProblemQueries.MaxPageSize, cancellationToken);
            if (result.Items.Count > 0)
            {
                string excludeSlug = (Request.QueryString["exclude"] ?? string.Empty).Trim();
                IReadOnlyList<ProblemListItemDto> candidates = result.Items;
                if (!string.IsNullOrEmpty(excludeSlug))
                {
                    var filtered = result.Items
                        .Where(p => !string.Equals(p.Slug, excludeSlug, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (filtered.Count > 0)
                    {
                        candidates = filtered;
                    }
                }

                ProblemListItemDto picked;
                lock (PickRandomLock)
                {
                    picked = candidates[PickRandom.Next(candidates.Count)];
                }

                string url = ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(picked.Slug ?? string.Empty));
                string name = string.IsNullOrWhiteSpace(picked.Title) ? picked.Slug : picked.Title;
                Flash.Set(Context, FlashType.Success, PickOneSuccessPrefix + name);
                Response.Redirect(url, false);
                Context.ApplicationInstance.CompleteRequest();
                return true;
            }

            Flash.Set(Context, FlashType.Warning, PickOneEmptyMessage);
            return false;
        }

        private string BuildPagerHtml(int currentPage, int totalPages)
        {
            var sb = new StringBuilder();

            if (currentPage > 1)
            {
                sb.Append("<a class=\"pg__nav\" href=\"")
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage - 1)))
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
                      .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(pageNumber)))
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
                  .Append(HttpUtility.HtmlAttributeEncode(BuildPageUrl(currentPage + 1)))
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
            if (root == null)
            {
                return null;
            }

            T match = root.FindControl(id) as T;
            if (match != null)
            {
                return match;
            }

            foreach (Control child in root.Controls)
            {
                T nested = FindControlRecursive<T>(child, id);
                if (nested != null)
                {
                    return nested;
                }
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

            return ProblemQueries.DefaultPageSize;
        }

        private async Task LoadSidebarAsync(CancellationToken cancellationToken)
        {
            var tags = await _tags.GetAllAsync(cancellationToken);
            var allItems = await LoadAllPublishedAsync(cancellationToken);

            var tagCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in allItems)
            {
                if (item.Tags == null) continue;
                foreach (var tagName in item.Tags)
                {
                    int current;
                    tagCounts[tagName] = tagCounts.TryGetValue(tagName, out current) ? current + 1 : 1;
                }
            }

            var tagBadges = tags.Select(t =>
            {
                int count;
                return new TagBadgeItem
                {
                    Name = t.Name,
                    Count = tagCounts.TryGetValue(t.Name, out count) ? count : 0
                };
            }).ToList();

            ddlTag.Items.Clear();
            ddlTag.Items.Add(new ListItem("Tất cả tag", string.Empty));
            foreach (var item in tags)
            {
                ddlTag.Items.Add(new ListItem(item.Name, item.Name));
            }

            rptQuickTags.DataSource = tagBadges;
            rptQuickTags.DataBind();

            rptTopics.DataSource = tagBadges;
            rptTopics.DataBind();

            litTopicCount.Text = string.Format("{0} chủ đề", tags.Count);

            if (!string.IsNullOrEmpty(ActiveTag))
            {
                foreach (ListItem option in ddlTag.Items)
                {
                    if (string.Equals(option.Value, ActiveTag, StringComparison.OrdinalIgnoreCase))
                    {
                        ddlTag.SelectedValue = option.Value;
                        break;
                    }
                }
            }

            BindProgress(allItems);
        }

        private async Task<List<ProblemListItemDto>> LoadAllPublishedAsync(CancellationToken cancellationToken)
        {
            var allItems = new List<ProblemListItemDto>();
            int skip = 0;
            int total;

            do
            {
                var page = await _problems.SearchAsync(new ProblemFilter(), skip, ProblemQueries.MaxPageSize, cancellationToken);
                total = page.Total;
                if (page.Items.Count == 0)
                {
                    break;
                }
                allItems.AddRange(page.Items);
                skip += page.Items.Count;
            }
            while (skip < total);

            return allItems;
        }

        private void BindProgress(List<ProblemListItemDto> allItems)
        {
            int total = allItems.Count;
            int solvedCount = allItems.Count(p => p.IsSolved);
            litSolved.Text = solvedCount.ToString(CultureInfo.InvariantCulture);
            litSolvedOf.Text = string.Format("/ {0} bài đã giải", total);

            if (_currentUser.IsAuthenticated)
            {
                double pct = total == 0 ? 0.0 : (double)solvedCount * 100.0 / total;
                litProgressMeta.Text = string.Format(CultureInfo.CurrentCulture, "Hoàn thành {0:0.#}% bài tập", pct);
            }
            else
            {
                litProgressMeta.Text = "Đăng nhập để lưu tiến độ giải bài.";
            }

            var rows = new List<DifficultyProgressItem>
            {
                BuildProgressRow(allItems, Difficulty.Easy, "Easy"),
                BuildProgressRow(allItems, Difficulty.Medium, "Medium"),
                BuildProgressRow(allItems, Difficulty.Hard, "Hard")
            };

            rptProgress.DataSource = rows;
            rptProgress.DataBind();
        }

        private static DifficultyProgressItem BuildProgressRow(List<ProblemListItemDto> items, Difficulty difficulty, string label)
        {
            int total = 0;
            int solved = 0;
            foreach (var item in items)
            {
                if (item.Difficulty != difficulty) continue;
                total++;
                if (item.IsSolved) solved++;
            }

            double percent = total == 0 ? 0.0 : (double)solved * 100.0 / total;
            return new DifficultyProgressItem
            {
                Label = label,
                CssKey = label.ToLowerInvariant(),
                Solved = solved,
                Total = total,
                PercentWidth = percent.ToString("0.##", CultureInfo.InvariantCulture) + "%"
            };
        }
    }

    public sealed class TagBadgeItem
    {
        public string Name { get; set; }
        public int Count { get; set; }
    }

    public sealed class DifficultyProgressItem
    {
        public string Label { get; set; }
        public string CssKey { get; set; }
        public int Solved { get; set; }
        public int Total { get; set; }
        public string PercentWidth { get; set; }
    }
}
