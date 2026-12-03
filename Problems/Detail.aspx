<%@ Page Title="Chi tiết bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" %>

<script runat="server">
    protected string ProblemTitle = "1. Tính tổng tích lũy (Prefix Sum)";
    protected string ProblemDifficulty = "Easy";
    protected string TimeLimit = "2000 ms";
    protected string MemoryLimit = "256 MB";
    protected string ActiveLanguage = "csharp";
    protected string RunResultText = "";
    protected bool ShowRunResult = false;
    protected string AlertCssClass = "alert-info";

    // Mẫu code khởi tạo theo 3 ngôn ngữ (F-14, BR-24)
    protected string CodeTemplateCSharp = @"public class Solution {
    public int[] RunningSum(int[] nums) {
        // Viết lời giải của bạn ở đây
        for (int i = 1; i < nums.Length; i++) {
            nums[i] += nums[i - 1];
        }
        return nums;
    }
}";

    protected string CodeTemplatePython = @"class Solution:
    def runningSum(self, nums: list[int]) -> list[int]:
        # Viết lời giải của bạn ở đây
        for i in range(1, len(nums)):
            nums[i] += nums[i - 1]
        return nums";

    protected string CodeTemplateCpp = @"#include <vector>

class Solution {
public:
    std::vector<int> runningSum(std::vector<int>& nums) {
        // Viết lời giải của bạn ở đây
        for (int i = 1; i < (int)nums.size(); i++) {
            nums[i] += nums[i - 1];
        }
        return nums;
    }
};";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            ddlLanguage.SelectedValue = "csharp";
            txtInitialSource.Text = CodeTemplateCSharp;
            hfCurrentSource.Value = CodeTemplateCSharp;
        }
        else
        {
            // Keep the editor mode in sync with the selected language after Run/Submit postbacks.
            ActiveLanguage = ddlLanguage.SelectedValue;
        }
    }

    protected void ddlLanguage_SelectedIndexChanged(object sender, EventArgs e)
    {
        ActiveLanguage = ddlLanguage.SelectedValue;
        string templateCode = "";
        switch (ActiveLanguage)
        {
            case "python":
                templateCode = CodeTemplatePython;
                break;
            case "cpp":
                templateCode = CodeTemplateCpp;
                break;
            default:
                templateCode = CodeTemplateCSharp;
                break;
        }
        txtInitialSource.Text = templateCode;
        hfCurrentSource.Value = templateCode;

        // Script cập nhật lại CodeMirror trên client
        string script = string.Format(
            "if (window.brikDetailEditor) {{ " +
            "  window.brikDetailEditor.setValue({0}); " +
            "  var modeMap = {{ csharp: 'text/x-csharp', cpp: 'text/x-c++src', python: 'python' }}; " +
            "  window.brikDetailEditor.setOption('mode', modeMap['{1}'] || 'text/plain'); " +
            "}}",
            HttpUtility.JavaScriptStringEncode(templateCode, true),
            ActiveLanguage
        );
        ScriptManager.RegisterStartupScript(this, GetType(), "changeLangCode", script, true);
    }

    protected void btnRun_Click(object sender, EventArgs e)
    {
        // Chạy thử với test mẫu (F-22, Kind = Run)
        string submittedCode = hfCurrentSource.Value;
        if (string.IsNullOrWhiteSpace(submittedCode))
        {
            submittedCode = txtInitialSource.Text;
        }

        ShowRunResult = true;
        AlertCssClass = "alert-success";
        // Plain text only: the console HTML-encodes it, so markup would show up as literal tags.
        RunResultText = "[Chạy thử] Chấp nhận (Accepted)! Đã vượt qua 2/2 test case mẫu. " +
                        "Thời gian thực thi: 36 ms · Bộ nhớ sử dụng: 14.2 MB. " +
                        "Test 1: nums = [1, 2, 3, 4] → Output: [1, 3, 6, 10] (Khớp Expected). " +
                        "Test 2: nums = [1, 1, 1, 1] → Output: [1, 2, 3, 4] (Khớp Expected).";
    }

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        // Nộp bài chính thức (F-21, Kind = Submit)
        string submittedCode = hfCurrentSource.Value;
        if (string.IsNullOrWhiteSpace(submittedCode))
        {
            ShowRunResult = true;
            AlertCssClass = "alert-danger";
            RunResultText = "Lỗi: Vui lòng nhập mã nguồn trước khi nộp bài.";
            return;
        }

        ShowRunResult = true;
        AlertCssClass = "alert-info";
        RunResultText = "[Nộp bài thành công] Mã bài nộp đã được đưa vào hàng đợi chấm (Pending)... " +
                        "Hệ thống đang chuyển tới trang theo dõi kết quả /Submissions/Detail.aspx?id=101";
    }
