<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="ProblemDiscussion.ascx.cs" Inherits="BRIK.Controls.ProblemDiscussion" %>

<section id="discussion" class="brik-discussion-section" aria-labelledby="discussionHeading">
    <div class="brik-discussion-header">
        <div class="brik-discussion-title-wrap">
            <h2 id="discussionHeading" class="h5 fw-bold mb-0">Thảo luận</h2>
            <span class="brik-discussion-count"><%: TotalCountText %></span>
        </div>
        <asp:PlaceHolder ID="phStatusAc" runat="server" Visible="false">
            <span class="brik-discussion-status brik-discussion-status--ac">
                <i data-lucide="check-circle-2" aria-hidden="true"></i>
                <span>Có thể bình luận</span>
            </span>
        </asp:PlaceHolder>
        <asp:PlaceHolder ID="phStatusLocked" runat="server" Visible="false">
            <span class="brik-discussion-status brik-discussion-status--locked" title="Cần Accepted bài này để bình luận">
                <i data-lucide="lock" aria-hidden="true"></i>
                <span>Chỉ xem</span>
            </span>
        </asp:PlaceHolder>
    </div>

    <asp:PlaceHolder ID="phFeedback" runat="server" Visible="false">
        <div class="alert alert-warning py-2 px-3 small mb-3" role="alert">
            <asp:Literal ID="litFeedback" runat="server" Mode="Encode" />
        </div>
    </asp:PlaceHolder>

    <%-- Khung tạo bình luận mới (chỉ hiển thị khi đã AC theo BR-14) --%>
    <asp:PlaceHolder ID="phComposer" runat="server" Visible="false">
        <div class="brik-comment-composer">
            <div class="brik-comment-composer-row">
                <span class="brik-comment-avatar" aria-hidden="true"><%: CurrentUserInitials %></span>
                <div class="brik-comment-composer-body">
                    <div class="fw-semibold small mb-2">Chia sẻ cách giải của bạn</div>
                    <asp:TextBox ID="txtNewComment" runat="server" TextMode="MultiLine" Rows="3" MaxLength="2000"
                        CssClass="form-control brik-comment-textarea"
                        placeholder="Ý tưởng, độ phức tạp, lỗi bạn từng gặp..." />
                    <asp:RequiredFieldValidator ID="rfvNewComment" runat="server"
                        ControlToValidate="txtNewComment"
                        ValidationGroup="NewComment"
                        ErrorMessage="Vui lòng nhập nội dung bình luận."
                        CssClass="text-danger small d-block mt-1"
                        Display="Dynamic" />
                    <div class="brik-comment-composer-footer">
                        <span class="small text-muted">Văn bản thuần · tối đa 2.000 ký tự</span>
                        <asp:Button ID="btnPostComment" runat="server" Text="Đăng bình luận"
                            CssClass="btn btn-sm btn-primary px-3 fw-semibold"
                            ValidationGroup="NewComment"
                            OnClick="PostComment_Click" />
                    </div>
                </div>
            </div>
        </div>
    </asp:PlaceHolder>

    <asp:PlaceHolder ID="phReadOnlyNotice" runat="server" Visible="false">
        <div class="brik-discussion-notice brik-discussion-notice--info">
            <i data-lucide="info" class="brik-discussion-notice__icon" aria-hidden="true"></i>
            <span><asp:Literal ID="litReadOnlyNotice" runat="server" Mode="Encode" /></span>
        </div>
    </asp:PlaceHolder>

    <asp:PlaceHolder ID="phNoComments" runat="server" Visible="false">
        <div class="brik-discussion-empty">
            <i data-lucide="messages-square" class="brik-discussion-empty__icon" aria-hidden="true"></i>
            <p class="brik-discussion-empty__title">Chưa có bình luận nào.</p>
            <p class="brik-discussion-empty__desc">Hãy là người đầu tiên chia sẻ cách giải cho bài tập này.</p>
        </div>
    </asp:PlaceHolder>

    <asp:Repeater ID="rptComments" runat="server" ItemType="BRIK.Application.Comments.CommentItemDto" OnItemCommand="Comments_ItemCommand">
        <ItemTemplate>
            <article class="brik-comment-card">
                <div class="brik-comment-composer-row">
                    <span class="brik-comment-avatar <%# Item.IsDeleted ? "brik-comment-avatar--deleted" : "" %>" aria-hidden="true"><%#: Item.AuthorInitials %></span>
                    <div class="brik-comment-composer-body">
                        <div class="brik-comment-meta">
                            <span class="brik-comment-author"><%#: Item.AuthorName %></span>
                            <asp:PlaceHolder runat="server" Visible="<%# Item.IsOwnComment %>">
                                <span class="brik-comment-you">Bạn</span>
                            </asp:PlaceHolder>
                            <span class="brik-comment-time">· <%#: FormatRelativeTime(Item.CreatedAt) %><%# Item.EditedAt.HasValue && !Item.IsDeleted ? " · đã sửa" : "" %></span>
                        </div>

                        <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId != Item.Id %>">
                            <div class="brik-comment-body <%# Item.IsDeleted ? "brik-comment-body--deleted" : "" %>"><%#: Item.Body %></div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId == Item.Id %>">
                            <div class="brik-inline-form">
                                <asp:TextBox ID="txtEditRoot" runat="server" TextMode="MultiLine" Rows="3" MaxLength="2000"
                                    CssClass="form-control brik-comment-textarea mb-2"
                                    Text="<%# Item.Body %>" />
                                <div class="d-flex gap-2">
                                    <asp:Button runat="server" Text="Lưu" CommandName="SaveEdit" CommandArgument="<%# Item.Id %>"
                                        CssClass="btn btn-sm btn-primary px-3" CausesValidation="false" />
                                    <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelEdit"
                                        CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                                </div>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# !Item.IsDeleted && EditingCommentId != Item.Id %>">
                            <div class="brik-comment-actions">
                                <asp:LinkButton runat="server" Text="Trả lời" CommandName="StartReply" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn" Visible="<%# CanComment %>" CausesValidation="false" />
                                <asp:LinkButton runat="server" Text="Sửa" CommandName="StartEdit" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn" Visible="<%# Item.CanEdit %>" CausesValidation="false" />
                                <asp:LinkButton runat="server" Text="Xóa" CommandName="DeleteComment" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn brik-comment-action-btn--danger"
                                    Visible="<%# Item.CanDelete %>" CausesValidation="false"
                                    OnClientClick="return confirm('Bạn có chắc muốn xóa bình luận này?');" />
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# ReplyingToCommentId == Item.Id && CanComment %>">
                            <div class="brik-inline-form">
                                <asp:TextBox ID="txtReplyBody" runat="server" TextMode="MultiLine" Rows="2" MaxLength="2000"
                                    CssClass="form-control brik-comment-textarea mb-2"
                                    placeholder="Viết trả lời cho bình luận này..." />
                                <div class="d-flex gap-2">
                                    <asp:Button runat="server" Text="Gửi trả lời" CommandName="SaveReply" CommandArgument="<%# Item.Id %>"
                                        CssClass="btn btn-sm btn-primary px-3" CausesValidation="false" />
                                    <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelReply"
                                        CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                                </div>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# Item.Replies.Count > 0 %>">
                            <div class="brik-reply-list">
                                <asp:Repeater ID="rptReplies" runat="server" DataSource="<%# Item.Replies %>"
                                    ItemType="BRIK.Application.Comments.CommentReplyDto" OnItemCommand="Replies_ItemCommand">
                                    <ItemTemplate>
                                        <div class="brik-reply-item">
                                            <div class="brik-comment-composer-row">
                                                <span class="brik-comment-avatar brik-comment-avatar--sm" aria-hidden="true"><%#: Item.AuthorInitials %></span>
                                                <div class="brik-comment-composer-body">
                                                    <div class="brik-comment-meta">
                                                        <span class="brik-comment-author"><%#: Item.AuthorName %></span>
                                                        <asp:PlaceHolder runat="server" Visible="<%# Item.IsOwnComment %>">
                                                            <span class="brik-comment-you">Bạn</span>
                                                        </asp:PlaceHolder>
                                                        <span class="brik-comment-time">· <%#: FormatRelativeTime(Item.CreatedAt) %><%# Item.EditedAt.HasValue ? " · đã sửa" : "" %></span>
                                                    </div>

                                                    <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId != Item.Id %>">
                                                        <div class="brik-comment-body"><%#: Item.Body %></div>
                                                    </asp:PlaceHolder>

                                                    <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId == Item.Id %>">
                                                        <div class="brik-inline-form">
                                                            <asp:TextBox ID="txtEditReply" runat="server" TextMode="MultiLine" Rows="2" MaxLength="2000"
                                                                CssClass="form-control brik-comment-textarea mb-2"
                                                                Text="<%# Item.Body %>" />
                                                            <div class="d-flex gap-2">
                                                                <asp:Button runat="server" Text="Lưu" CommandName="SaveEdit" CommandArgument="<%# Item.Id %>"
                                                                    CssClass="btn btn-sm btn-primary px-3" CausesValidation="false" />
                                                                <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelEdit"
                                                                    CssClass="btn btn-sm btn-outline-secondary" CausesValidation="false" />
                                                            </div>
                                                        </div>
                                                    </asp:PlaceHolder>

                                                    <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId != Item.Id && (Item.CanEdit || Item.CanDelete) %>">
                                                        <div class="brik-comment-actions">
                                                            <asp:LinkButton runat="server" Text="Sửa" CommandName="StartEdit" CommandArgument="<%# Item.Id %>"
                                                                CssClass="brik-comment-action-btn" Visible="<%# Item.CanEdit %>" CausesValidation="false" />
                                                            <asp:LinkButton runat="server" Text="Xóa" CommandName="DeleteComment" CommandArgument="<%# Item.Id %>"
                                                                CssClass="brik-comment-action-btn brik-comment-action-btn--danger"
                                                                Visible="<%# Item.CanDelete %>" CausesValidation="false"
                                                                OnClientClick="return confirm('Bạn có chắc muốn xóa trả lời này?');" />
                                                        </div>
                                                    </asp:PlaceHolder>
                                                </div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </asp:PlaceHolder>
                    </div>
                </div>
            </article>
        </ItemTemplate>
    </asp:Repeater>
</section>
