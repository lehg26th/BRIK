<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="CodeEditor.ascx.cs" Inherits="BRIK.Controls.CodeEditor" %>
<%-- Reusable CodeMirror 5 editor. Renders the header (language + reset) and the editor body; the host page
     wraps it in .brik-editor-panel and adds its own footer. Scripts/editor.js reads every setting from data-*:
     no inline <script>, starter code travels HTML-encoded in data-templates (JSON). Everything editor.js looks
     up (notice, reset button, status) is scoped to the root element, so a page can host several editors. --%>
<div class="brik-editor-root" data-brik-editor-root="true">
<div class="brik-editor-header">
    <div class="d-flex align-items-center gap-2">
        <asp:Label ID="lblLanguage" runat="server" AssociatedControlID="ddlLanguage" CssClass="visually-hidden" Text="Ngôn ngữ:" />
        <asp:DropDownList ID="ddlLanguage" runat="server" CssClass="form-select form-select-sm brik-editor-language">
            <asp:ListItem Value="CSharp" Text="C#" />
            <asp:ListItem Value="Python" Text="Python 3" />
            <asp:ListItem Value="Cpp" Text="C++" />
        </asp:DropDownList>
    </div>
    <div class="brik-editor-actions">
        <button type="button" class="brik-editor-action-btn" data-editor-copy="true" title="Sao chép mã nguồn" aria-label="Sao chép mã nguồn">
            <i data-lucide="copy" class="brik-editor-icon brik-editor-icon--copy" aria-hidden="true"></i>
            <i data-lucide="check" class="brik-editor-icon brik-editor-icon--copied" aria-hidden="true"></i>
        </button>
        <asp:PlaceHolder ID="phReset" runat="server">
            <button type="button" class="brik-editor-action-btn" data-editor-reset="true" title="Khôi phục hàm mẫu của ngôn ngữ đang chọn" aria-label="Khôi phục hàm mẫu của ngôn ngữ đang chọn">
                <i data-lucide="rotate-ccw" class="brik-editor-icon" aria-hidden="true"></i>
            </button>
        </asp:PlaceHolder>
    </div>
</div>
<p class="brik-editor-notice" data-editor-notice="true" role="status" <%: NoticeHiddenAttribute %>><%: MissingStarterCodeMessage %></p>
<div class="brik-editor-container"
     data-brik-editor="true"
     data-language="<%: SelectedLanguage %>"
     data-readonly="<%: ReadOnly ? "true" : "false" %>"
     data-target="<%: hfSource.ClientID %>"
     data-language-select="<%: ddlLanguage.ClientID %>"
     data-templates="<%: StarterCodesJson %>">
    <%-- No name attribute: the textarea is never posted. The code posts through hfSource only. --%>
    <textarea class="d-none" aria-label="Mã nguồn" spellcheck="false">
<%: EditorCode %></textarea>
    <%-- Source code legitimately contains "<" (e.g. vector<int>): request validation is disabled for this
         field only, never for the page. The value is always re-encoded on output (F-14 AC2). --%>
    <asp:HiddenField ID="hfSource" runat="server" ValidateRequestMode="Disabled" EnableViewState="false" />
</div>
<div class="brik-editor-status small text-muted" data-editor-status="true" aria-live="polite">Sẵn sàng soạn thảo</div>
</div>
