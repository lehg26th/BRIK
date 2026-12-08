using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Comments;
using BRIK.Application.Common;
using BRIK.Common;

namespace BRIK.Controls
{
    public partial class ProblemDiscussion : UserControl
    {
        private const string CommentPostedMessage = "Đã đăng bình luận.";
        private const string ReplyPostedMessage = "Đã gửi trả lời.";
        private const string CommentEditedMessage = "Đã lưu chỉnh sửa.";
        private const string CommentDeletedMessage = "Đã xóa bình luận.";
        private const string DiscussionFragment = "discussion";

        private readonly ICommentService _commentService;

        private int? _replyDraftCommentId;
        private string _replyDraft;
        private int? _editDraftCommentId;
        private string _editDraft;

        protected ProblemDiscussion()
        {
        }

        public ProblemDiscussion(ICommentService commentService)
        {
            if (commentService == null) throw new ArgumentNullException("commentService");
            _commentService = commentService;
        }

        public int ProblemId
        {
            get
            {
                object val = ViewState["ProblemId"];
                return val is int ? (int)val : 0;
            }
            set { ViewState["ProblemId"] = value; }
        }

        private string PageUrl
        {
            get { return (ViewState["PageUrl"] as string) ?? string.Empty; }
            set { ViewState["PageUrl"] = value; }
        }

        protected int? EditingCommentId
        {
            get { return ViewState["EditingCommentId"] as int?; }
            set { ViewState["EditingCommentId"] = value; }
        }

        protected int? ReplyingToCommentId
        {
            get { return ViewState["ReplyingToCommentId"] as int?; }
            set { ViewState["ReplyingToCommentId"] = value; }
        }

        protected bool CanComment
        {
            get
            {
                object val = ViewState["CanComment"];
                return val is bool && (bool)val;
            }
            private set { ViewState["CanComment"] = value; }
        }

        protected string CurrentUserInitials
        {
            get { return (ViewState["CurrentUserInitials"] as string) ?? string.Empty; }
            private set { ViewState["CurrentUserInitials"] = value; }
        }

        protected string TotalCountText
        {
            get { return (ViewState["TotalCountText"] as string) ?? "0 bình luận"; }
            private set { ViewState["TotalCountText"] = value; }
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            if (Page != null)
            {
                Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            }
        }

        public void Initialize(ICommentService commentService, int problemId, string pageUrl)
        {
            if (string.IsNullOrEmpty(pageUrl)) throw new ArgumentException("Page URL is required.", "pageUrl");

            ProblemId = problemId;
            PageUrl = pageUrl;
        }

        public async Task BindAsync(CancellationToken cancellationToken)
        {
            if (_commentService == null || ProblemId <= 0)
            {
                return;
            }

            CommentThreadViewDto view = await _commentService.GetThreadAsync(ProblemId, cancellationToken);
            CanComment = view.CanComment;
            CurrentUserInitials = view.CurrentUserInitials;
            TotalCountText = string.Format(CultureInfo.InvariantCulture, "{0} bình luận", view.Thread.TotalCount);

            phStatusAc.Visible = view.CanComment;
            phStatusLocked.Visible = !view.CanComment;
            phComposer.Visible = view.CanComment;
            phReadOnlyNotice.Visible = !view.CanComment;

            if (!view.CanComment)
            {
                litReadOnlyNotice.Text = view.IsAuthenticated
                    ? "Giải đúng (Accepted) bài này để mở khóa bình luận và trả lời. Bạn vẫn xem được toàn bộ thảo luận bên dưới."
                    : "Đăng nhập và giải đúng (Accepted) bài này để tham gia bình luận.";
            }

            phNoComments.Visible = view.Thread.RootComments.Count == 0;
            rptComments.DataSource = view.Thread.RootComments;
            rptComments.DataBind();
        }

        protected void PostComment_Click(object sender, EventArgs e)
        {
            if (_commentService == null || ProblemId <= 0)
            {
                return;
            }

            if (!Page.IsValid)
            {
                Page.RegisterAsyncTask(new PageAsyncTask(BindAndScrollAsync));
                return;
            }

            string body = txtNewComment.Text;
            Page.RegisterAsyncTask(new PageAsyncTask(ct => CreateCommentAsync(body, ct)));
        }

        protected void Comments_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            QueueItemCommand(e, "txtEditRoot");
        }

