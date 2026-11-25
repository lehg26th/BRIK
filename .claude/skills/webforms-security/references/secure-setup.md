# Secure setup — Web Forms (tham chiếu, C# 7.3)

## 1. Web.config (không chứa secret)

Phần dưới cần **gộp** vào `Web.config` hiện có, giữ nguyên `system.codedom` và các `bindingRedirect`.
```xml
<configuration>
  <connectionStrings configSource="ConnectionStrings.config" />
  <appSettings file="AppSettings.secrets.config">
    <add key="Judge:MaxSourceKb" value="64" />
  </appSettings>

  <system.web>
    <compilation debug="true" targetFramework="4.7.2" />
    <httpRuntime targetFramework="4.7.2" enableVersionHeader="false"
                 maxRequestLength="1024" requestValidationMode="4.5" />
    <authentication mode="Forms">
      <forms loginUrl="~/Account/Login.aspx" defaultUrl="~/" name=".BRIKAUTH" timeout="30"
             slidingExpiration="true" requireSSL="true" cookieless="UseCookies"
             protection="All" cookieSameSite="Lax" />
    </authentication>
    <authorization><allow users="*" /></authorization>
    <httpCookies httpOnlyCookies="true" requireSSL="true" sameSite="Lax" />
    <sessionState mode="InProc" cookieless="UseCookies" timeout="20" cookieSameSite="Lax" />
    <customErrors mode="RemoteOnly" defaultRedirect="~/Error.aspx" redirectMode="ResponseRewrite">
      <error statusCode="404" redirect="~/NotFound.aspx" />
    </customErrors>
    <pages controlRenderingCompatibilityVersion="4.0"
           enableEventValidation="true" viewStateEncryptionMode="Auto" validateRequest="true" />
    <trace enabled="false" localOnly="true" />
  </system.web>

  <location path="Admin">
    <system.web><authorization><allow roles="Admin" /><deny users="*" /></authorization></system.web>
  </location>
  <location path="Submissions">
    <system.web><authorization><deny users="?" /></authorization></system.web>
  </location>
  <location path="Account/Profile.aspx">
    <system.web><authorization><deny users="?" /></authorization></system.web>
  </location>

  <system.webServer>
    <security>
      <requestFiltering removeServerHeader="true">
        <requestLimits maxAllowedContentLength="1048576" />
        <hiddenSegments>
          <add segment="ConnectionStrings.config" />
          <add segment="AppSettings.secrets.config" />
        </hiddenSegments>
      </requestFiltering>
    </security>
    <httpProtocol>
      <customHeaders>
        <remove name="X-Powered-By" />
        <add name="X-Content-Type-Options" value="nosniff" />
        <add name="X-Frame-Options" value="DENY" />
        <add name="Referrer-Policy" value="no-referrer" />
        <add name="Strict-Transport-Security" value="max-age=31536000" />
        <add name="Content-Security-Policy"
             value="default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'" />
      </customHeaders>
    </httpProtocol>
    <httpErrors errorMode="DetailedLocalOnly" existingResponse="Auto">
      <remove statusCode="404" />
      <error statusCode="404" path="/NotFound.aspx" responseMode="ExecuteURL" />
    </httpErrors>
  </system.webServer>
</configuration>
```
- `removeServerHeader` cần IIS 10+. Trên IIS Express cũ, bỏ thuộc tính này.
- `'unsafe-inline'` cần thiết vì WebForms/UpdatePanel sinh inline script. Ghi rõ đánh đổi này trong báo cáo.
- File `.config` vốn đã bị IIS chặn tải về. `hiddenSegments` là lớp phòng thủ thêm.

`ConnectionStrings.example.config` (commit được):
```xml
<connectionStrings>
  <add name="Default" providerName="System.Data.SqlClient"
       connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK;Integrated Security=True;MultipleActiveResultSets=True" />
</connectionStrings>
```
`AppSettings.secrets.example.config`:
```xml
<appSettings>
  <add key="Seed:AdminPassword" value="&lt;đặt-mật-khẩu-mạnh&gt;" />
</appSettings>
```
`.gitignore` thêm:
```
ConnectionStrings.config
AppSettings.secrets.config
```

## 2. Principal tùy biến + Forms Auth session

