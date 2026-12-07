using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Comments;
using BRIK.Application.Common;

namespace BRIK.Controls
{
    public partial class ProblemDiscussion : UserControl
    {
        private readonly ICommentService _commentService;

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

        public void Initialize(ICommentService commentService, int problemId)
        {
            ProblemId = problemId;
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
                    ? "Chỉ người dùng đã đạt kết quả Accepted (AC) đối với bài tập này mới được phép viết bình luận và trả lời (BR-14). Bạn vẫn có thể xem toàn bộ thảo luận bên dưới."
                    : "Vui lòng đăng nhập và đạt kết quả Accepted (AC) cho bài tập này để viết bình luận hoặc trả lời.";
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
                txtNewComment.Text = string.Empty;
                EditingCommentId = null;
                ReplyingToCommentId = null;
                HideFeedback();
            }
            else
            {
                ShowFeedback(result.Error.Message);
            }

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
                        ReplyingToCommentId = null;
                        HideFeedback();
                    }
                    else
                    {
                        ShowFeedback(replyResult.Error.Message);
                    }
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
                        EditingCommentId = null;
                        HideFeedback();
                    }
                    else
                    {
                        ShowFeedback(editResult.Error.Message);
                    }
                    break;

                case "DeleteComment":
                    Result deleteResult = await _commentService.DeleteAsync(commentId, cancellationToken);
                    if (deleteResult.IsSuccess)
                    {
                        if (EditingCommentId == commentId) EditingCommentId = null;
                        if (ReplyingToCommentId == commentId) ReplyingToCommentId = null;
                        HideFeedback();
                    }
                    else
                    {
                        ShowFeedback(deleteResult.Error.Message);
                    }
                    break;
            }

            await BindAndScrollAsync(cancellationToken);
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
