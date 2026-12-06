<%@ Page Title="Bài toán" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="ProblemEdit.aspx.cs" Inherits="BRIK.Admin.ProblemEdit" Async="true" %>
<%@ Import Namespace="BRIK.Domain.Entities" %>
<%@ Register Assembly="BRIK" Namespace="BRIK.Common" TagPrefix="brik" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div class="adm-form-page" data-adm-page="problem-edit">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title"><asp:Literal ID="litFormTitle" runat="server" Mode="Encode" Text="Thêm bài toán mới" /></h1>
                <p class="adm-page-sub"><asp:Literal ID="litFormSubtitle" runat="server" Mode="Encode" Text="Cấu hình thông số kỹ thuật, mô tả đề bài và chữ ký hàm cho bài toán." /></p>
            </div>
            <div class="adm-page-actions">
                <asp:PlaceHolder ID="phEditActions" runat="server" Visible="false">
                    <a id="lnkTestCases" runat="server" class="adm-btn-secondary" title="Quản lý Test cases">
                        <i data-lucide="flask-conical" aria-hidden="true"></i>
                        <span>Test cases</span>
                    </a>
                    <a id="lnkPreviewProblem" runat="server" target="_blank" rel="noopener noreferrer" class="adm-btn-secondary">
                        <i data-lucide="external-link" aria-hidden="true"></i>
                        <span>Xem bài toán</span>
                    </a>
                </asp:PlaceHolder>
                <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-btn-secondary">
                    <i data-lucide="arrow-left" aria-hidden="true"></i>
                    <span>Về danh sách</span>
                </a>
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="adm-alert adm-alert--danger" role="alert">
            <i data-lucide="circle-alert" class="adm-alert__icon" aria-hidden="true"></i>
            <span class="adm-alert__text"><asp:Literal ID="litError" runat="server" Mode="Encode" /></span>
            <button type="button" class="adm-alert__close" data-adm-alert-close="true" aria-label="Đóng thông báo" title="Đóng thông báo">
                <i data-lucide="x" aria-hidden="true"></i>
            </button>
        </asp:Panel>

        <div class="adm-form-wrap">
            <!-- Card 1: General info, execution limits & tags -->
            <div class="adm-form-card">
                <div class="adm-form-card__header">
                    <h2 class="adm-form-card__title">1. Thông tin chung</h2>
                    <div class="adm-form-card__hints">
                        <span class="adm-form-card__chip">Định danh bài toán</span>
                        <span class="adm-form-card__chip">Giới hạn tài nguyên</span>
                        <span class="adm-form-card__chip">Chủ đề</span>
                    </div>
                </div>

                <div class="adm-form-row">
                    <div class="adm-form-group adm-form-group--wide">
                        <label class="adm-form-label" for="<%: txtTitle.ClientID %>">
                            <span>Tiêu đề bài toán <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">Tối đa <%: Problem.MaxTitleLength %> ký tự</span>
                        </label>
                        <asp:TextBox
                            ID="txtTitle"
                            runat="server"
                            CssClass="adm-input"
                            MaxLength="200"
                            placeholder="Two Sum"
                            data-adm-role="title" />
                        <asp:RequiredFieldValidator
                            ID="rfvTitle"
                            runat="server"
                            ValidationGroup="AdminProblemEdit"
                            ControlToValidate="txtTitle"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Vui lòng nhập tiêu đề bài toán." />
                    </div>

                    <div class="adm-form-group adm-form-group--slug">
                        <label class="adm-form-label" for="<%: txtSlug.ClientID %>">
                            <span>Slug đường dẫn <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">Chỉ gồm a-z, 0-9 và dấu -</span>
                        </label>
                        <div class="adm-slug-row">
                            <asp:TextBox
                                ID="txtSlug"
                                runat="server"
                                CssClass="adm-input adm-input--mono"
                                MaxLength="100"
                                placeholder="two-sum"
                                data-adm-role="slug" />
                            <button
                                type="button"
                                class="adm-btn-chip adm-btn-chip--slug"
                                data-adm-slugify="true"
                                title="Tự sinh slug từ tiêu đề">
                                <i data-lucide="wand-2" aria-hidden="true"></i>
                                <span>Tự sinh slug</span>
                            </button>
                        </div>
                        <asp:RequiredFieldValidator
                            ID="rfvSlug"
                            runat="server"
                            ValidationGroup="AdminProblemEdit"
                            ControlToValidate="txtSlug"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Vui lòng nhập slug đường dẫn." />
                        <asp:RegularExpressionValidator
                            ID="revSlug"
                            runat="server"
                            ValidationGroup="AdminProblemEdit"
                            ControlToValidate="txtSlug"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Slug chỉ được chứa chữ thường a-z, số 0-9 và dấu gạch ngang (-), không có gạch ngang liên tiếp hoặc ở đầu/cuối." />
                    </div>
                </div>

                <div class="adm-form-row">
                    <div class="adm-form-group">
                        <label class="adm-form-label" for="<%: ddlDifficulty.ClientID %>">
                            <span>Độ khó <span class="adm-required" aria-hidden="true">*</span></span>
                            <span class="adm-form-label__hint">Mức độ thử thách</span>
                        </label>
                        <asp:DropDownList ID="ddlDifficulty" runat="server" CssClass="adm-select adm-select--full">
                            <asp:ListItem Value="Easy" Text="Dễ (Easy)" />
                            <asp:ListItem Value="Medium" Text="Trung bình (Medium)" />
                            <asp:ListItem Value="Hard" Text="Khó (Hard)" />
                        </asp:DropDownList>
                    </div>

                    <div class="adm-form-group">
                        <label class="adm-form-label" for="<%: txtTimeLimit.ClientID %>">
                            <span>Thời gian chạy tối đa</span>
                            <span class="adm-form-label__hint"><%: Problem.MinTimeLimitMs %> - <%: Problem.MaxTimeLimitMs %> ms</span>
                        </label>
                        <div class="adm-input-group">
                            <asp:TextBox
                                ID="txtTimeLimit"
                                runat="server"
                                TextMode="Number"
                                CssClass="adm-input adm-input--with-addon" />
                            <span class="adm-input-addon">ms</span>
                        </div>
                        <asp:RangeValidator
                            ID="rvTimeLimit"
                            runat="server"
                            ValidationGroup="AdminProblemEdit"
                            ControlToValidate="txtTimeLimit"
                            Type="Integer"
                            MinimumValue="1"
                            MaximumValue="10000"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Thời gian chạy phải là số nguyên từ 1 đến 10000 ms." />
                    </div>

                    <div class="adm-form-group">
                        <label class="adm-form-label" for="<%: txtMemoryLimit.ClientID %>">
                            <span>Bộ nhớ tối đa</span>
                            <span class="adm-form-label__hint"><%: Problem.MinMemoryLimitMb %> - <%: Problem.MaxMemoryLimitMb %> MB</span>
                        </label>
                        <div class="adm-input-group">
                            <asp:TextBox
                                ID="txtMemoryLimit"
                                runat="server"
                                TextMode="Number"
                                CssClass="adm-input adm-input--with-addon" />
                            <span class="adm-input-addon">MB</span>
                        </div>
                        <asp:RangeValidator
                            ID="rvMemoryLimit"
                            runat="server"
                            ValidationGroup="AdminProblemEdit"
                            ControlToValidate="txtMemoryLimit"
                            Type="Integer"
                            MinimumValue="1"
                            MaximumValue="1024"
                            Display="Dynamic"
                            CssClass="brik-field-error"
                            SetFocusOnError="true"
                            ErrorMessage="Bộ nhớ tối đa phải là số nguyên từ 1 đến 1024 MB." />
                    </div>
                </div>

                <div class="adm-form-group">
                    <span class="adm-form-label">
                        <span>Chủ đề thuật toán (Tags)</span>
                        <span class="adm-form-label__hint">Chọn một hoặc nhiều tag có sẵn</span>
                    </span>
                    <asp:PlaceHolder ID="phTags" runat="server">
                        <div class="adm-tag-picker">
                            <asp:CheckBoxList ID="cblTags" runat="server" RepeatLayout="UnorderedList" CssClass="adm-tag-list" />
                            <button
                                type="button"
                                class="adm-tag-add"
                                disabled="disabled"
                                aria-disabled="true"
                                title="Thêm tag mới (Sẽ có ở bản sau)">
                                <i data-lucide="plus" aria-hidden="true"></i>
                                <span>Thêm tag</span>
                            </button>
                        </div>
                    </asp:PlaceHolder>
                    <asp:Panel ID="pnlNoTags" runat="server" Visible="false">
                        <span class="adm-form-label__hint">Chưa có tag nào trong hệ thống.</span>
                    </asp:Panel>
                </div>
            </div>

            <!-- Card 2: Markdown Description -->
            <div class="adm-form-card">
                <div class="adm-form-card__header">
                    <h2 class="adm-form-card__title">2. Mô tả đề bài</h2>
                    <div class="adm-form-card__hints">
                        <span class="adm-form-card__chip">Markdown</span>
                        <span class="adm-form-card__chip">Ví dụ và ràng buộc</span>
                    </div>
                </div>

                <div class="adm-toolbar-chips">
                    <span class="adm-toolbar-chips__label">Chèn nhanh:</span>
                    <button type="button" class="adm-chip-btn" data-adm-md="**bold**">**In đậm**</button>
                    <button type="button" class="adm-chip-btn" data-adm-md="*italic*">*In nghiêng*</button>
                    <button type="button" class="adm-chip-btn" data-adm-md="`code`">`Code`</button>
                    <button
                        type="button"
                        class="adm-chip-btn"
                        data-adm-md="### Ví dụ 1:\n**Input:** `nums = [2,7,11,15]`, `target = 9`\n**Output:** `[0,1]`\n**Giải thích:** nums[0] + nums[1] = 9.">Khung ví dụ</button>
                    <button
                        type="button"
                        class="adm-chip-btn"
                        data-adm-md="### Ràng buộc:\n- `1 <= nums.length <= 10^4`\n- `-10^9 <= nums[i] <= 10^9`">Khung ràng buộc</button>
                </div>

                <div class="adm-form-group">
                    <label class="visually-hidden" for="<%: txtDescription.ClientID %>">Mô tả đề bài</label>
                    <asp:TextBox
                        ID="txtDescription"
                        runat="server"
                        TextMode="MultiLine"
                        Rows="10"
                        ValidateRequestMode="Disabled"
                        CssClass="adm-textarea adm-textarea--desc"
                        data-adm-role="description"
                        placeholder="Mô tả rõ yêu cầu bài toán, dữ liệu đầu vào/đầu ra và trường hợp biên (Markdown: **in đậm**, *in nghiêng*, `code`):&#10;&#10;Cho mảng số nguyên `nums` và `target`. Trả về chỉ số của hai phần tử có tổng bằng `target`.&#10;### Ví dụ 1:&#10;**Input:** `nums = [2,7,11,15]`, `target = 9`&#10;**Output:** `[0,1]`&#10;**Giải thích:** `nums[0] + nums[1] = 9`.&#10;### Ràng buộc:&#10;- `2 &lt;= nums.length &lt;= 10^4`, `-10^9 &lt;= nums[i] &lt;= 10^9`" />
                    <asp:RequiredFieldValidator
                        ID="rfvDescription"
                        runat="server"
                        ValidationGroup="AdminProblemEdit"
                        ControlToValidate="txtDescription"
                        Display="Dynamic"
                        CssClass="brik-field-error"
                        SetFocusOnError="true"
                        ErrorMessage="Vui lòng nhập mô tả đề bài." />
                </div>
            </div>

            <!-- Card 3: Function Signature JSON -->
            <div class="adm-form-card">
                <div class="adm-form-card__header">
                    <h2 class="adm-form-card__title">3. Chữ ký hàm chấm</h2>
                    <div class="adm-form-card__hints">
                        <span class="adm-form-card__chip">JSON</span>
                        <span class="adm-form-card__chip">Sinh mã khung và test</span>
                    </div>
                </div>

                <div class="adm-toolbar-chips">
                    <span class="adm-toolbar-chips__label">Mẫu nhanh:</span>
                    <button type="button" class="adm-chip-btn" data-adm-sig-key="twoSum">Mẫu mảng &amp; số nguyên</button>
                    <button type="button" class="adm-chip-btn" data-adm-sig-key="isPalindrome">Mẫu chuỗi &amp; boolean</button>
                    <button type="button" class="adm-chip-btn" data-adm-sig-key="maxSubArray">Mẫu trả về số nguyên</button>
                </div>

                <div class="adm-form-group">
                    <label class="visually-hidden" for="<%: txtSignature.ClientID %>">Chữ ký hàm JSON</label>
                    <asp:TextBox
                        ID="txtSignature"
                        runat="server"
                        TextMode="MultiLine"
                        Rows="4"
                        MaxLength="2000"
                        CssClass="adm-textarea adm-textarea--code"
                        data-adm-role="signature"
                        placeholder='{"name":"solve","params":[{"name":"nums","type":"int[]"},{"name":"target","type":"int"}],"returns":"int[]"}' />
                    <asp:RequiredFieldValidator
                        ID="rfvSignature"
                        runat="server"
                        ValidationGroup="AdminProblemEdit"
                        ControlToValidate="txtSignature"
                        Display="Dynamic"
                        CssClass="brik-field-error"
                        SetFocusOnError="true"
                        ErrorMessage="Vui lòng nhập chữ ký hàm (JSON)." />
                    <div class="adm-code-hint">
                        <i data-lucide="lightbulb" class="adm-code-hint__icon" aria-hidden="true"></i>
                        <span class="adm-code-hint__text">
                            <strong>Gợi ý cú pháp:</strong>
                            <code>{"name":"fn_name","params":[{"name":"param1","type":"int[]"}],"returns":"int[]"}</code>
                            - Kiểu hỗ trợ:
                            <code>int</code>, <code>long</code>, <code>double</code>, <code>bool</code>, <code>string</code>, <code>int[]</code>, <code>string[]</code>
                        </span>
                    </div>
                </div>
            </div>

            <div class="adm-form-actions">
                <brik:SubmitButton
                    ID="btnSave"
                    runat="server"
                    Text="Lưu bài toán"
                    ValidationGroup="AdminProblemEdit"
                    CssClass="adm-btn-primary"
                    OnClick="BtnSave_Click"
                    data-brik-once="true">
                    <i data-lucide="save" aria-hidden="true"></i>
                    <span>Lưu bài toán</span>
                </brik:SubmitButton>
                <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-btn-secondary">Hủy bỏ</a>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
