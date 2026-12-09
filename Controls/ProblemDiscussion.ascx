<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="ProblemDiscussion.ascx.cs" Inherits="BRIK.Controls.ProblemDiscussion" %>

<section id="discussion" class="brik-discussion-section" aria-labelledby="discussionHeading">
    <div class="brik-discussion-header">
        <div class="brik-discussion-title-wrap">
            <h2 id="discussionHeading" class="h5 fw-bold mb-0">Thảo luận</h2>
            <span class="brik-discussion-count"><%: TotalCountText %></span>
        </div>
        <asp:PlaceHolder ID="phStatusAc" runat="server" Visible="false">
            <span class="brik-discussion-status brik-discussion-status--ac">
                <span>Có thể bình luận</span>
            </span>
        </asp:PlaceHolder>
        <asp:PlaceHolder ID="phStatusLocked" runat="server" Visible="false">
            <span class="brik-discussion-status brik-discussion-status--locked" title="Cần Accepted bài này để bình luận">
                <span>Chỉ xem</span>
            </span>
        </asp:PlaceHolder>
    </div>

    <asp:PlaceHolder ID="phFeedback" runat="server" Visible="false">
        <div class="alert alert-warning py-2 px-3 small mb-3" role="alert">
            <asp:Literal ID="litFeedback" runat="server" Mode="Encode" />
        </div>
    </asp:PlaceHolder>

    <asp:PlaceHolder ID="phComposer" runat="server" Visible="false">
        <div class="brik-comment-composer">
            <div class="brik-comment-composer-row">
                <span class="brik-comment-avatar" aria-hidden="true"><%: CurrentUserInitials %></span>
                <div class="brik-comment-composer-body">
                    <div class="brik-comment-composer-title">Chia sẻ cách giải của bạn</div>
                    <asp:TextBox ID="txtNewComment" runat="server" TextMode="MultiLine" Rows="3" MaxLength="2000"
                        CssClass="form-control brik-comment-textarea"
                        placeholder="Ý tưởng, độ phức tạp, lỗi bạn từng gặp" />
                    <asp:RequiredFieldValidator ID="rfvNewComment" runat="server"
                        ControlToValidate="txtNewComment"
                        ValidationGroup="NewComment"
                        ErrorMessage="Vui lòng nhập nội dung bình luận."
                        CssClass="brik-field-error mt-1"
                        Display="Dynamic" />
                    <div class="brik-comment-composer-footer">
                        <span class="brik-comment-hint">Văn bản thuần · tối đa 2.000 ký tự</span>
                        <asp:Button ID="btnPostComment" runat="server" Text="Đăng bình luận"
                            CssClass="brik-comment-btn brik-comment-btn--primary"
                            ValidationGroup="NewComment"
                            data-brik-once="true"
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
            <article id="comment-<%#: Item.Id %>" class="brik-comment-card">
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
                                    CssClass="form-control brik-comment-textarea"
                                    Text="<%# EditDraftFor(Item.Id, Item.Body) %>" />
                                <div class="brik-inline-form__actions">
                                    <asp:Button runat="server" Text="Lưu" CommandName="SaveEdit" CommandArgument="<%# Item.Id %>"
                                        CssClass="brik-comment-btn brik-comment-btn--primary" CausesValidation="false"
                                        data-brik-once="true" />
                                    <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelEdit"
                                        CssClass="brik-comment-btn brik-comment-btn--ghost" CausesValidation="false" />
                                </div>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# !Item.IsDeleted && EditingCommentId != Item.Id %>">
                            <div class="brik-comment-actions">
                                <asp:LinkButton runat="server" Text="Trả lời" CommandName="StartReply" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn" Visible="<%# CanComment %>" CausesValidation="false" />
                                <asp:LinkButton runat="server" CommandName="StartEdit" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn brik-comment-action-btn--icon" Visible="<%# Item.CanEdit %>" CausesValidation="false"
                                    ToolTip="Sửa" aria-label="Sửa bình luận">
                                    <i data-lucide="pencil" aria-hidden="true"></i>
                                </asp:LinkButton>
                                <asp:LinkButton runat="server" CommandName="DeleteComment" CommandArgument="<%# Item.Id %>"
                                    CssClass="brik-comment-action-btn brik-comment-action-btn--icon brik-comment-action-btn--danger"
                                    Visible="<%# Item.CanDelete %>" CausesValidation="false"
                                    ToolTip="Xóa" aria-label="Xóa bình luận"
                                    data-brik-confirm="Bạn có chắc chắn muốn xóa bình luận này?"
                                    data-brik-confirm-title="Xóa bình luận?"
                                    data-brik-confirm-ok="Xóa"
                                    data-brik-confirm-icon="trash-2">
                                    <i data-lucide="trash-2" aria-hidden="true"></i>
                                </asp:LinkButton>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# ReplyingToCommentId == Item.Id && CanComment %>">
                            <div class="brik-inline-form">
                                <asp:TextBox ID="txtReplyBody" runat="server" TextMode="MultiLine" Rows="2" MaxLength="2000"
                                    CssClass="form-control brik-comment-textarea"
                                    placeholder="Viết trả lời cho bình luận này"
                                    Text="<%# ReplyDraftFor(Item.Id) %>" />
                                <div class="brik-inline-form__actions">
                                    <asp:Button runat="server" Text="Gửi trả lời" CommandName="SaveReply" CommandArgument="<%# Item.Id %>"
                                        CssClass="brik-comment-btn brik-comment-btn--primary" CausesValidation="false"
                                        data-brik-once="true" />
                                    <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelReply"
                                        CssClass="brik-comment-btn brik-comment-btn--ghost" CausesValidation="false" />
                                </div>
                            </div>
                        </asp:PlaceHolder>

                        <asp:PlaceHolder runat="server" Visible="<%# Item.Replies.Count > 0 %>">
                            <div class="brik-reply-list">
                                <asp:Repeater ID="rptReplies" runat="server" DataSource="<%# Item.Replies %>"
                                    ItemType="BRIK.Application.Comments.CommentReplyDto" OnItemCommand="Replies_ItemCommand">
                                    <ItemTemplate>
                                        <div id="comment-<%#: Item.Id %>" class="brik-reply-item">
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
                                                                CssClass="form-control brik-comment-textarea"
                                                                Text="<%# EditDraftFor(Item.Id, Item.Body) %>" />
                                                            <div class="brik-inline-form__actions">
                                                                <asp:Button runat="server" Text="Lưu" CommandName="SaveEdit" CommandArgument="<%# Item.Id %>"
                                                                    CssClass="brik-comment-btn brik-comment-btn--primary" CausesValidation="false"
                                                                    data-brik-once="true" />
                                                                <asp:LinkButton runat="server" Text="Hủy" CommandName="CancelEdit"
                                                                    CssClass="brik-comment-btn brik-comment-btn--ghost" CausesValidation="false" />
                                                            </div>
                                                        </div>
                                                    </asp:PlaceHolder>

                                                    <asp:PlaceHolder runat="server" Visible="<%# EditingCommentId != Item.Id && (Item.CanEdit || Item.CanDelete) %>">
                                                        <div class="brik-comment-actions">
                                                            <asp:LinkButton runat="server" CommandName="StartEdit" CommandArgument="<%# Item.Id %>"
                                                                CssClass="brik-comment-action-btn brik-comment-action-btn--icon" Visible="<%# Item.CanEdit %>" CausesValidation="false"
                                                                ToolTip="Sửa" aria-label="Sửa trả lời">
                                                                <i data-lucide="pencil" aria-hidden="true"></i>
                                                            </asp:LinkButton>
                                                            <asp:LinkButton runat="server" CommandName="DeleteComment" CommandArgument="<%# Item.Id %>"
                                                                CssClass="brik-comment-action-btn brik-comment-action-btn--icon brik-comment-action-btn--danger"
                                                                Visible="<%# Item.CanDelete %>" CausesValidation="false"
                                                                ToolTip="Xóa" aria-label="Xóa trả lời"
                                                                data-brik-confirm="Bạn có chắc chắn muốn xóa trả lời này?"
                                                                data-brik-confirm-title="Xóa trả lời?"
                                                                data-brik-confirm-ok="Xóa"
                                                                data-brik-confirm-icon="trash-2">
                                                                <i data-lucide="trash-2" aria-hidden="true"></i>
                                                            </asp:LinkButton>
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
