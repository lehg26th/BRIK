using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using BRIK.Application.Submissions;

namespace BRIK.Controls
{
    public partial class SubmissionHistoryTable : UserControl
    {
        public event EventHandler RefreshRequested;

        public string DetailFrom { get; set; } = "subs";
        public string HeaderTitle { get; set; } = "Lịch sử nộp bài";
        public string HeaderSubtitle { get; set; }
        public string EmptyDescription { get; set; } = "Bạn chưa nộp lời giải nào. Hãy thử sức ngay với kho bài toán của BRIK!";

        protected string SummaryText
        {
            get { return ViewState["SummaryText"] as string ?? string.Empty; }
            private set { ViewState["SummaryText"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                bool hasSubtitle = !string.IsNullOrWhiteSpace(HeaderSubtitle);
                phSubtitle.Visible = hasSubtitle;
                litHeaderSubtitle.Text = HeaderSubtitle ?? string.Empty;
                litEmptyDescription.Text = EmptyDescription ?? string.Empty;
            }
        }

        protected void BtnRefresh_Click(object sender, EventArgs e)
        {
            EventHandler handler = RefreshRequested;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        public void BindData(IReadOnlyList<UserSubmissionItemDto> items)
        {
            IReadOnlyList<UserSubmissionItemDto> rows = items ?? Array.Empty<UserSubmissionItemDto>();
            bool hasItems = rows.Count > 0;

            SummaryText = hasItems
                ? rows.Count.ToString(CultureInfo.InvariantCulture) + " lượt nộp gần nhất"
                : string.Empty;

            pnlTableContent.Visible = hasItems;
            pnlEmpty.Visible = !hasItems;

            if (hasItems)
            {
                rptSubmissions.DataSource = rows;
                rptSubmissions.DataBind();
            }
        }

        protected string BuildDetailUrl(int id)
        {
            string from = string.IsNullOrWhiteSpace(DetailFrom) ? "subs" : DetailFrom.Trim();
            return ResolveUrl(string.Format(
                CultureInfo.InvariantCulture,
                "~/Submissions/Detail.aspx?id={0}&from={1}",
                id,
                Uri.EscapeDataString(from)));
        }
    }
}
