@echo off
REM Build LedgrFlow installer on Windows
REM Requires NSIS installed (https://nsis.sourceforge.io/)

echo Building LedgrFlow installer...

REM Check if NSIS is installed
where makensis >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: NSIS not found in PATH
    echo Please install NSIS from https://nsis.sourceforge.io/
    pause
    exit /b 1
)

REM Build the installer
makensis installer.nsi

if %errorlevel% neq 0 (
    echo ERROR: Failed to build installer
    pause
    exit /b 1
)

echo.
echo ============================================
echo Installer created: LedgrFlow-Setup.exe
echo ============================================
pause
