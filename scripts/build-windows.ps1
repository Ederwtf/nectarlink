# SPDX-License-Identifier: GPL-3.0-or-later
# Additional permission: LICENSES/APP-STORE-EXCEPTION.md
<#
.SYNOPSIS
  Builds the Windows app on a PC that has none of the tools yet.

.DESCRIPTION
  1. Installs what's missing, with winget: the Visual Studio 2022 Build Tools
     (C++), Rust, CMake and Python 3.14.
  2. Downloads Qt the way CI does (.github/actions/install-qt): the same
     version, aqtinstall and its packages pinned, every file checked against
     Qt's own checksums. No Qt account is needed.
  3. Runs scripts\package.ps1, which builds the app and its installer.

  It can be run again: what's there already is left alone. For x64 PCs; for
  ARM64 see docs\technical\building-and-testing.md.

.EXAMPLE
  .\scripts\build-windows.ps1 -Quick
  .\scripts\build-windows.ps1 -Quick -StageOnly   # just the folder, no installer
  .\scripts\build-windows.ps1 -CheckOnly          # says what's missing, changes nothing
#>
param(
    [string]$QtDir = 'C:\Qt',
    # Both as in package.ps1.
    [switch]$Quick,
    [switch]$StageOnly,
    [switch]$CheckOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

function Step($name) { Write-Host "`n==> $name" -ForegroundColor Cyan }

# Runs a native command, showing its output; fails on a non-zero exit.
# (Windows PowerShell treats anything on stderr as an error otherwise.)
function Invoke-Native([string]$what, [scriptblock]$command) {
    $saved = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $command 2>&1 | ForEach-Object { Write-Host "$_" } }
    finally { $ErrorActionPreference = $saved }
    if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)" }
}

# What an installer just added to PATH, without a new terminal.
function Update-Path {
    $saved = 'Machine', 'User' | ForEach-Object { [Environment]::GetEnvironmentVariable('Path', $_) }
    $env:PATH = (@($env:PATH) + $saved | Where-Object { $_ }) -join ';'
}

function Test-Command([string]$name) { [bool](Get-Command $name -CommandType Application -ErrorAction SilentlyContinue) }

function Test-Cpp {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path $vswhere)) { return $false }
    [bool](& $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath)
}

# The Python the pinned packages' hashes are for, or nothing.
function Find-Python {
    if (-not (Test-Command 'py')) { return }
    $saved = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $found = & py -3.14 -c 'import sys; print(sys.executable)' 2>$null }
    finally { $ErrorActionPreference = $saved }
    if ($LASTEXITCODE -eq 0) { $found }
}

if ($env:PROCESSOR_ARCHITECTURE -ne 'AMD64') {
    throw "this script is for x64 Windows; see docs\technical\building-and-testing.md"
}

# Smart App Control blocks programs nobody signed, which everything built here is.
$policy = Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -ErrorAction SilentlyContinue
if ($policy -and $policy.VerifiedAndReputablePolicyState -eq 1) {
    Write-Warning 'Smart App Control is on. It can block the build and the app, as neither is signed.'
}

# ---- Tools ----
$tools = @(
    @{ Name = 'Visual Studio C++ build tools'; Id = 'Microsoft.VisualStudio.2022.BuildTools'; Test = { Test-Cpp }
       More = @('--override', '--passive --wait --norestart --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended')
       Hint = 'Open Visual Studio Installer and add "Desktop development with C++".' }
    @{ Name = 'Rust'; Id = 'Rustlang.Rustup'; Test = { Test-Command 'rustup' }; More = @(); Hint = 'Get it from https://rustup.rs.' }
    @{ Name = 'CMake'; Id = 'Kitware.CMake'; Test = { Test-Command 'cmake' }; More = @(); Hint = 'Get it from https://cmake.org/download and add it to PATH.' }
    @{ Name = 'Python 3.14'; Id = 'Python.Python.3.14'; Test = { [bool](Find-Python) }; More = @(); Hint = 'Get it from https://www.python.org/downloads, with the py launcher.' }
)
$qtVersion = (Select-String -Path .github\workflows\ci.yml -Pattern '^\s+QT_VERSION: "([^"]+)"' | Select-Object -First 1).Matches[0].Groups[1].Value
$qtRoot = Join-Path $QtDir "$qtVersion\msvc2022_64"
# Written last by the download below: without it, Qt is only partly there.
# One from Qt's own installer has its tool instead.
$qtDone = Join-Path $qtRoot '.nectarlink-complete'
function Test-Qt {
    (Test-Path (Join-Path $qtRoot 'bin\qmake.exe')) -and
        ((Test-Path $qtDone) -or (Test-Path (Join-Path $QtDir 'MaintenanceTool.exe')))
}

