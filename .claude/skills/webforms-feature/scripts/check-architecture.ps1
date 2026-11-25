<#
.SYNOPSIS
  Verifies layering rules for the BRIK ASP.NET Web Forms solution.
.DESCRIPTION
  1. Project references must match the allowed dependency graph.
  2. Domain/Application source must not use web/data-access namespaces.
  3. Code-behind (.aspx.cs/.ascx.cs/.Master.cs/.ashx.cs) must not touch EF/ADO.NET directly.
  4. Markup must not use unencoded <%= %> (ClientID/ResolveUrl excepted)          [warning]
  5. Pages/controls must not declare mutable static fields                       [warning]
  6. Domain entities should not expose public setters                            [warning]
  7. Web project files on disk must be included in BRIK.csproj                   [warning]
  Exit code 0 = PASS, 1 = violations found.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1
#>
param(
    [string]$Root = (Get-Location).Path,
    [string]$Prefix = "BRIK",
    [string]$WebProject = "BRIK.csproj"
)

$ErrorActionPreference = "Stop"
$Root = (Resolve-Path $Root).Path.TrimEnd('\')
$violations = New-Object System.Collections.Generic.List[string]
$warnings = New-Object System.Collections.Generic.List[string]

function Get-Rel([string]$full) { return $full.Substring($Root.Length).TrimStart('\') }

# --- 1. Allowed project references ------------------------------------------
# Key "Web" = the classic Web Forms project at the solution root.
$allowed = @{
    "Domain"         = @()
    "Application"    = @("Domain")
    "Infrastructure" = @("Application", "Domain")
    "JudgeWorker"    = @("Application", "Infrastructure", "Domain")
    "Tests"          = @("Application", "Domain", "Infrastructure")
    "Web"            = @("Application", "Infrastructure", "Domain")
}

foreach ($layer in $allowed.Keys) {
    $csproj = if ($layer -eq "Web") { Join-Path $Root $WebProject } else { Join-Path $Root "$Prefix.$layer\$Prefix.$layer.csproj" }
    if (-not (Test-Path $csproj)) { $warnings.Add("[PROJ] Project not found (not created yet?): $(Split-Path $csproj -Leaf)"); continue }

    [xml]$xml = Get-Content $csproj -Raw
    # local-name() so it works for both SDK-style and classic (namespaced) csproj files
    $refs = @($xml.SelectNodes("//*[local-name()='ProjectReference']") | ForEach-Object { $_.GetAttribute("Include") })
    foreach ($ref in $refs) {
        $name = [System.IO.Path]::GetFileNameWithoutExtension($ref)
        $target = if ($name -eq $Prefix) { "Web" } else { $name -replace "^$([regex]::Escape($Prefix))\.", "" }
        if ($allowed[$layer] -notcontains $target) {
            $violations.Add("[REF] $(Split-Path $csproj -Leaf) must not reference $name")
        }
    }
}

# --- helpers ----------------------------------------------------------------
$excludeDirs = '\\(bin|obj|packages|\.vs|\.git|\.claude|node_modules|TestResults|docs)(\\|$)'

function Get-SourceFiles([string]$dir, [string[]]$patterns) {
    if (-not (Test-Path $dir)) { return @() }
    Get-ChildItem -Path $dir -Recurse -File -Include $patterns |
        Where-Object { $_.FullName -notmatch $excludeDirs }
}

# Web project files = everything under Root except the BRIK.* sub-project folders
function Get-WebFiles([string[]]$patterns) {
    Get-ChildItem -Path $Root -Recurse -File -Include $patterns |
        Where-Object {
            $rel = Get-Rel $_.FullName
            ($_.FullName -notmatch $excludeDirs) -and ($rel -notmatch "^$([regex]::Escape($Prefix))\.[^\\]+\\")
        }
}

function Test-Forbidden([string]$layer, [string[]]$regexes) {
    foreach ($file in Get-SourceFiles (Join-Path $Root "$Prefix.$layer") @("*.cs")) {
        $lineNo = 0
        foreach ($line in Get-Content $file.FullName) {
            $lineNo++
            foreach ($p in $regexes) {
                if ($line -match $p) {
                    $violations.Add("[USING] $(Get-Rel $file.FullName):$lineNo matches '$p' -> $($line.Trim())")
                }
            }
        }
    }
}

# --- 2. Forbidden namespaces in inner layers --------------------------------
$outer = @(
    '^\s*using\s+System\.Web\b',
    '^\s*using\s+System\.Data\.Entity\b',
    '^\s*using\s+System\.Data\.SqlClient\b',
    '^\s*using\s+Microsoft\.Data\.SqlClient\b',
    "^\s*using\s+$Prefix\.Infrastructure\b",
    '\bHttpContext\.Current\b'
)
Test-Forbidden "Domain" ($outer + @(
    "^\s*using\s+$Prefix\.Application\b",
    '^\s*using\s+System\.ComponentModel\.DataAnnotations',
    '\[(Key|Required|MaxLength|StringLength|Table|Column|ForeignKey|Index)\b'
))
Test-Forbidden "Application" ($outer + @('\bProcess\.Start\b', '\bnew\s+ProcessStartInfo\b'))

# --- 3. Code-behind must not touch the database directly --------------------
$dbPatterns = 'using\s+System\.Data\.Entity|using\s+System\.Data\.SqlClient|\bAppDbContext\b|\bDbContext\b|\bSqlConnection\b|\bSqlCommand\b|\bSqlDataSource\b|\bEntityDataSource\b'
foreach ($file in Get-WebFiles @("*.aspx.cs", "*.ascx.cs", "*.Master.cs", "*.ashx.cs", "*.ashx")) {
    $lineNo = 0
    foreach ($line in Get-Content $file.FullName) {
        $lineNo++
        if ($line -match $dbPatterns -and $line -notmatch '^\s*//') {
            $violations.Add("[UI-DB] $(Get-Rel $file.FullName):$lineNo data access in code-behind -> go through an Application service")
        }
    }
}
foreach ($file in Get-WebFiles @("*.aspx", "*.ascx", "*.Master")) {
    $content = Get-Content $file.FullName -Raw
    if ($content -match '<asp:(SqlDataSource|EntityDataSource|AccessDataSource)\b') {
        $violations.Add("[UI-DB] $(Get-Rel $file.FullName) uses a data-source control bound to the database")
    }
}

# --- 4. Unencoded output in markup (warning) --------------------------------
foreach ($file in Get-WebFiles @("*.aspx", "*.ascx", "*.Master")) {
    $lineNo = 0
    foreach ($line in Get-Content $file.FullName) {
        $lineNo++
        foreach ($m in [regex]::Matches($line, '<%=\s*(.*?)\s*%>')) {
            $expr = $m.Groups[1].Value
            if ($expr -notmatch '^[\w\.]+\.ClientID$|^(Page\.)?(ResolveUrl|ResolveClientUrl)\(') {
                $warnings.Add("[XSS] $(Get-Rel $file.FullName):$lineNo unencoded <%= $expr %> -> use <%: %> / <%#: %>")
            }
        }
        if ($line -match '<%#\s*(?!:)(?!\s*Bind\()(?!\s*Eval\(\s*"\w+"\s*,)(Item\.|Eval\()') {
            $warnings.Add("[XSS] $(Get-Rel $file.FullName):$lineNo unencoded data-binding <%# %> -> use <%#: %>")
        }
    }
}

# --- 5. Static mutable fields in pages/controls (warning) -------------------
foreach ($file in Get-WebFiles @("*.aspx.cs", "*.ascx.cs", "*.Master.cs")) {
    $lineNo = 0
    foreach ($line in Get-Content $file.FullName) {
        $lineNo++
        if ($line -match '^\s*(private|protected|public|internal)?\s*static\s+(?!readonly)(?!class)[\w<>\[\],\s]+\s+\w+\s*(=|;)' -and $line -notmatch '\bconst\b') {
            $warnings.Add("[STATIC] $(Get-Rel $file.FullName):$lineNo mutable static field in a page is shared by all users")
        }
    }
}

# --- 6. Public setters in Domain entities (warning) -------------------------
foreach ($file in Get-SourceFiles (Join-Path $Root "$Prefix.Domain\Entities") @("*.cs")) {
    $lineNo = 0
    foreach ($line in Get-Content $file.FullName) {
        $lineNo++
        if ($line -match 'public\s+[\w<>\[\]\?,\s]+\s+\w+\s*\{\s*get;\s*set;\s*\}') {
            $warnings.Add("[ENCAP] $(Get-Rel $file.FullName):$lineNo public setter -> private set + behavior method")
        }
    }
}

# --- 7. Files missing from the classic web csproj (warning) -----------------
$webCsproj = Join-Path $Root $WebProject
if (Test-Path $webCsproj) {
    [xml]$web = Get-Content $webCsproj -Raw
    $included = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($n in $web.SelectNodes("//*[local-name()='Compile' or local-name()='Content' or local-name()='None']")) {
        $inc = $n.GetAttribute("Include")
        if ($inc) { [void]$included.Add([System.Uri]::UnescapeDataString($inc)) }
    }
    foreach ($file in Get-WebFiles @("*.cs", "*.aspx", "*.ascx", "*.Master", "*.ashx", "*.asax", "*.css", "*.js")) {
        $rel = Get-Rel $file.FullName
        if (-not $included.Contains($rel)) {
            $warnings.Add("[CSPROJ] $rel is not included in $WebProject (it will not be built/published)")
        }
    }
}

# --- report -----------------------------------------------------------------
foreach ($w in $warnings) { Write-Host "WARN  $w" -ForegroundColor Yellow }
foreach ($v in $violations) { Write-Host "FAIL  $v" -ForegroundColor Red }

if ($violations.Count -eq 0) {
    Write-Host "Architecture check PASSED ($($warnings.Count) warning(s))." -ForegroundColor Green
    exit 0
}
Write-Host "Architecture check FAILED: $($violations.Count) violation(s)." -ForegroundColor Red
exit 1
