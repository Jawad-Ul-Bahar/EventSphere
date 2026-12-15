@echo off
setlocal
cd /d "%~dp0"
title EventSphere

echo ============================================
echo  EventSphere - College Event Management
echo  Jawad Ul Bahar ^| Full-Stack AI Developer
echo ============================================
echo.

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET SDK was not found on this computer.
    echo Install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0
    echo then double-click run.bat again.
    pause
    exit /b 1
)

for /f "tokens=*" %%v in ('dotnet --version') do set DOTNET_VERSION=%%v
echo Using .NET SDK %DOTNET_VERSION%
echo.
echo First run downloads NuGet packages (internet required, one time).
echo The local SQLite database (eventsphere.db) and demo data are
echo created automatically. No SQL Server installation is needed.
echo.
echo Open http://localhost:5081 in your browser.
echo Press Ctrl+C in this window to stop EventSphere.
echo.

set ASPNETCORE_ENVIRONMENT=Development
set ASPNETCORE_URLS=http://localhost:5081
dotnet run --project collage.csproj

echo.
echo EventSphere has stopped.
pause
