<%@ Page Title="Quản lý Test Cases" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="TestCases.aspx.cs" Inherits="BRIK.Admin.TestCases" Async="true" %>
<%@ Import Namespace="BRIK.Domain.Entities" %>
<%@ Register Assembly="BRIK" Namespace="BRIK.Common" TagPrefix="brik" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div class="adm-form-page" data-adm-page="test-cases">
        <asp:Panel ID="pnlNoProblems" runat="server" Visible="false" CssClass="adm-empty-state">
            <i data-lucide="inbox" class="adm-empty-state__icon" aria-hidden="true"></i>
            <h2 class="adm-empty-state__title">Chưa có bài toán nào</h2>
            <p class="adm-empty-state__desc">Hãy tạo một bài toán mới trước khi cấu hình test case.</p>
            <a href="<%: ResolveUrl("~/Admin/ProblemEdit.aspx") %>" class="adm-btn-primary">
                <i data-lucide="plus" aria-hidden="true"></i>
                <span>Thêm bài toán mới</span>
            </a>
        </asp:Panel>

        <asp:Panel ID="pnlWorkspace" runat="server">
            <div class="adm-page-header">
                <div class="adm-page-title-wrap">
                    <h1 class="adm-page-title">Quản lý Test Cases</h1>
                    <p class="adm-page-sub">Cấu hình các bộ test mẫu và test ẩn phục vụ chấm bài tự động.</p>
                </div>
                <div class="adm-page-actions">
                    <div class="adm-tc-dropdown-wrap">
                        <span id="spnProblemStatus" runat="server" class="badge-status">
                            <asp:Literal ID="litProblemStatus" runat="server" Mode="Encode" />
                        </span>
                        <asp:DropDownList
                            ID="ddlProblems"
                            runat="server"
                            AutoPostBack="true"
                            CausesValidation="false"
                            OnSelectedIndexChanged="DdlProblems_SelectedIndexChanged"
                            aria-label="Chọn bài toán"
                            CssClass="adm-select adm-tc-problem-select" />
                    </div>
                    <a id="lnkEditProblem" runat="server" class="adm-btn-secondary">
                        <i data-lucide="edit-3" aria-hidden="true"></i>
                        <span>Sửa bài toán</span>
                    </a>
                    <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-btn-secondary">
                        <i data-lucide="arrow-left" aria-hidden="true"></i>
                        <span>Về danh sách</span>
                    </a>
                </div>
            </div>

            <asp:Panel ID="pnlPublishWarning" runat="server" Visible="false" CssClass="adm-alert adm-alert--warning" role="status">
                <i data-lucide="info" class="adm-alert__icon" aria-hidden="true"></i>
                <span class="adm-alert__text">Bài toán cần ít nhất <strong>1 test mẫu</strong> và <strong>1 test ẩn</strong> để đủ điều kiện xuất bản.</span>
            </asp:Panel>

            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="adm-alert adm-alert--danger" role="alert">
                <i data-lucide="circle-alert" class="adm-alert__icon" aria-hidden="true"></i>
                <span class="adm-alert__text"><asp:Literal ID="litError" runat="server" Mode="Encode" /></span>
                <button type="button" class="adm-alert__close" data-adm-alert-close="true" aria-label="Đóng thông báo" title="Đóng thông báo">
                    <i data-lucide="x" aria-hidden="true"></i>
                </button>
            </asp:Panel>

            <!-- Card 1: Add / Edit Test Case Form -->
            <div class="adm-form-card">
                <div class="adm-form-card__header">
                    <h2 class="adm-form-card__title">
                        <asp:Literal ID="litFormTitle" runat="server" Mode="Encode" Text="Thêm Test Case Mới" />
                    </h2>
                    <div class="adm-form-card__hints">
                        <span class="adm-form-card__chip">
                            <asp:Literal ID="litSignatureInputHint" runat="server" Mode="Encode" />
                        </span>
                        <span id="spnSignatureOutputHint" runat="server" class="adm-form-card__chip">
                            <asp:Literal ID="litSignatureOutputHint" runat="server" Mode="Encode" />
                        </span>
                    </div>
                </div>

                <div class="adm-tc-meta-row">
                    <div class="adm-form-group adm-tc-order-group">
                        <label class="adm-form-label" for="<%: txtOrder.ClientID %>">
                            <span>Thứ tự (Order) <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">Số nguyên dương, duy nhất</span>
                        </label>
                        <asp:TextBox
                            ID="txtOrder"
                            runat="server"
                            TextMode="Number"
                            CssClass="adm-input adm-input--mono"
                            min="1"
                            placeholder="1" />
                        <asp:RequiredFieldValidator
                            ID="rfvOrder"
                            runat="server"
                            ValidationGroup="AdminTestCase"
                            ControlToValidate="txtOrder"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Vui lòng nhập thứ tự test." />
                        <asp:RangeValidator
                            ID="rvOrder"
                            runat="server"
                            ValidationGroup="AdminTestCase"
                            ControlToValidate="txtOrder"
                            Type="Integer"
                            MinimumValue="1"
                            MaximumValue="2147483647"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Thứ tự test phải là số nguyên từ 1 trở lên." />
                        <asp:Label ID="lblOrderError" runat="server" CssClass="brik-field-error" Visible="false" />
                    </div>

                    <div class="adm-form-group adm-tc-hidden-group">
                        <span class="adm-form-label">
                            <span>Loại test</span>
                            <span class="adm-form-label__hint">Không hiển thị công khai trên đề bài</span>
                        </span>
                        <label class="adm-checkbox-label" for="<%: chkIsHidden.ClientID %>">
                            <asp:CheckBox ID="chkIsHidden" runat="server" />
                            <span>Đây là test ẩn</span>
                        </label>
                    </div>
                </div>

                <div class="adm-tc-form-grid">
                    <div class="adm-form-group">
                        <label class="adm-form-label" for="<%: txtInput.ClientID %>">
                            <span>Đầu vào (Input) <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">Mỗi dòng 1 giá trị JSON đúng thứ tự tham số</span>
                        </label>
                        <asp:TextBox
                            ID="txtInput"
                            runat="server"
                            TextMode="MultiLine"
                            Rows="4"
                            ValidateRequestMode="Disabled"
                            CssClass="adm-textarea adm-textarea--code"
                            placeholder="[2,7,11,15]&#10;9" />
                        <asp:RequiredFieldValidator
                            ID="rfvInput"
                            runat="server"
                            ValidationGroup="AdminTestCase"
                            ControlToValidate="txtInput"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Vui lòng nhập đầu vào (Input)." />
                        <asp:Label ID="lblInputError" runat="server" CssClass="brik-field-error" Visible="false" />
                    </div>

                    <div class="adm-form-group">
                        <label class="adm-form-label" for="<%: txtExpectedOutput.ClientID %>">
                            <span>Kết quả mong đợi (Expected Output) <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">1 giá trị JSON dạng gọn</span>
                        </label>
                        <asp:TextBox
                            ID="txtExpectedOutput"
                            runat="server"
                            TextMode="MultiLine"
                            Rows="4"
                            ValidateRequestMode="Disabled"
                            CssClass="adm-textarea adm-textarea--code"
                            placeholder="[0,1]" />
                        <asp:RequiredFieldValidator
                            ID="rfvExpectedOutput"
                            runat="server"
                            ValidationGroup="AdminTestCase"
                            ControlToValidate="txtExpectedOutput"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Vui lòng nhập kết quả mong đợi (Expected Output)." />
                        <asp:Label ID="lblExpectedError" runat="server" CssClass="brik-field-error" Visible="false" />
                    </div>
                </div>

                <div class="adm-tc-form-footer">
                    <div class="adm-code-hint adm-tc-format-hint">
                        <i data-lucide="lightbulb" class="adm-code-hint__icon" aria-hidden="true"></i>
                        <span class="adm-code-hint__text">
                            <strong>Gợi ý định dạng:</strong> Input và Expected giữ nguyên văn (không trim). Expected dạng JSON gọn, không khoảng trắng thừa ngoài chuỗi (vd: <code>[0,1]</code> thay vì <code>[0, 1]</code>).
                        </span>
                    </div>
                    <div class="adm-tc-form-actions">
                        <brik:SubmitButton
                            ID="btnSaveTest"
                            runat="server"
                            ValidationGroup="AdminTestCase"
                            CssClass="adm-btn-primary"
                            OnClick="BtnSave_Click"
                            data-brik-once="true">
                            <i id="icoSaveTest" runat="server" data-lucide="plus" aria-hidden="true"></i>
                            <span><asp:Literal ID="litSaveBtnText" runat="server" Mode="Encode" Text="Thêm Test Case" /></span>
                        </brik:SubmitButton>
                        <asp:LinkButton
                            ID="btnCancelEdit"
                            runat="server"
                            Visible="false"
                            CausesValidation="false"
                            CssClass="adm-btn-secondary"
                            OnClick="BtnCancelEdit_Click">
                            <i data-lucide="x" aria-hidden="true"></i>
                            <span>Hủy sửa</span>
                        </asp:LinkButton>
                    </div>
                </div>
            </div>

            <!-- Card 2: Test Cases Table -->
            <div class="adm-table-wrap">
                <div class="adm-tc-table-header">
                    <h2 class="adm-form-card__title">Danh sách Test Cases</h2>
                    <div class="adm-form-card__hints">
                        <span class="adm-form-card__chip"><asp:Literal ID="litSampleCount" runat="server" Mode="Encode" Text="0" /> mẫu</span>
                        <span class="adm-form-card__chip"><asp:Literal ID="litHiddenCount" runat="server" Mode="Encode" Text="0" /> ẩn</span>
                    </div>
                </div>

                <div class="adm-table-scroll">
                    <asp:Repeater
                        ID="rptTestCases"
                        runat="server"
                        ItemType="BRIK.Application.Admin.AdminTestCaseItemDto"
                        OnItemCommand="RptTestCases_ItemCommand">
                        <HeaderTemplate>
                            <table class="adm-table" id="tblTestCases">
                                <thead>
                                    <tr>
                                        <th class="adm-col-center" style="width: 78px;">Thứ tự</th>
                                        <th>Đầu vào (Input)</th>
                                        <th>Kết quả mong đợi (Expected)</th>
                                        <th style="width: 132px;">Loại test</th>
                                        <th style="width: 270px; min-width: 250px;">Thao tác</th>
                                    </tr>
                                </thead>
                                <tbody>
                        </HeaderTemplate>
                        <ItemTemplate>
                            <tr class="adm-tc-row">
                                <td class="adm-tc-order-cell">#<%#: Item.Order %></td>
                                <td>
                                    <pre class="adm-tc-code-box"><%#: Item.Input %></pre>
                                </td>
                                <td>
                                    <pre class="adm-tc-code-box"><%#: Item.ExpectedOutput %></pre>
                                </td>
                                <td>
                                    <span class="badge-status <%#: Item.IsHidden ? "badge-status--draft" : "badge-status--published" %>">
                                        <i data-lucide="<%#: Item.IsHidden ? "eye-off" : "eye" %>" aria-hidden="true"></i>
                                        <span><%#: Item.IsHidden ? "Test ẩn" : "Test mẫu" %></span>
                                    </span>
                                </td>
                                <td>
                                    <div class="adm-actions-cell">
                                        <asp:LinkButton
                                            ID="btnEditTest"
                                            runat="server"
                                            CausesValidation="false"
                                            CommandName="EditTest"
                                            CommandArgument='<%#: Item.Id %>'
                                            CssClass="adm-btn-chip"
                                            ToolTip="Chỉnh sửa test case">
                                            <i data-lucide="edit-3" aria-hidden="true"></i>
                                            <span>Sửa</span>
                                        </asp:LinkButton>
                                        <asp:LinkButton
                                            ID="btnToggleHidden"
                                            runat="server"
                                            CausesValidation="false"
                                            CommandName="ToggleHidden"
                                            CommandArgument='<%#: Item.Id %>'
                                            CssClass="adm-btn-chip"
                                            ToolTip='<%#: Item.IsHidden ? "Chuyển sang Test mẫu" : "Chuyển sang Test ẩn" %>'>
                                            <i data-lucide="<%#: Item.IsHidden ? "eye" : "eye-off" %>" aria-hidden="true"></i>
                                            <span><%#: Item.IsHidden ? "Sang Mẫu" : "Sang Ẩn" %></span>
                                        </asp:LinkButton>
                                        <asp:LinkButton
                                            ID="btnDeleteTest"
                                            runat="server"
                                            CausesValidation="false"
                                            CommandName="DeleteTest"
                                            CommandArgument='<%#: Item.Id %>'
                                            CssClass="adm-btn-chip adm-btn-chip--danger"
                                            data-adm-confirm="Bạn có chắc chắn muốn xóa test case này không?"
                                            data-adm-confirm-title="Xóa test case?"
                                            data-adm-confirm-ok="Xóa"
                                            data-adm-confirm-icon="trash-2"
                                            data-adm-confirm-tone="danger"
                                            ToolTip="Xóa test case">
                                            <i data-lucide="trash-2" aria-hidden="true"></i>
                                            <span>Xóa</span>
                                        </asp:LinkButton>
                                    </div>
                                </td>
                            </tr>
                        </ItemTemplate>
                        <FooterTemplate>
                                </tbody>
                            </table>
                        </FooterTemplate>
                    </asp:Repeater>
                </div>

                <asp:Panel ID="pnlNoTests" runat="server" Visible="false" CssClass="adm-empty-state">
                    <i data-lucide="flask-conical" class="adm-empty-state__icon" aria-hidden="true"></i>
                    <h3 class="adm-empty-state__title">Chưa có test case nào</h3>
                    <p class="adm-empty-state__desc">Hãy thêm ít nhất 1 test mẫu và 1 test ẩn ở khung phía trên để sẵn sàng chấm bài.</p>
                </asp:Panel>

                <div id="tcPager" class="adm-pager" style="display: none;"></div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
