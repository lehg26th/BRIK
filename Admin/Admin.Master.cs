using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Nested admin layout master page: collapsible left sidebar navigation, top breadcrumb bar,
    /// theme switcher and user menu. Uses <see cref="SiteMaster.UseAdminLayout"/> to swap out
    /// the public header and footer while keeping Anti-XSRF and flash toasts.
    /// </summary>
    public partial class AdminMaster : MasterPage
    {
        private const string ActiveNavClass = "is-active";

        /// <summary>
        /// Updates the admin topbar breadcrumb safely without raw HTML injection.
        /// </summary>
        public void SetBreadcrumb(string currentTitle, string parentTitle = null, string parentAppRelativeUrl = null)
        {
            litBreadcrumbCurrent.Text = currentTitle ?? string.Empty;

            bool hasParent = !string.IsNullOrWhiteSpace(parentTitle) && !string.IsNullOrWhiteSpace(parentAppRelativeUrl);
            phBreadcrumbParent.Visible = hasParent;
            if (hasParent)
            {
                lnkBreadcrumbParent.InnerText = parentTitle;
                lnkBreadcrumbParent.HRef = ResolveUrl(parentAppRelativeUrl);
            }
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            // Defense in depth alongside Web.config <location path="Admin"> authorization.
            if (!IsCurrentUserAdmin())
            {
                throw new HttpException(404, "Page not found.");
            }

            SiteMaster rootMaster = Master as SiteMaster;
            if (rootMaster != null)
            {
                rootMaster.UseAdminLayout();
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsCurrentUserAdmin())
            {
                ucAdminUserMenu.UserName = Context.User.Identity.Name;
                ucAdminUserMenu.IsAdmin = true;
                ucAdminUserMenu.IsAdminArea = true;
            }

            if (string.IsNullOrEmpty(litBreadcrumbCurrent.Text))
            {
                litBreadcrumbCurrent.Text = Page != null && !string.IsNullOrWhiteSpace(Page.Title)
                    ? Page.Title
                    : "Quản trị";
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            string path = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            bool isOverviewSection = path.Equals("~/Admin/", StringComparison.OrdinalIgnoreCase)
                || path.Equals("~/Admin", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("~/Admin/Default", StringComparison.OrdinalIgnoreCase);
            bool isProblemsSection = path.StartsWith("~/Admin/Problems", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("~/Admin/ProblemEdit", StringComparison.OrdinalIgnoreCase);
            bool isTestCasesSection = path.StartsWith("~/Admin/TestCases", StringComparison.OrdinalIgnoreCase);
            bool isTagsSection = path.StartsWith("~/Admin/Tags", StringComparison.OrdinalIgnoreCase);
            bool isUsersSection = path.StartsWith("~/Admin/Users", StringComparison.OrdinalIgnoreCase);
            bool isSubmissionsSection = path.StartsWith("~/Admin/Submissions", StringComparison.OrdinalIgnoreCase);

            MarkActive(lnkNavOverview, isOverviewSection);
            MarkActive(lnkNavProblems, isProblemsSection);
            MarkActive(lnkNavTestCases, isTestCasesSection);
            MarkActive(lnkNavTags, isTagsSection);
            MarkActive(lnkNavUsers, isUsersSection);
            MarkActive(lnkNavSubmissions, isSubmissionsSection);
        }

        private bool IsCurrentUserAdmin()
        {
            return Context != null
                && Context.User != null
                && Context.User.Identity != null
                && Context.User.Identity.IsAuthenticated
                && Context.User.IsInRole(nameof(Role.Admin));
        }

        private static void MarkActive(HtmlAnchor link, bool active)
        {
            if (link == null || !active)
            {
                return;
            }

            string existing = link.Attributes["class"] ?? string.Empty;
            string[] tokens = existing.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                if (string.Equals(token, ActiveNavClass, StringComparison.Ordinal))
                {
                    link.Attributes["aria-current"] = "page";
                    return;
                }
            }

            link.Attributes["class"] = (existing + " " + ActiveNavClass).Trim();
            link.Attributes["aria-current"] = "page";
        }
    }
}
