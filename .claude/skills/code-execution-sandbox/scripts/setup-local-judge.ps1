<#
.SYNOPSIS
  One-time machine setup for the local (no Docker) BRIK judge. Run as Administrator.
.DESCRIPTION
  1. Creates the judge folder layout:  <JudgeRoot>\python, mingw, roslyn, slots\0..N-1
     and locks its ACL (inheritance off: Admins/SYSTEM/you = Full, runner = Read+Execute,
     runner = Modify only on slots\*). Without this, "Authenticated Users" could modify python.exe.
  2. Creates a low-privilege local account (default brik-runner), hidden from the logon screen.
  3. Adds a Deny ACE for the runner account on the project folder (source code, Web.config,
     ConnectionStrings.config) and on any extra folders you pass in -DenyPaths.
  4. Creates Windows Firewall rules (group "BRIK Judge") blocking inbound/outbound traffic
     for <JudgeRoot>\python\python.exe and every slots\N\main.exe.
  It does NOT download toolchains: copy them yourself (see SKILL.md, "Cai dat toolchain").
  Safe to re-run (idempotent). Use -WhatIf to preview.
  Refuses to run unless -ProjectRoot contains BRIK.slnx (an elevated shell starts in
  C:\Windows\System32, and a Deny ACE there would break every process the runner starts).
.EXAMPLE
  # In an elevated Windows PowerShell 5.1, at the repo root. Call the script with '&' in the
  # SAME session: 'powershell -File ... -RunnerPassword $pw' turns the SecureString into a string.
  Set-ExecutionPolicy -Scope Process Bypass -Force
  $pw = Read-Host -AsSecureString "Password for brik-runner"
  & .\.claude\skills\code-execution-sandbox\scripts\setup-local-judge.ps1 -ProjectRoot (Get-Location).Path -RunnerPassword $pw -WhatIf
  & .\.claude\skills\code-execution-sandbox\scripts\setup-local-judge.ps1 -ProjectRoot (Get-Location).Path -RunnerPassword $pw
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$JudgeRoot = "C:\brik-judge",
    [string]$ProjectRoot = (Get-Location).Path,
    [string]$RunnerUser = "brik-runner",
    [System.Security.SecureString]$RunnerPassword = $null,
    [int]$Slots = 4,
    [string[]]$DenyPaths = @()
)

$ErrorActionPreference = "Stop"
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Run this script from an elevated (Administrator) PowerShell." -ForegroundColor Red
    exit 1
}
$ProjectRoot = (Resolve-Path $ProjectRoot).Path.TrimEnd('\')
if (-not (Test-Path (Join-Path $ProjectRoot "BRIK.slnx"))) {
    Write-Host "ProjectRoot '$ProjectRoot' does not contain BRIK.slnx. cd to the repo root or pass -ProjectRoot." -ForegroundColor Red
    exit 1
}
$me = [Security.Principal.WindowsIdentity]::GetCurrent().Name

# --- 1. folders + ACL ---------------------------------------------------------------
$dirs = @("python", "mingw", "roslyn", "slots") | ForEach-Object { Join-Path $JudgeRoot $_ }
$dirs += 0..($Slots - 1) | ForEach-Object { Join-Path $JudgeRoot "slots\$_" }
foreach ($d in @($JudgeRoot) + $dirs) {
    if (-not (Test-Path $d) -and $PSCmdlet.ShouldProcess($d, "Create directory")) { New-Item -ItemType Directory -Force $d | Out-Null }
}

# --- 2. runner account ----------------------------------------------------------------
$user = Get-LocalUser -Name $RunnerUser -ErrorAction SilentlyContinue
if (-not $user) {
    if (-not $RunnerPassword) { Write-Host "Account $RunnerUser does not exist: pass -RunnerPassword to create it." -ForegroundColor Red; exit 1 }
    if ($PSCmdlet.ShouldProcess($RunnerUser, "Create local user")) {
        New-LocalUser -Name $RunnerUser -Password $RunnerPassword -PasswordNeverExpires -UserMayNotChangePassword `
                      -AccountNeverExpires -Description "BRIK judge: runs untrusted submissions" | Out-Null
        Add-LocalGroupMember -Group "Users" -Member $RunnerUser -ErrorAction SilentlyContinue
        $key = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon\SpecialAccounts\UserList"
        if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
        New-ItemProperty -Path $key -Name $RunnerUser -Value 0 -PropertyType DWord -Force | Out-Null
    }
} else {
    Write-Host "Account $RunnerUser already exists." -ForegroundColor Yellow
}

if ($PSCmdlet.ShouldProcess($JudgeRoot, "Lock down ACL")) {
    & icacls $JudgeRoot /inheritance:r /grant:r "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-18:(OI)(CI)F" "${me}:(OI)(CI)F" "${RunnerUser}:(OI)(CI)RX" | Out-Null
    foreach ($i in 0..($Slots - 1)) {
        & icacls (Join-Path $JudgeRoot "slots\$i") /grant "${RunnerUser}:(OI)(CI)M" | Out-Null
    }
}

# --- 3. deny access to the project and other sensitive folders ----------------------------
foreach ($p in @($ProjectRoot) + $DenyPaths) {
    if ((Test-Path $p) -and $PSCmdlet.ShouldProcess($p, "Deny read/write for $RunnerUser")) {
        & icacls $p /deny "${RunnerUser}:(OI)(CI)(R,W)" | Out-Null
    }
}

# --- 4. firewall ----------------------------------------------------------------------
$programs = @(Join-Path $JudgeRoot "python\python.exe")
$programs += 0..($Slots - 1) | ForEach-Object { Join-Path $JudgeRoot "slots\$_\main.exe" }
if ($PSCmdlet.ShouldProcess("group 'BRIK Judge'", "Recreate firewall rules")) {
    Get-NetFirewallRule -Group "BRIK Judge" -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    $n = 0
    foreach ($prog in $programs) {
        foreach ($dir in @("Outbound", "Inbound")) {
            New-NetFirewallRule -DisplayName "BRIK Judge block $dir #$n" -Group "BRIK Judge" -Direction $dir `
                                -Program $prog -Action Block -Profile Any | Out-Null
        }
        $n++
    }
}

Write-Host ""
Write-Host "Done. Next steps:" -ForegroundColor Green
Write-Host "  1. Copy toolchains: Python embeddable -> $JudgeRoot\python, MinGW-w64 -> $JudgeRoot\mingw, Roslyn csc -> $JudgeRoot\roslyn"
Write-Host "  2. Put the runner password in BRIK.JudgeWorker secrets (Judge:RunnerPassword), never in a committed file."
Write-Host "  3. Verify (same session, call with '&', not 'powershell -File'):"
Write-Host "     & .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser $RunnerUser -RunnerPassword `$pw"
