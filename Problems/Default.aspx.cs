using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web.ModelBinding;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems;
using BRIK.Domain.Interfaces;

namespace BRIK.Problems
{
    public partial class Default : Page
    {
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

        protected bool IsAuthenticatedUser
        {
            get { return _currentUser.IsAuthenticated; }
        }

        protected int TotalMatchedCount { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                var parsedDifficulty = ProblemFilter.ParseDifficulty(Request.QueryString["difficulty"]);
                ddlDifficulty.SelectedValue = parsedDifficulty.HasValue ? parsedDifficulty.Value.ToString() : string.Empty;
                txtSearch.Text = Request.QueryString["q"] ?? string.Empty;

                RegisterAsyncTask(new PageAsyncTask(LoadTagsAsync));
            }
        }

        protected void Page_PreRenderComplete(object sender, EventArgs e)
        {
            phPager.Visible = TotalMatchedCount > 0;
            if (TotalMatchedCount == 0)
            {
                litSummary.Text = "0 bài tập";
                return;
            }

            int pageSize = pager.PageSize > 0 ? pager.PageSize : ProblemQueries.DefaultPageSize;
            int totalPages = (TotalMatchedCount + pageSize - 1) / pageSize;
            int currentPage = (pager.StartRowIndex / pageSize) + 1;

            litSummary.Text = currentPage <= totalPages
                ? string.Format("Tổng {0} bài tập · Trang {1}/{2}", TotalMatchedCount, currentPage, totalPages)
                : string.Format("Tổng {0} bài tập", TotalMatchedCount);
        }

        /// <summary>
        /// Model Binding SelectMethod: reads filter parameters from query string and paging from DataPager (F-10).
        /// </summary>
        public IEnumerable<ProblemListItemDto> GetProblems(
            [QueryString("difficulty")] string rawDifficulty,
            [QueryString("tag")] string tag,
            [QueryString("q")] string search,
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
            var filter = new ProblemFilter(difficulty, tag, search);
            var safeTake = Math.Min(Math.Max(maximumRows, 1), ProblemQueries.MaxPageSize);
            var page = _problems.Search(filter, startRowIndex, safeTake);

            TotalMatchedCount = page.Total;
            totalRowCount = page.Total;
            return page.Items;
        }

        protected void Filter_Click(object sender, EventArgs e)
        {
            var queryParts = new List<string>();

            var difficulty = ProblemFilter.ParseDifficulty(ddlDifficulty.SelectedValue);
            if (difficulty.HasValue)
            {
                queryParts.Add("difficulty=" + Uri.EscapeDataString(difficulty.Value.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(ddlTag.SelectedValue))
            {
                queryParts.Add("tag=" + Uri.EscapeDataString(ddlTag.SelectedValue.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                queryParts.Add("q=" + Uri.EscapeDataString(txtSearch.Text.Trim()));
            }

            var url = "~/Problems/Default.aspx";
            if (queryParts.Count > 0)
            {
                url += "?" + string.Join("&", queryParts);
            }

            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private async Task LoadTagsAsync(CancellationToken cancellationToken)
        {
            var tags = await _tags.GetAllAsync(cancellationToken);

            ddlTag.Items.Clear();
            ddlTag.Items.Add(new ListItem("Tất cả tag", string.Empty));
            foreach (var item in tags)
            {
                ddlTag.Items.Add(new ListItem(item.Name, item.Name));
            }

            var rawTag = Request.QueryString["tag"];
            if (string.IsNullOrWhiteSpace(rawTag))
            {
                return;
            }

            var trimmed = rawTag.Trim();
            foreach (ListItem option in ddlTag.Items)
            {
                if (string.Equals(option.Value, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    ddlTag.SelectedValue = option.Value;
                    break;
                }
            }
        }
    }
}
