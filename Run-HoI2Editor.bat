@echo off
setlocal

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET 8 Desktop Runtime / SDK is not installed or not in PATH.
    echo Download it from: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

if exist "%~dp0HoI2Editor.dll" (
    dotnet "%~dp0HoI2Editor.dll"
) else if exist "%~dp0HoI2Editor\HoI2Editor.csproj" (
    dotnet run --project "%~dp0HoI2Editor\HoI2Editor.csproj" -c Release
) else (
    echo [ERROR] Could not find HoI2Editor.dll or HoI2Editor\HoI2Editor.csproj.
    pause
    exit /b 1
)