        protected void Replies_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            QueueItemCommand(e, "txtEditReply");
        }

        private void QueueItemCommand(RepeaterCommandEventArgs e, string editTextBoxId)
        {
            if (_commentService == null || ProblemId <= 0)
            {
                return;
            }

            int commentId;
            int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), out commentId);
            string commandName = e.CommandName;

            TextBox txtReply = e.Item.FindControl("txtReplyBody") as TextBox;
            string replyBody = txtReply != null ? txtReply.Text : string.Empty;

            TextBox txtEdit = e.Item.FindControl(editTextBoxId) as TextBox;
            string editBody = txtEdit != null ? txtEdit.Text : string.Empty;

            Page.RegisterAsyncTask(new PageAsyncTask(ct =>
                ExecuteItemCommandAsync(commandName, commentId, replyBody, editBody, ct)));
        }

        private async Task CreateCommentAsync(string body, CancellationToken cancellationToken)
        {
            Result<int> result = await _commentService.CreateAsync(ProblemId, body, cancellationToken);
            if (result.IsSuccess)
            {
                RedirectAfterWrite(CommentPostedMessage, CommentFragment(result.Value));
                return;
            }

            ShowFeedback(result.Error.Message);
            await BindAndScrollAsync(cancellationToken);
        }

        private async Task ExecuteItemCommandAsync(
            string commandName,
            int commentId,
            string replyBody,
            string editBody,
            CancellationToken cancellationToken)
        {
            switch (commandName)
            {
                case "StartReply":
                    ReplyingToCommentId = commentId;
                    EditingCommentId = null;
                    HideFeedback();
                    break;

                case "CancelReply":
                    ReplyingToCommentId = null;
                    HideFeedback();
                    break;

                case "SaveReply":
                    Result<int> replyResult = await _commentService.ReplyAsync(commentId, replyBody, cancellationToken);
                    if (replyResult.IsSuccess)
                    {
                        RedirectAfterWrite(ReplyPostedMessage, CommentFragment(replyResult.Value));
                        return;
                    }

                    _replyDraftCommentId = commentId;
                    _replyDraft = replyBody;
                    ShowFeedback(replyResult.Error.Message);
                    break;

                case "StartEdit":
                    EditingCommentId = commentId;
                    ReplyingToCommentId = null;
                    HideFeedback();
                    break;

                case "CancelEdit":
                    EditingCommentId = null;
                    HideFeedback();
                    break;

                case "SaveEdit":
                    Result editResult = await _commentService.EditAsync(commentId, editBody, cancellationToken);
                    if (editResult.IsSuccess)
                    {
                        RedirectAfterWrite(CommentEditedMessage, CommentFragment(commentId));
                        return;
                    }

                    _editDraftCommentId = commentId;
                    _editDraft = editBody;
                    ShowFeedback(editResult.Error.Message);
                    break;

                case "DeleteComment":
                    Result deleteResult = await _commentService.DeleteAsync(commentId, cancellationToken);
                    if (deleteResult.IsSuccess)
                    {
                        RedirectAfterWrite(CommentDeletedMessage, DiscussionFragment);
                        return;
                    }

                    ShowFeedback(deleteResult.Error.Message);
                    break;
            }

            await BindAndScrollAsync(cancellationToken);
        }

        private void RedirectAfterWrite(string successMessage, string fragment)
        {
            Flash.Set(Context, FlashType.Success, successMessage);
            Response.Redirect(PageUrl + "#" + fragment, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string CommentFragment(int commentId)
        {
            return "comment-" + commentId.ToString(CultureInfo.InvariantCulture);
        }

        protected string ReplyDraftFor(int commentId)
        {
            return _replyDraftCommentId == commentId ? _replyDraft : string.Empty;
        }

        protected string EditDraftFor(int commentId, string body)
        {
            return _editDraftCommentId == commentId ? _editDraft : body;
        }

        private async Task BindAndScrollAsync(CancellationToken cancellationToken)
        {
            await BindAsync(cancellationToken);
            ScrollToDiscussion();
        }

        protected string FormatRelativeTime(DateTime utcTime)
        {
            TimeSpan diff = DateTime.UtcNow - utcTime;
            if (diff.TotalMinutes < 1) return "vừa xong";
            if (diff.TotalMinutes < 60) return string.Format(CultureInfo.InvariantCulture, "{0} phút trước", (int)diff.TotalMinutes);
            if (diff.TotalHours < 24) return string.Format(CultureInfo.InvariantCulture, "{0} giờ trước", (int)diff.TotalHours);
            if (diff.TotalDays < 30) return string.Format(CultureInfo.InvariantCulture, "{0} ngày trước", (int)diff.TotalDays);
            return utcTime.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private void ShowFeedback(string message)
        {
            phFeedback.Visible = true;
            litFeedback.Text = message;
        }

        private void HideFeedback()
        {
            phFeedback.Visible = false;
            litFeedback.Text = string.Empty;
        }

        private void ScrollToDiscussion()
        {
            if (Page != null && Page.ClientScript != null)
            {
                Page.ClientScript.RegisterStartupScript(
                    GetType(),
                    "ScrollToDiscussion",
                    "var el = document.getElementById('discussion'); if (el) { el.scrollIntoView({ behavior: 'instant' }); }",
                    true);
            }
        }
    }
}
