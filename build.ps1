#!/usr/bin/env pwsh
# Build a single, self-contained Lockpick.exe (no .NET install needed on target).
# Requires the .NET 10 SDK. WebView2 runtime ships with Windows 11.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root
try {
    Write-Host 'Running tests...' -ForegroundColor Cyan
    dotnet test tests-cs/Lockpick.Tests.csproj -c Release --nologo

    Write-Host 'Publishing single-file exe...' -ForegroundColor Cyan
    dotnet publish app/Lockpick.csproj -c Release -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        --nologo

    $exe = Join-Path $root 'app/bin/Release/net10.0-windows/win-x64/publish/Lockpick.exe'
    if (Test-Path $exe) {
        $size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
        Write-Host ""
        Write-Host "  Built: $exe ($size MB)" -ForegroundColor Green
    } else {
        throw "Expected exe not found at $exe"
    }
}
finally {
    Pop-Location
}
