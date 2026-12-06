using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Controls;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin problem management list page (/Admin/Problems.aspx, F-16).
    /// Thin UI code-behind delegating reads and authorization checks to <see cref="IAdminProblemQueries"/>.
    /// </summary>
    public partial class Problems : Page
    {
        private readonly IAdminProblemQueries _queries;

        protected Problems()
        {
        }

        public Problems(IAdminProblemQueries queries)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            _queries = queries;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Danh sách bài toán", "Quản lý bài toán", "~/Admin/Problems.aspx");
            }

            RegisterAsyncTask(new PageAsyncTask(LoadProblemsAsync));
        }

        protected void RptProblems_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            AdminProblemListItemDto item = e.Item.DataItem as AdminProblemListItemDto;
            if (item == null)
            {
                return;
            }

            DifficultyBadge badge = e.Item.FindControl("ucDifficulty") as DifficultyBadge;
            if (badge != null)
            {
                badge.Difficulty = item.Difficulty;
            }
        }

        protected static string GetStatusCssClass(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "badge-status--published";
                case ProblemStatus.Draft:
                    return "badge-status--draft";
                case ProblemStatus.Archived:
                    return "badge-status--archived";
                default:
                    return "badge-status--archived";
            }
        }

        protected static string GetStatusIconName(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "check";
                case ProblemStatus.Draft:
                    return "file-text";
                case ProblemStatus.Archived:
                    return "archive";
                default:
                    return "file-text";
            }
        }

        protected static string GetStatusLabel(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "Đã xuất bản";
                case ProblemStatus.Draft:
                    return "Bản nháp";
                case ProblemStatus.Archived:
                    return "Đã lưu trữ";
                default:
                    return status.ToString();
            }
        }

        private async Task LoadProblemsAsync(CancellationToken cancellationToken)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminProblemQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminProblemListItemDto>> result =
                await _queries.GetProblemsAsync(cancellationToken);

            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                pnlError.Visible = true;
                litError.Text = result.Error.Message;
                rptProblems.Visible = false;
                pnlNoProblems.Visible = false;
                return;
            }

            IReadOnlyList<AdminProblemListItemDto> problems = result.Value;
            pnlError.Visible = false;

            if (problems.Count == 0)
            {
                rptProblems.Visible = false;
                pnlNoProblems.Visible = true;
                return;
            }

            pnlNoProblems.Visible = false;
            rptProblems.Visible = true;
            rptProblems.DataSource = problems;
            rptProblems.DataBind();
        }
    }
}
