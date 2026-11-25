<#
.SYNOPSIS
  Static security scan for the BRIK ASP.NET Web Forms solution (.NET Framework 4.7.2).
.DESCRIPTION
  Heuristic checks (findings are leads to verify, not proof):
   - Hard-coded secrets in .cs / .config
   - SQL built from strings (EF6 SqlQuery/ExecuteSqlCommand, SqlCommand)
   - Unencoded output: <%= %>, Response.Write, HtmlEncode="false", Literal PassThrough, Label.Text
   - Request validation / ViewState MAC / EventValidation disabled
   - Dangerous Process usage, weak hashing, insecure randomness
   - Web.config: customErrors, debug, forms/cookie flags, trace, version header, /Admin protection
   - Secret files not git-ignored; leftover template pages
   - Vulnerable NuGet packages (SDK-style projects via dotnet list package)
  Exit code: 0 = no High/Critical findings, 1 = High/Critical found.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1
  powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1 -SkipPackages
#>
param(
    [string]$Root = (Get-Location).Path,
    [switch]$SkipPackages
)

$Root = (Resolve-Path $Root).Path.TrimEnd('\')
$findings = New-Object System.Collections.Generic.List[object]

function Add-Finding([string]$severity, [string]$rule, [string]$file, [int]$line, [string]$text) {
    $rel = if ($file.StartsWith($Root)) { $file.Substring($Root.Length).TrimStart('\') } else { $file }
    $snippet = ($text -replace '\s+', ' ').Trim()
    if ($snippet.Length -gt 140) { $snippet = $snippet.Substring(0, 140) + "..." }
    $findings.Add([pscustomobject]@{ Severity = $severity; Rule = $rule; Location = "${rel}:$line"; Code = $snippet })
}

$excludeDirs = '\\(bin|obj|packages|\.vs|\.git|node_modules|\.claude|TestResults|Migrations)\\'
$files = Get-ChildItem -Path $Root -Recurse -File -Include *.cs, *.aspx, *.ascx, *.Master, *.ashx, *.asmx, *.config |
    Where-Object { $_.FullName -notmatch $excludeDirs -and $_.Name -notmatch '\.example\.config$' -and $_.Name -ne 'packages.config' }

$markup = '\.(aspx|ascx|Master)$'
$rules = @(
    # --- secrets
    @{ S = "High";   R = "Hard-coded password in connection string"; P = '(?i)(password|pwd)\s*=\s*[^;"''\s<>{][^;"'']{2,}'; F = '\.(config|cs)$' },
    @{ S = "High";   R = "Hard-coded secret in appSettings";     P = '(?i)<add\s+key="[^"]*(secret|password|apikey|token|machinekey)[^"]*"\s+value="[^"<]{6,}"'; F = '\.config$' },
    @{ S = "High";   R = "Hard-coded machineKey";                P = '(?i)<machineKey[^>]*(validationKey|decryptionKey)="[0-9A-F]{16,}'; F = '\.config$' },
    @{ S = "High";   R = "Hard-coded secret in code";            P = '(?i)(secret|apikey|signingkey|password)\s*=\s*"[^"]{8,}"'; F = '\.cs$' },
    # --- injection
    @{ S = "High";   R = "SQL built with interpolation/concat";  P = '(SqlQuery|ExecuteSqlCommand|ExecuteSqlCommandAsync)\s*(<[^>]+>)?\s*\(\s*(\$"|"[^"]*"\s*\+)|new\s+SqlCommand\s*\(\s*(\$"|"[^"]*"\s*\+)|CommandText\s*=\s*(\$"|"[^"]*"\s*\+)'; F = '\.cs$' },
    @{ S = "Medium"; R = "Raw SQL API (verify parameters)";      P = '\b(SqlQuery|ExecuteSqlCommand|ExecuteSqlCommandAsync)\s*(<[^>]+>)?\s*\(|new\s+SqlCommand\s*\('; F = '\.cs$' },
    @{ S = "Medium"; R = "SqlDataSource/EntityDataSource in markup"; P = '<asp:(SqlDataSource|EntityDataSource|AccessDataSource)\b'; F = $markup },
    # --- XSS / output encoding
    @{ S = "Medium"; R = "Response.Write (unencoded)";           P = '\bResponse\.Write\s*\('; F = '\.(cs|aspx|ascx|Master)$' },
    @{ S = "Medium"; R = "HtmlEncode disabled on BoundField";     P = '(?i)HtmlEncode\s*=\s*"false"'; F = $markup },
    @{ S = "Low";    R = "Literal PassThrough (verify sanitized)"; P = '(?i)Mode\s*=\s*"PassThrough"'; F = $markup },
    @{ S = "Low";    R = "Label.Text assignment (Label does not encode; verify)"; P = '\blbl\w*\.Text\s*=\s*(?!")'; F = '\.cs$' },
    @{ S = "Medium"; R = "Raw HTML assignment";                  P = '\.(InnerHtml|Text)\s*=\s*.*\b(Request\.(QueryString|Form|Params)|\.Value\b)'; F = '\.cs$' },
    # --- request validation / viewstate
    @{ S = "High";   R = "Request validation disabled for page/site"; P = '(?i)validateRequest\s*=\s*"false"'; F = '\.(aspx|ascx|Master|config)$' },
    @{ S = "Medium"; R = "Legacy request validation mode";        P = '(?i)requestValidationMode\s*=\s*"2\.0"'; F = '\.config$' },
    @{ S = "High";   R = "ViewState MAC disabled";               P = '(?i)enableViewStateMac\s*=\s*"false"'; F = '\.(aspx|ascx|Master|config)$' },
    @{ S = "Medium"; R = "Event validation disabled";            P = '(?i)enableEventValidation\s*=\s*"false"'; F = '\.(aspx|ascx|Master|config)$' },
    # --- process / crypto
    @{ S = "High";   R = "Shell execution via cmd/powershell";   P = '(?i)(FileName\s*=\s*"(cmd|cmd\.exe|bash|sh|powershell|pwsh)(\.exe)?")|Process\.Start\(\s*"(cmd|bash|sh|powershell)'; F = '\.cs$' },
    @{ S = "Medium"; R = "Process arguments built by concat (verify escaping & server-generated values)"; P = '\bArguments\s*=\s*[^;]*(\+|\$")'; F = '\.cs$' },
    @{ S = "Medium"; R = "Weak hash algorithm";                  P = '\b(MD5|SHA1)\.Create\(|new\s+(MD5|SHA1)(CryptoServiceProvider|Cng|Managed)\b|FormsAuthentication\.HashPasswordForStoringInConfigFile'; F = '\.cs$' },
    @{ S = "Medium"; R = "Insecure randomness for security value"; P = '(?i)new\s+Random\s*\(.*\).*(token|password|secret|salt)|(token|password|secret|salt).*new\s+Random\s*\('; F = '\.cs$' },
    @{ S = "Medium"; R = "Possible secret/PII in logs";          P = '(?i)(Trace\.\w+|Log\w*\.\w+|Debug\.Write\w*)\s*\(.*\b(password|cookie|ticket|sourcecode)\b'; F = '\.cs$' },
    @{ S = "Medium"; R = "Open redirect (verify ReturnUrl is local)"; P = 'Response\.Redirect\s*\(\s*Request\.(QueryString|Params|Form)'; F = '\.cs$' }
)

foreach ($f in $files) {
    $lines = @(Get-Content $f.FullName)
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        if ($line -match '^\s*(//|<!--)') { continue }
        foreach ($r in $rules) {
            if ($f.Name -match $r.F -and $line -match $r.P) {
                if ($r.R -like "Hard-coded*" -and $line -match '(?i)(changeme|&lt;|<[^>]*>\s*"|your[-_ ]|example|placeholder|\{\{)') { continue }
                Add-Finding $r.S $r.R $f.FullName ($i + 1) $line
            }
        }
        # unencoded <%= %> in markup (ClientID / ResolveUrl are fine)
        if ($f.Name -match $markup) {
            foreach ($m in [regex]::Matches($line, '<%=\s*(.*?)\s*%>')) {
                if ($m.Groups[1].Value -notmatch '^[\w\.]+\.ClientID$|^(Page\.)?(ResolveUrl|ResolveClientUrl)\(') {
                    Add-Finding "Medium" "Unencoded <%= %> (use <%: %>)" $f.FullName ($i + 1) $m.Value
                }
            }
        }
    }
}

# --- Web.config analysis ------------------------------------------------------
$webConfigPath = Join-Path $Root "Web.config"
if (Test-Path $webConfigPath) {
    [xml]$wc = Get-Content $webConfigPath -Raw
    $sw = $wc.configuration.'system.web'

    $ce = $wc.SelectSingleNode("/configuration/system.web/customErrors")
    if ($ce -eq $null) { Add-Finding "Medium" "customErrors not configured (default RemoteOnly, but no friendly error page)" $webConfigPath 0 "<customErrors> missing" }
    elseif ($ce.mode -eq "Off") { Add-Finding "Medium" "customErrors Off (stack traces visible remotely)" $webConfigPath 0 "customErrors mode=Off" }

    $comp = $wc.SelectSingleNode("/configuration/system.web/compilation")
    if ($comp -ne $null -and $comp.debug -eq "true") {
        $rel = Join-Path $Root "Web.Release.config"
        if (-not (Test-Path $rel) -or (Get-Content $rel -Raw) -notmatch 'RemoveAttributes\(debug\)') {
            Add-Finding "Medium" "compilation debug=true without Release transform" $webConfigPath 0 "debug=true"
        }
    }

    $auth = $wc.SelectSingleNode("/configuration/system.web/authentication")
    $forms = $wc.SelectSingleNode("/configuration/system.web/authentication/forms")
    $hasLoginPage = Test-Path (Join-Path $Root "Account\Login.aspx")
    if ($hasLoginPage -and ($auth -eq $null -or $auth.mode -ne "Forms")) {
        Add-Finding "Medium" "Login page exists but Forms authentication is not configured" $webConfigPath 0 "<authentication mode=Forms> missing"
    }
    if ($forms -ne $null) {
        if ($forms.requireSSL -ne "true") { Add-Finding "Medium" "Forms cookie without requireSSL" $webConfigPath 0 "forms requireSSL" }
        if ($forms.cookieless -and $forms.cookieless -ne "UseCookies") { Add-Finding "Medium" "Forms ticket may travel in URL (cookieless)" $webConfigPath 0 "cookieless=$($forms.cookieless)" }
        if ($forms.protection -and $forms.protection -ne "All") { Add-Finding "High" "Forms ticket protection is not All" $webConfigPath 0 "protection=$($forms.protection)" }
    }

    $hc = $wc.SelectSingleNode("/configuration/system.web/httpCookies")
    if ($hc -eq $null -or $hc.httpOnlyCookies -ne "true") { Add-Finding "Medium" "httpCookies httpOnlyCookies not true" $webConfigPath 0 "<httpCookies httpOnlyCookies=true>" }
    if ($hc -eq $null -or $hc.requireSSL -ne "true") { Add-Finding "Low" "httpCookies requireSSL not true" $webConfigPath 0 "<httpCookies requireSSL=true>" }

    $tr = $wc.SelectSingleNode("/configuration/system.web/trace")
    if ($tr -ne $null -and $tr.enabled -eq "true" -and $tr.localOnly -ne "true") { Add-Finding "Medium" "Trace.axd enabled remotely" $webConfigPath 0 "trace enabled" }

    $rt = $wc.SelectSingleNode("/configuration/system.web/httpRuntime")
    if ($rt -eq $null -or $rt.enableVersionHeader -ne "false") { Add-Finding "Low" "X-AspNet-Version header enabled" $webConfigPath 0 "httpRuntime enableVersionHeader" }

    $headers = $wc.SelectSingleNode("/configuration/system.webServer/httpProtocol/customHeaders")
    $headerText = if ($headers -ne $null) { $headers.OuterXml } else { "" }
    foreach ($h in @("X-Content-Type-Options", "X-Frame-Options", "Content-Security-Policy")) {
        if ($headerText -notmatch [regex]::Escape($h)) { Add-Finding "Low" "Missing security header $h" $webConfigPath 0 "customHeaders" }
    }

    if (Test-Path (Join-Path $Root "Admin")) {
        $adminLoc = $wc.SelectNodes("/configuration/location") | Where-Object { $_.path -match '^Admin(/|$)' }
        if (-not $adminLoc) { Add-Finding "High" "/Admin folder exists without <location path=""Admin""> authorization" $webConfigPath 0 "<location path=Admin> missing" }
    }

    # secret files referenced but not git-ignored
    $cs = $wc.SelectSingleNode("/configuration/connectionStrings")
    $secretFiles = @()
    if ($cs -ne $null -and $cs.configSource) { $secretFiles += $cs.configSource }
    $as = $wc.SelectSingleNode("/configuration/appSettings")
    if ($as -ne $null -and $as.file) { $secretFiles += $as.file }
    $gi = Join-Path $Root ".gitignore"
    $giText = if (Test-Path $gi) { Get-Content $gi -Raw } else { "" }
    foreach ($sf in $secretFiles) {
        if ($giText -notmatch [regex]::Escape([System.IO.Path]::GetFileName($sf))) {
            Add-Finding "Medium" "Secret config file '$sf' is not in .gitignore" $webConfigPath 0 $sf
        }
    }
}

# --- leftover template / test pages -------------------------------------------
Get-ChildItem -Path $Root -Recurse -File -Include WebForm*.aspx, Default2.aspx, Test*.aspx, Debug*.aspx |
    Where-Object { $_.FullName -notmatch $excludeDirs } |
    ForEach-Object { Add-Finding "Low" "Leftover template/test page" $_.FullName 0 $_.Name }

# --- vulnerable packages -------------------------------------------------------
if (-not $SkipPackages) {
    $sdkProjects = Get-ChildItem -Path $Root -Recurse -Filter *.csproj |
        Where-Object { $_.FullName -notmatch $excludeDirs -and (Get-Content $_.FullName -Raw) -match '<Project\s+Sdk=' }
    foreach ($p in $sdkProjects) {
        $out = & dotnet list $p.FullName package --vulnerable --include-transitive 2>&1 | Out-String
        foreach ($m in [regex]::Matches($out, '>\s+(\S+)\s+\S+\s+(\S+)\s+(Low|Moderate|High|Critical)')) {
            $sev = switch ($m.Groups[3].Value) { "Critical" { "Critical" } "High" { "High" } "Moderate" { "Medium" } default { "Low" } }
            Add-Finding $sev "Vulnerable NuGet package $($m.Groups[1].Value) $($m.Groups[2].Value)" $p.FullName 0 $m.Value
        }
    }
    if (Test-Path (Join-Path $Root "packages.config")) {
        Write-Host "Note: BRIK.csproj uses packages.config; 'dotnet list package --vulnerable' cannot check it. Review vulnerabilities in Visual Studio NuGet Package Manager (or migrate to PackageReference)." -ForegroundColor Yellow
    }
}

# --- report --------------------------------------------------------------------
$order = @{ Critical = 0; High = 1; Medium = 2; Low = 3 }
$sorted = @($findings | Sort-Object { $order[$_.Severity] }, Location)
if ($sorted.Count -eq 0) {
    Write-Host "No findings." -ForegroundColor Green
} else {
    $sorted | Format-Table -AutoSize -Wrap Severity, Rule, Location, Code | Out-String -Width 250 | Write-Host
}
$summary = $findings | Group-Object Severity | ForEach-Object { "$($_.Name)=$($_.Count)" }
Write-Host ("Summary: " + ($(if ($summary) { $summary -join ", " } else { "none" })))
Write-Host "Note: heuristic scan. Verify each finding manually before reporting it as a vulnerability."

if (($findings | Where-Object { $_.Severity -in @("Critical", "High") }).Count -gt 0) { exit 1 }
exit 0