```csharp
// BRIK/Security/BrikPrincipal.cs
public sealed class BrikPrincipal : GenericPrincipal
{
    public BrikPrincipal(IIdentity identity, int userId, string[] roles) : base(identity, roles) { UserId = userId; }
    public int UserId { get; private set; }
}

// BRIK/Security/FormsAuthSession.cs
public static class FormsAuthSession
{
    public static void SignIn(HttpContext ctx, AuthenticatedUserDto user, bool remember)
    {
        // chống session fixation: bỏ session cũ trước khi cấp ticket
        ctx.Session.Abandon();
        ctx.Response.Cookies.Add(new HttpCookie("ASP.NET_SessionId", "") { Expires = DateTime.UtcNow.AddDays(-1) });

        var now = DateTime.Now;
        var expires = remember ? now.AddDays(14) : now.Add(FormsAuthentication.Timeout);
        var userData = user.Id.ToString(CultureInfo.InvariantCulture) + "|" + user.Role;
        var ticket = new FormsAuthenticationTicket(2, user.UserName, now, expires, remember, userData,
                                                   FormsAuthentication.FormsCookiePath);
        var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
        {
            HttpOnly = true, Secure = FormsAuthentication.RequireSSL, SameSite = SameSiteMode.Lax,
            Path = FormsAuthentication.FormsCookiePath
        };
        if (remember) cookie.Expires = expires;
        ctx.Response.Cookies.Add(cookie);
    }

    public static void SignOut(HttpContext ctx)
    {
        FormsAuthentication.SignOut();
        ctx.Session.Abandon();
    }

    // gọi trong Global.Application_PostAuthenticateRequest
    public static void RestorePrincipal(HttpContext ctx)
    {
        var identity = ctx.User != null ? ctx.User.Identity as FormsIdentity : null;
        if (identity == null || !identity.IsAuthenticated) return;

        var parts = (identity.Ticket.UserData ?? "").Split('|');
        int userId;
        if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out userId))
        {
            FormsAuthentication.SignOut();   // ticket cũ/không hợp lệ
            return;
        }
        ctx.User = new BrikPrincipal(identity, userId, new[] { parts[1] });
    }

    // Chống open redirect
    public static string SafeReturnUrl(string returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl)) return "~/";
        if (returnUrl.StartsWith("/", StringComparison.Ordinal) && !returnUrl.StartsWith("//", StringComparison.Ordinal)
            && !returnUrl.StartsWith("/\\", StringComparison.Ordinal)) return returnUrl;
        return "~/";
    }
}
```
Trong `Login.aspx.cs`: gọi `_accounts.LoginAsync(userName, password, ct)`. Thành công thì `FormsAuthSession.SignIn(...)` rồi `RedirectSafe(FormsAuthSession.SafeReturnUrl(Request.QueryString["ReturnUrl"]))`. Thất bại thì hiện một thông báo chung.

## 3. PBKDF2 password hasher (Application interface, Infrastructure hiện thực)

```csharp
public interface IPasswordHasher { string Hash(string password); bool Verify(string password, string stored); }

internal sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16, KeySize = 32, Iterations = 120000;

    public string Hash(string password)
    {
        var salt = new byte[SaltSize];
        using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(salt);
        using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
        {
            var key = kdf.GetBytes(KeySize);
            return string.Join(".", "v1", Iterations.ToString(CultureInfo.InvariantCulture),
                               Convert.ToBase64String(salt), Convert.ToBase64String(key));
        }
    }

    public bool Verify(string password, string stored)
    {
        var parts = (stored ?? "").Split('.');
        int iterations;
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out iterations)) return false;
        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        using (var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
        {
            return FixedTimeEquals(kdf.GetBytes(expected.Length), expected);
        }
    }

    private static bool FixedTimeEquals(byte[] a, byte[] b)   // .NET Framework chưa có CryptographicOperations
    {
        if (a.Length != b.Length) return false;
        var diff = 0;
        for (var i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
```

## 4. Anti-XSRF trong Site.Master (theo template Web Forms của Visual Studio)

