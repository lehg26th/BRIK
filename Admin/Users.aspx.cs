using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Common;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin user management page (/Admin/Users.aspx, F-42, Q-12, GĐ-18).
    /// Thin Web Forms code-behind delegating reads, role changes, and account locks to Application services.
    /// </summary>
    public partial class Users : Page
    {
        private const string CommandPromoteToAdmin = "PromoteToAdmin";
        private const string CommandDemoteToUser = "DemoteToUser";
        private const string CommandLockUser = "LockUser";
        private const string CommandUnlockUser = "UnlockUser";

        private const string DefaultTempLockDuration = "1440";

        private static readonly UserStatusDescriptor ActiveStatus =
            new UserStatusDescriptor("Active", "badge-status--published", "Hoạt động");
        private static readonly UserStatusDescriptor LockedStatus =
            new UserStatusDescriptor("Locked", "badge-status--locked", "Đã khóa");
        private static readonly UserStatusDescriptor TempLockedStatus =
            new UserStatusDescriptor("TempLocked", "badge-status--draft", "Tạm khóa");

        private readonly IAdminUserQueries _queries;
        private readonly IAdminUserService _service;
        private readonly ICurrentUser _currentUser;

        protected Users()
        {
        }

        public Users(
            IAdminUserQueries queries,
            IAdminUserService service,
            ICurrentUser currentUser)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            if (service == null) throw new ArgumentNullException("service");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _queries = queries;
            _service = service;
            _currentUser = currentUser;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Người dùng", "Hệ thống", "~/Admin/Users.aspx");
            }

            if (!IsPostBack)
            {
                ResetTempLockDurationSelection();
                RegisterAsyncTask(new PageAsyncTask(ct => LoadUsersAsync(ct, preserveError: false)));
            }
        }

        protected void RptUsers_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            AdminUserListItemDto item = e.Item.DataItem as AdminUserListItemDto;
            if (item == null)
            {
                return;
            }

            bool isSelf = _currentUser != null
                && _currentUser.UserId.HasValue
                && item.Id == _currentUser.UserId.Value;

            PlaceHolder phSelfBadge = e.Item.FindControl("phSelfBadge") as PlaceHolder;
            if (phSelfBadge != null)
            {
                phSelfBadge.Visible = isSelf;
            }

            LinkButton btnToggleRole = e.Item.FindControl("btnToggleRole") as LinkButton;
            if (btnToggleRole != null)
            {
                ConfigureRoleButton(btnToggleRole, item, isSelf);
            }

            HtmlButton btnLockActionsToggle = e.Item.FindControl("btnLockActionsToggle") as HtmlButton;
            ConfigureLockActionsToggle(btnLockActionsToggle, item, isSelf);

            HtmlButton btnBeginTempLock = e.Item.FindControl("btnBeginTempLock") as HtmlButton;
            if (btnBeginTempLock != null)
            {
                ConfigureBeginTempLockButton(btnBeginTempLock, item, isSelf);
            }

            LinkButton btnToggleLock = e.Item.FindControl("btnToggleLock") as LinkButton;
            if (btnToggleLock != null)
            {
                ConfigureLockButton(btnToggleLock, item, isSelf);
            }

            LinkButton btnClearTempLock = e.Item.FindControl("btnClearTempLock") as LinkButton;
            if (btnClearTempLock != null)
            {
                btnClearTempLock.Visible = !isSelf && !item.IsLocked && item.IsTemporarilyLocked;
            }
        }

        protected void RptUsers_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int targetUserId;
            if (e == null
                || !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out targetUserId)
                || targetUserId <= 0)
            {
                return;
            }

            string commandName = e.CommandName ?? string.Empty;
            ClearError();

            if (!IsSupportedCommand(commandName))
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(ct => ExecuteUserActionAsync(targetUserId, commandName, ct)));
        }

        protected void BtnConfirmTempLock_Click(object sender, EventArgs e)
        {
            ClearError();
            RegisterAsyncTask(new PageAsyncTask(ConfirmTempLockAsync));
        }

        protected static string GetStatusFilterValue(AdminUserListItemDto item)
        {
            return GetStatusDescriptor(item).FilterValue;
        }

        protected static string GetStatusCssClass(AdminUserListItemDto item)
        {
            return GetStatusDescriptor(item).CssClass;
        }

        protected static string GetStatusLabel(AdminUserListItemDto item)
        {
            return GetStatusDescriptor(item).Label;
        }

        protected static string GetStatusTooltip(AdminUserListItemDto item)
        {
            if (item != null && item.IsTemporarilyLocked && item.LockedUntil.HasValue)
            {
                return "Tới " + SubmissionDisplay.FormatTimestamp(item.LockedUntil.Value);
            }

            return string.Empty;
        }

        private static UserStatusDescriptor GetStatusDescriptor(AdminUserListItemDto item)
        {
            if (item != null)
            {
                if (item.IsLocked)
                {
                    return LockedStatus;
                }

                if (item.IsTemporarilyLocked)
                {
                    return TempLockedStatus;
                }
            }

            return ActiveStatus;
        }

        private static void ConfigureRoleButton(LinkButton button, AdminUserListItemDto item, bool isSelf)
        {
            if (isSelf)
            {
                DisableSelfActionButton(button, "adm-btn-chip disabled", "Không thể tự thay đổi vai trò của chính mình");
                return;
            }

            if (item.Role == Role.Admin)
            {
                button.Attributes["data-adm-confirm"] = string.Format(
                    CultureInfo.InvariantCulture,
                    "Bạn có chắc chắn muốn hạ quyền Admin của tài khoản \"{0}\" xuống User?",
                    item.UserName);
                button.Attributes["data-adm-confirm-title"] = "Hạ quyền Admin?";
                button.Attributes["data-adm-confirm-ok"] = "Hạ User";
                button.Attributes["data-adm-confirm-icon"] = "user-minus";
                button.Attributes["data-adm-confirm-tone"] = "danger";
                button.ToolTip = "Hạ vai trò xuống User";
            }
            else
            {
                button.Attributes.Remove("data-adm-confirm");
                button.Attributes.Remove("data-adm-confirm-title");
                button.Attributes.Remove("data-adm-confirm-ok");
                button.Attributes.Remove("data-adm-confirm-icon");
                button.Attributes.Remove("data-adm-confirm-tone");
                button.ToolTip = "Nâng vai trò lên Admin";
            }
        }

        private static void ConfigureLockActionsToggle(HtmlButton button, AdminUserListItemDto item, bool isSelf)
        {
            if (button == null)
            {
                return;
            }

            string userName = item.UserName ?? string.Empty;
            button.Attributes["aria-controls"] = "usrLockMenu_" + item.Id.ToString(CultureInfo.InvariantCulture);

            if (isSelf)
            {
                button.Disabled = true;
                button.Attributes["class"] = "adm-btn-chip adm-action-dropdown__trigger disabled";
                button.Attributes["aria-disabled"] = "true";
                button.Attributes["aria-label"] = "Không thể tự khóa tài khoản của chính mình";
                button.Attributes["title"] = "Không thể tự khóa tài khoản của chính mình";
                return;
            }

            button.Disabled = false;
            button.Attributes["class"] = "adm-btn-chip adm-action-dropdown__trigger";
            button.Attributes.Remove("aria-disabled");
            button.Attributes["aria-label"] = "Thao tác khóa cho " + userName;
            button.Attributes["title"] = "Thao tác khóa";
        }

        private static void ConfigureBeginTempLockButton(HtmlButton button, AdminUserListItemDto item, bool isSelf)
        {
            button.Visible = !item.IsLocked;
            if (!button.Visible)
            {
                return;
            }

            if (isSelf)
            {
                button.Disabled = true;
                button.Attributes["class"] = "adm-action-menu__item disabled";
                button.Attributes["aria-disabled"] = "true";
                button.Attributes["title"] = "Không thể tự tạm khóa tài khoản của chính mình";
                button.Attributes.Remove("data-adm-templock-open");
                button.Attributes.Remove("data-user-id");
                button.Attributes.Remove("data-user-name");
                return;
            }

            button.Disabled = false;
            button.Attributes["class"] = "adm-action-menu__item";
            button.Attributes.Remove("aria-disabled");
            button.Attributes["title"] = "Tạm khóa tài khoản theo thời hạn";
            button.Attributes["data-adm-templock-open"] = "true";
            button.Attributes["data-user-id"] = item.Id.ToString(CultureInfo.InvariantCulture);
            button.Attributes["data-user-name"] = item.UserName ?? string.Empty;
        }

        private static void ConfigureLockButton(LinkButton button, AdminUserListItemDto item, bool isSelf)
        {
            if (isSelf)
            {
                DisableSelfActionButton(button, "adm-action-menu__item disabled", "Không thể tự khóa tài khoản của chính mình");
                return;
            }

            if (item.IsLocked)
            {
                button.Attributes.Remove("data-adm-confirm");
                button.Attributes.Remove("data-adm-confirm-title");
                button.Attributes.Remove("data-adm-confirm-ok");
                button.Attributes.Remove("data-adm-confirm-icon");
                button.Attributes.Remove("data-adm-confirm-tone");
                button.ToolTip = "Mở khóa tài khoản";
            }
            else
            {
                button.Attributes["data-adm-confirm"] = string.Format(
                    CultureInfo.InvariantCulture,
                    "Bạn có chắc chắn muốn khóa tài khoản \"{0}\"?",
                    item.UserName);
                button.Attributes["data-adm-confirm-title"] = "Khóa tài khoản?";
                button.Attributes["data-adm-confirm-ok"] = "Khóa";
                button.Attributes["data-adm-confirm-icon"] = "lock";
                button.Attributes["data-adm-confirm-tone"] = "danger";
                button.ToolTip = "Khóa tài khoản";
            }
        }

        private static void DisableSelfActionButton(LinkButton button, string disabledCssClass, string tooltip)
        {
            button.Enabled = false;
            button.CssClass = disabledCssClass;
            button.Attributes["aria-disabled"] = "true";
            button.Attributes.Remove("data-adm-confirm");
            button.Attributes.Remove("data-adm-confirm-title");
            button.Attributes.Remove("data-adm-confirm-ok");
            button.Attributes.Remove("data-adm-confirm-icon");
            button.Attributes.Remove("data-adm-confirm-tone");
            button.ToolTip = tooltip;
        }

        private static bool IsSupportedCommand(string commandName)
        {
            return string.Equals(commandName, CommandPromoteToAdmin, StringComparison.Ordinal)
                || string.Equals(commandName, CommandDemoteToUser, StringComparison.Ordinal)
                || string.Equals(commandName, CommandLockUser, StringComparison.Ordinal)
                || string.Equals(commandName, CommandUnlockUser, StringComparison.Ordinal);
        }

        private async Task LoadUsersAsync(CancellationToken cancellationToken, bool preserveError)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminUserQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminUserListItemDto>> result =
                await _queries.GetUsersAsync(cancellationToken);

            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(result.Error.Message);
                rptUsers.Visible = false;
                pnlNoUsers.Visible = false;
                return;
            }

            if (!preserveError)
            {
                ClearError();
            }

            IReadOnlyList<AdminUserListItemDto> users = result.Value;
            BindUsers(users);
        }

        private void BindUsers(IReadOnlyList<AdminUserListItemDto> users)
        {
            if (users == null || users.Count == 0)
            {
                rptUsers.Visible = false;
                pnlNoUsers.Visible = true;
                return;
            }

            pnlNoUsers.Visible = false;
            rptUsers.Visible = true;
            rptUsers.DataSource = users;
            rptUsers.DataBind();
        }

        private async Task ConfirmTempLockAsync(CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminUserService dependency was not injected.");
            }

            int targetUserId;
            if (!int.TryParse((hdnTempLockUserId.Value ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out targetUserId)
                || targetUserId <= 0)
            {
                ResetTempLockSelection();
                ShowError("Vui lòng chọn tài khoản cần tạm khóa.");
                await LoadUsersAsync(cancellationToken, preserveError: true);
                return;
            }

            int durationMinutes;
            if (!int.TryParse(rblTempLockDuration.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out durationMinutes))
            {
                durationMinutes = 0;
            }

            Result actionResult = await _service.TemporaryLockAsync(targetUserId, durationMinutes, cancellationToken);
            if (actionResult.IsFailure)
            {
                if (actionResult.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ResetTempLockSelection();
                ShowError(actionResult.Error.Message);
                await LoadUsersAsync(cancellationToken, preserveError: true);
                return;
            }

            string durationLabel = rblTempLockDuration.SelectedItem != null
                ? rblTempLockDuration.SelectedItem.Text
                : string.Format(CultureInfo.InvariantCulture, "{0} phút", durationMinutes);

            ResetTempLockSelection();
            Flash.Set(
                Context,
                FlashType.Success,
                string.Format(CultureInfo.InvariantCulture, "Đã tạm khóa tài khoản #{0} trong {1}.", targetUserId, durationLabel));
            Response.Redirect(ResolveUrl("~/Admin/Users.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private async Task ExecuteUserActionAsync(int targetUserId, string commandName, CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminUserService dependency was not injected.");
            }

            Result actionResult;
            string successMessage;

            switch (commandName)
            {
                case CommandPromoteToAdmin:
                    actionResult = await _service.ChangeRoleAsync(targetUserId, Role.Admin, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã nâng tài khoản #{0} lên Admin.", targetUserId);
                    break;
                case CommandDemoteToUser:
                    actionResult = await _service.ChangeRoleAsync(targetUserId, Role.User, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã hạ tài khoản #{0} xuống User.", targetUserId);
                    break;
                case CommandLockUser:
                    actionResult = await _service.SetLockAsync(targetUserId, true, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã khóa tài khoản #{0}.", targetUserId);
                    break;
                case CommandUnlockUser:
                    actionResult = await _service.SetLockAsync(targetUserId, false, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã mở khóa tài khoản #{0}.", targetUserId);
                    break;
                default:
                    ShowError("Thao tác không hợp lệ.");
                    await LoadUsersAsync(cancellationToken, preserveError: true);
                    return;
            }

            if (actionResult.IsFailure)
            {
                if (actionResult.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(actionResult.Error.Message);
                await LoadUsersAsync(cancellationToken, preserveError: true);
                return;
            }

            Flash.Set(Context, FlashType.Success, successMessage);
            Response.Redirect(ResolveUrl("~/Admin/Users.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void ResetTempLockSelection()
        {
            hdnTempLockUserId.Value = string.Empty;
            ResetTempLockDurationSelection();
        }

        private void ResetTempLockDurationSelection()
        {
            if (rblTempLockDuration.Items.FindByValue(DefaultTempLockDuration) != null)
            {
                rblTempLockDuration.SelectedValue = DefaultTempLockDuration;
            }
        }

        private void ClearError()
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = message ?? "Không thể xử lý yêu cầu.";
        }

        private sealed class UserStatusDescriptor
        {
            public UserStatusDescriptor(string filterValue, string cssClass, string label)
            {
                FilterValue = filterValue;
                CssClass = cssClass;
                Label = label;
            }

            public string FilterValue { get; private set; }
            public string CssClass { get; private set; }
            public string Label { get; private set; }
        }
    }
}
