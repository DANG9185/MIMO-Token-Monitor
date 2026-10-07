@echo off
echo ========================================
echo MIMO Token Monitor Build Script
echo ========================================
echo.

REM Check .NET SDK
where dotnet >nul 2>nul
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: .NET SDK not found!
    echo.
    echo Please install .NET 10 SDK from:
    echo https://dotnet.microsoft.com/download/dotnet/10.0
    echo.
    pause
    exit /b 1
)

echo [1/3] Building release version...
dotnet build "%~dp0src\TokenMonitor\TokenMonitor.csproj" -c Release
if %ERRORLEVEL% NEQ 0 (
    echo Build failed!
    pause
    exit /b 1
)

echo.
echo [2/3] Publishing single-file executable...
dotnet publish "%~dp0src\TokenMonitor\TokenMonitor.csproj" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
if %ERRORLEVEL% NEQ 0 (
    echo Publish failed!
    pause
    exit /b 1
)

echo.
echo [3/3] Build complete!
echo.
echo Output: src\TokenMonitor\bin\Release\net10.0-windows\win-x64\publish\TokenMonitor.exe
echo.
pause
