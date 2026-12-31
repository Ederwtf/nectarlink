<#
.SYNOPSIS
  Compila Bisel en Windows.

.DESCRIPTION
  Instala el SDK de .NET 10 con winget si falta, y deja el programa en notch\dist\Bisel, listo para abrir: no necesita nada más instalado.

.EXAMPLE
  .\build.ps1          # compila
  .\build.ps1 -Check   # compila y ejecuta las pruebas, también las que solo Windows puede hacer
  .\build.ps1 -Run     # compila y abre Bisel
#>
param([switch]$Check, [switch]$Run)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Find-Sdk {
    foreach ($exe in 'dotnet', (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe')) {
        if ((Get-Command $exe -ErrorAction SilentlyContinue) -and ((& $exe --list-sdks) -match '^10\.')) { return $exe }
    }
}

$dotnet = Find-Sdk
if (-not $dotnet) {
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { throw 'Falta el SDK de .NET 10. Está en https://dotnet.microsoft.com/download' }
    Write-Host 'Instalando el SDK de .NET 10...'
    winget install --id Microsoft.DotNet.SDK.10 --exact --accept-source-agreements --accept-package-agreements
    $dotnet = Find-Sdk
    if (-not $dotnet) { throw 'El SDK de .NET 10 no quedó instalado.' }
}

# Un programa abierto no se puede reemplazar. Solo cuenta el de esta carpeta.
$target = Join-Path $PSScriptRoot 'dist\Bisel'
$open = Get-Process Bisel -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($target, 'OrdinalIgnoreCase') }
if ($open) { throw 'Bisel está abierto. Ciérralo desde Ajustes, Acerca de, Salir, y vuelve a intentarlo.' }

& $dotnet publish src\Bisel\Bisel.csproj -c Release -r win-x64 --self-contained true -o $target
if ($LASTEXITCODE) { throw "La compilación falló ($LASTEXITCODE)" }
Copy-Item LICENSE, NOTICE.md $target
Copy-Item licenses $target -Recurse -Force
Write-Host "`nListo: $target\Bisel.exe" -ForegroundColor Green

if ($Check) {
    & $dotnet run --project tests\Bisel.Tests -c Release
    if ($LASTEXITCODE) { throw "$LASTEXITCODE pruebas fallaron" }
}
if ($Run) { Start-Process (Join-Path $target 'Bisel.exe') }