```csharp
public partial class SiteMaster : MasterPage
{
    private const string AntiXsrfTokenKey = "__AntiXsrfToken";
    private const string AntiXsrfUserNameKey = "__AntiXsrfUserName";
    private string _antiXsrfTokenValue;

    protected void Page_Init(object sender, EventArgs e)
    {
        var requestCookie = Request.Cookies[AntiXsrfTokenKey];
        Guid requestCookieGuidValue;
        if (requestCookie != null && Guid.TryParse(requestCookie.Value, out requestCookieGuidValue))
        {
            _antiXsrfTokenValue = requestCookie.Value;
            Page.ViewStateUserKey = _antiXsrfTokenValue;
        }
        else
        {
            _antiXsrfTokenValue = Guid.NewGuid().ToString("N");
            Page.ViewStateUserKey = _antiXsrfTokenValue;
            Response.Cookies.Set(new HttpCookie(AntiXsrfTokenKey, _antiXsrfTokenValue)
            {
                HttpOnly = true, Secure = FormsAuthentication.RequireSSL && Request.IsSecureConnection, SameSite = SameSiteMode.Lax
            });
        }
        Page.PreLoad += Master_Page_PreLoad;
    }

    protected void Master_Page_PreLoad(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            ViewState[AntiXsrfTokenKey] = Page.ViewStateUserKey;
            ViewState[AntiXsrfUserNameKey] = Context.User.Identity.Name ?? string.Empty;
        }
        else if ((string)ViewState[AntiXsrfTokenKey] != _antiXsrfTokenValue
              || (string)ViewState[AntiXsrfUserNameKey] != (Context.User.Identity.Name ?? string.Empty))
        {
            throw new InvalidOperationException("Validation of Anti-XSRF token failed.");
        }
    }

    public void ShowAlert(string message, string kind)
    {
        phAlert.Visible = true;
        litAlert.Text = message;            // litAlert: <asp:Literal Mode="Encode">
        phAlert.Attributes["class"] = "alert alert-" + (kind == "success" ? "success" : "danger");
    }
}
```
Trang **không** dùng `Site.Master` (ví dụ trang trơn) thì phải tự đặt `ViewStateUserKey`.

## 5. Rate limit đăng nhập (in-memory theo IP + khóa theo tài khoản trong DB)

```csharp
public interface IRateLimiter { bool TryAcquire(string key, int limit, TimeSpan window); }

internal sealed class MemoryRateLimiter : IRateLimiter   // Infrastructure, System.Runtime.Caching
{
    private readonly MemoryCache _cache = MemoryCache.Default;
    private readonly object _lock = new object();

    public bool TryAcquire(string key, int limit, TimeSpan window)
    {
        lock (_lock)
        {
            var counter = _cache.Get(key) as int[];
            if (counter == null)
            {
                _cache.Set(key, new[] { 1 }, DateTimeOffset.UtcNow.Add(window));
                return true;
            }
            if (counter[0] >= limit) return false;
            counter[0]++;
            return true;
        }
    }
}
// AccountService.LoginAsync: if (!_limiter.TryAcquire("login:" + ip, 20, TimeSpan.FromMinutes(1))) → TooManyRequests
// User.RegisterFailedLogin(now): ≥ 5 lần trong 15 phút → LockedUntil = now + 15 phút (luật nằm trong Domain)
```
IP lấy ở web (`Request.UserHostAddress`) rồi truyền vào service dưới dạng tham số. Không tin header `X-Forwarded-For` nếu không có reverse proxy đáng tin.
Giới hạn in-memory sẽ mất khi app pool recycle, và không chia sẻ được giữa nhiều server. Ghi rõ hạn chế này trong báo cáo.

## 6. Render Markdown an toàn

```csharp
// Infrastructure (package Markdig + HtmlSanitizer, cả hai hỗ trợ netstandard2.0)
internal sealed class SafeMarkdownRenderer : IMarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().UseAdvancedExtensions().Build();
    private readonly HtmlSanitizer _sanitizer = new HtmlSanitizer();   // mặc định chặn script, on*, javascript:

    public string ToHtml(string markdown)
    {
        var html = Markdown.ToHtml(markdown ?? string.Empty, Pipeline);
        return _sanitizer.Sanitize(html);
    }
}
```
Khi hiển thị: `<asp:Literal ID="litDescription" runat="server" Mode="PassThrough" />`. Đây là chỗ **duy nhất** được dùng PassThrough, và chỉ với HTML đã sanitize. Thêm comment giải thích ngay tại chỗ.

## 7. Trang lỗi không lộ thông tin

`Error.aspx`: chỉ hiện "Đã có lỗi xảy ra" kèm mã tham chiếu (ví dụ Guid đã ghi vào log), không hiện `ex.Message`. Trong code-behind đặt `Response.StatusCode = 500; Response.TrySkipIisCustomErrors = true;`.
`NotFound.aspx`: `Response.StatusCode = 404;`.

## 8. Editor code (chứa `<`, `>`) mà không tắt request validation cho cả trang

```aspx
<asp:HiddenField ID="hfSource" runat="server" ValidateRequestMode="Disabled" />
<textarea id="editor" class="d-none"></textarea>
<script>
  // CodeMirror.fromTextArea(...) ; trước khi submit: document.getElementById('hfSource').value = cm.getValue();
</script>
```
Khi hiển thị lại code luôn dùng `Literal Mode="Encode"` / `<%: %>`. Server giới hạn độ dài ở service (64KB).
