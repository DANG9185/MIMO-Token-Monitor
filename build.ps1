Write-Host "========================================" -ForegroundColor Cyan
Write-Host "MIMO Token Monitor Build Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check .NET SDK
$dotnetPath = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnetPath) {
    Write-Host "ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host ""
Write-Host "Please install .NET 10 SDK from:"
Write-Host "https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Yellow
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host "[1/3] Building release version..." -ForegroundColor Yellow
dotnet build "$PSScriptRoot\src\TokenMonitor\TokenMonitor.csproj" -c Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""
Write-Host "[2/3] Publishing single-file executable..." -ForegroundColor Yellow
dotnet publish "$PSScriptRoot\src\TokenMonitor\TokenMonitor.csproj" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
if ($LASTEXITCODE -ne 0) {
    Write-Host "Publish failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""
Write-Host "[3/3] Build complete!" -ForegroundColor Green
Write-Host ""
Write-Host "Output: src\TokenMonitor\bin\Release\net10.0-windows\win-x64\publish\TokenMonitor.exe" -ForegroundColor Cyan
Write-Host ""
Read-Host "Press Enter to exit"