Update-Path
if ($CheckOnly) {
    foreach ($tool in $tools) { Write-Host ("{0,-32} {1}" -f $tool.Name, $(if (& $tool.Test) { 'ready' } else { 'missing' })) }
    Write-Host ("{0,-32} {1}" -f "Qt $qtVersion", $(if (Test-Qt) { 'ready' } else { 'missing' }))
    return
}
foreach ($tool in $tools) {
    if (& $tool.Test) { Write-Host "$($tool.Name): ready"; continue }
    Step "Install $($tool.Name)"
    if (-not (Test-Command 'winget')) { throw "winget isn't on this PC, so $($tool.Name) has to be installed by hand. $($tool.Hint)" }
    $more = $tool.More
    # Its exit code isn't the answer (a restart asked for, already installed): the test is.
    $saved = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    & winget install --id $tool.Id --exact --source winget --accept-package-agreements --accept-source-agreements @more
    $ErrorActionPreference = $saved
    Update-Path
    if (-not (& $tool.Test)) { throw "$($tool.Name) still isn't there. $($tool.Hint) Then run this again." }
}

Step 'Rust toolchain'
# The one rust-toolchain.toml pins.
Invoke-Native 'installing the Rust toolchain' { rustup toolchain install }

# ---- Qt ----
if (Test-Qt) {
    Write-Host "Qt ${qtVersion}: ready"
} else {
    Step "Download Qt $qtVersion"
    if (-not (Test-Command 'git')) { throw "git isn't on PATH" }
    $action = Join-Path $root '.github\actions\install-qt'
    $commit = (Select-String -Path (Join-Path $action 'action.yml') -Pattern 'AQT_COMMIT: ([0-9a-f]{40})').Matches[0].Groups[1].Value
    $python = Find-Python
    $work = Join-Path ([IO.Path]::GetTempPath()) "nectarlink-aqt-$PID"
    $source = Join-Path $work 'source'
    $packages = Join-Path $work 'packages'
    New-Item -ItemType Directory -Force $source | Out-Null
    $savedPythonPath = $env:PYTHONPATH
    try {
        Invoke-Native 'git init' { git init -q $source }
        Invoke-Native 'getting aqtinstall' { git -C $source fetch -q --depth 1 https://github.com/miurahr/aqtinstall.git $commit }
        Invoke-Native 'getting aqtinstall' { git -C $source checkout -q FETCH_HEAD }
        Invoke-Native "getting aqtinstall's packages" {
            & $python -m pip install --disable-pip-version-check --quiet --upgrade --target $packages --require-hashes --only-binary ':all:' --no-deps -r (Join-Path $action 'requirements.txt')
        }
        $env:PYTHONPATH = "$source;$packages"
        # aqtinstall writes its log in the current folder.
        Push-Location $work
        try {
            Invoke-Native 'downloading Qt (run this again to retry)' {
                & $python (Join-Path $root '.github\scripts\install_qt.py') install-qt windows desktop $qtVersion win64_msvc2022_64 --outputdir $QtDir
            }
        } finally { Pop-Location }
        if (-not (Test-Path (Join-Path $qtRoot 'bin\qmake.exe'))) { throw "Qt has no $qtRoot\bin\qmake.exe" }
        New-Item -ItemType File -Force $qtDone | Out-Null
    } finally {
        $env:PYTHONPATH = $savedPythonPath
        Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# ---- Build ----
if (-not $StageOnly) {
    Step 'NSIS'
    & (Join-Path $PSScriptRoot 'install-nsis.ps1')
}
$env:QMAKE = Join-Path $qtRoot 'bin\qmake.exe'
# aws-lc-sys assembles with NASM, or uses the objects it comes with when there's none.
$env:AWS_LC_SYS_PREBUILT_NASM = '1'
& (Join-Path $PSScriptRoot 'package.ps1') -QtRoot $qtRoot -Quick:$Quick -StageOnly:$StageOnly