</script>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <!-- CodeMirror 5 Stylesheets cục bộ -->
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/codemirror.css") %>" />
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/theme/dracula.css") %>" />
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/css/problem-detail.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid px-lg-4">
        <div class="brik-split-layout">
            
            <!-- ================= CỘT TRÁI: ĐỀ BÀI, VÍ DỤ VÀ THÔNG TIN ================= -->
            <section class="brik-pane-left" aria-label="Nội dung đề bài và thông tin">
                <div class="brik-pane-card">
                    <h1 class="h4 fw-bold mb-2"><%: ProblemTitle %></h1>
                    
                    <div class="brik-meta-bar">
                        <span class="brik-badge-diff brik-badge-diff-easy">Dễ (Easy)</span>
                        <span class="brik-tag">Mảng (Array)</span>
                        <span class="brik-tag">Prefix Sum</span>
                        <span class="brik-limits ms-auto">
                            <i data-lucide="clock" class="inline-icon" style="width:14px;height:14px;"></i> <%: TimeLimit %> · 
                            <i data-lucide="hard-drive" class="inline-icon" style="width:14px;height:14px;"></i> <%: MemoryLimit %>
                        </span>
                    </div>

                    <!-- Tabs chuyển đổi giữa Đề bài, Hướng dẫn và Bình luận -->
                    <ul class="nav nav-tabs mb-3" id="problemTabs" role="tablist">
                        <li class="nav-item" role="presentation">
                            <button class="nav-link active" id="desc-tab" data-bs-toggle="tab" data-bs-target="#tab-desc" type="button" role="tab">Đề bài</button>
                        </li>
                        <li class="nav-item" role="presentation">
                            <button class="nav-link" id="submissions-tab" data-bs-toggle="tab" data-bs-target="#tab-submissions" type="button" role="tab">Lịch sử nộp</button>
                        </li>
                        <li class="nav-item" role="presentation">
                            <button class="nav-link" id="comments-tab" data-bs-toggle="tab" data-bs-target="#tab-comments" type="button" role="tab">Bình luận (3)</button>
                        </li>
                    </ul>

                    <div class="tab-content" id="problemTabContent">
                        <!-- Tab 1: Đề bài & Test case mẫu -->
                        <div class="tab-pane fade show active" id="tab-desc" role="tabpanel">
                            <div class="problem-statement mb-3">
                                <p>Cho một mảng số nguyên <code>nums</code>. Định nghĩa mảng tổng tích lũy của mảng đó là <code>runningSum[i] = sum(nums[0]…nums[i])</code>.</p>
                                <p>Hãy trả về mảng kết quả là tổng tích lũy của <code>nums</code>.</p>
                            </div>

                            <h2 class="h6 fw-bold mt-4 mb-2">Ví dụ mẫu (Sample Testcases):</h2>
                            
                            <div class="brik-sample-box">
                                <div class="fw-semibold text-primary mb-1">Ví dụ 1:</div>
                                <pre><strong>Input:</strong> nums = [1, 2, 3, 4]
<strong>Output:</strong> [1, 3, 6, 10]
<strong>Giải thích:</strong> Tổng tích lũy được tính như sau: [1, 1+2, 1+2+3, 1+2+3+4] = [1, 3, 6, 10].</pre>
                            </div>

                            <div class="brik-sample-box">
                                <div class="fw-semibold text-primary mb-1">Ví dụ 2:</div>
                                <pre><strong>Input:</strong> nums = [1, 1, 1, 1, 1]
<strong>Output:</strong> [1, 2, 3, 4, 5]
<strong>Giải thích:</strong> Tổng tích lũy là: [1, 1+1, 1+1+1, 1+1+1+1, 1+1+1+1+1].</pre>
                            </div>

                            <h2 class="h6 fw-bold mt-4 mb-2">Ràng buộc (Constraints):</h2>
                            <ul class="small ps-3 text-secondary">
                                <li><code>1 &le; nums.length &le; 1000</code></li>
                                <li><code>-10^6 &le; nums[i] &le; 10^6</code></li>
                                <li>Chữ ký hàm: <code>runningSum(int[] nums) -&gt; int[]</code></li>
                            </ul>
                        </div>

                        <!-- Tab 2: Lịch sử nộp -->
                        <div class="tab-pane fade" id="tab-submissions" role="tabpanel">
                            <div class="table-responsive">
                                <table class="table table-sm table-hover align-middle">
                                    <thead>
                                        <tr>
                                            <th>Trạng thái</th>
                                            <th>Ngôn ngữ</th>
                                            <th>Thời gian</th>
                                            <th>Bộ nhớ</th>
                                            <th>Ngày nộp</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        <tr>
                                            <td><span class="badge bg-success">Accepted</span></td>
                                            <td>C#</td>
                                            <td>38 ms</td>
                                            <td>14.1 MB</td>
                                            <td>Vừa xong</td>
                                        </tr>
                                        <tr>
                                            <td><span class="badge bg-danger">Wrong Answer</span></td>
                                            <td>Python 3</td>
                                            <td>52 ms</td>
                                            <td>15.8 MB</td>
                                            <td>10 phút trước</td>
                                        </tr>
                                    </tbody>
                                </table>
                            </div>
                        </div>

                        <!-- Tab 3: Bình luận -->
                        <div class="tab-pane fade" id="tab-comments" role="tabpanel">
                            <div class="alert alert-light border small">
                                Bạn cần hoàn thành bài tập (Accepted) để tham gia thảo luận và gửi bình luận.
                            </div>
                            <div class="d-flex flex-column gap-2">
                                <div class="border-bottom pb-2">
                                    <div class="fw-semibold small">user_pro_dev <span class="text-muted fw-normal">· 1 ngày trước</span></div>
                                    <div class="small mt-1">Bài này có thể tận dụng mảng gốc để tối ưu O(1) space complexity!</div>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </section>

            <!-- ================= CỘT PHẢI: TRÌNH SOẠN CODE (CODEMIRROR 5) VÀ THAO TÁC ================= -->
            <section class="brik-pane-right" aria-label="Khu vực lập trình và nộp bài">
                <div class="brik-editor-panel">
                    
                    <!-- Thanh tiêu đề Editor: Chọn ngôn ngữ & tiện ích -->
                    <div class="brik-editor-header">
                        <div class="d-flex align-items-center gap-2">
                            <label for="<%: ddlLanguage.ClientID %>" class="small fw-semibold text-muted mb-0">Ngôn ngữ:</label>
                            <asp:DropDownList ID="ddlLanguage" runat="server" CssClass="form-select form-select-sm" 
                                AutoPostBack="true" OnSelectedIndexChanged="ddlLanguage_SelectedIndexChanged" style="width: 140px;">
                                <asp:ListItem Value="csharp" Text="C# (.NET)" />
                                <asp:ListItem Value="python" Text="Python 3" />
                                <asp:ListItem Value="cpp" Text="C++ 17" />
                            </asp:DropDownList>
                        </div>
                        <div class="d-flex align-items-center gap-2">
                            <button type="button" id="btnResetCode" class="btn btn-sm btn-outline-secondary py-0 px-2" title="Khôi phục code mẫu ban đầu">
                                <i data-lucide="rotate-ccw" style="width:13px;height:13px;"></i> Khôi phục
                            </button>
                        </div>
                    </div>

                    <!-- Khung chứa CodeMirror Editor -->
                    <div class="brik-editor-container" id="editorHost"
                         data-brik-editor="true"
                         data-language="<%: ActiveLanguage %>"
                         data-target="<%: hfCurrentSource.ClientID %>">
                        
                        <%-- Source code legitimately contains "<" (e.g. #include <vector>): request validation is
                             disabled only for these two fields, never for the page. Values are always re-encoded on output. --%>
                        <asp:TextBox ID="txtInitialSource" runat="server" TextMode="MultiLine" CssClass="d-none" ValidateRequestMode="Disabled" />
                        <asp:HiddenField ID="hfCurrentSource" runat="server" ValidateRequestMode="Disabled" />
                    </div>

                    <!-- Bảng thông báo kết quả chạy thử / nộp bài (Console Output) -->
                    <% if (ShowRunResult) { %>
                        <div class="brik-output-console">
                            <div class="alert <%: AlertCssClass %> mb-0 py-2 px-3">
                                <%: RunResultText %>
                            </div>
                        </div>
                    <% } %>

                    <!-- Footer Editor: Nút Chạy thử & Nộp bài -->
                    <div class="brik-editor-footer">
                        <div class="small text-muted">
                            <span id="editorStatus">Sẵn sàng soạn thảo</span>
                        </div>
                        <div class="d-flex gap-2">
                            <asp:Button ID="btnRun" runat="server" Text="Chạy thử" CssClass="btn btn-sm btn-outline-secondary px-3" 
                                OnClick="btnRun_Click" />
                            <asp:Button ID="btnSubmit" runat="server" Text="Nộp bài" CssClass="btn btn-sm btn-primary px-3 fw-semibold" 
                                OnClick="btnSubmit_Click" />
                        </div>
                    </div>
                </div>
            </section>

        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <!-- CodeMirror 5 Scripts cục bộ -->
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/codemirror.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/clike/clike.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/python/python.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/editor.js") %>"></script>
</asp:Content>
