@echo off
REM ---------------------------------------------------------------------------
REM  Break Reminder - one build entry point.
REM
REM    build              tests, EXE installer, MSIX
REM    build test         tests only
REM    build installer    EXE installer only
REM    build msix         Store package only
REM    build store        regenerate the Store screenshots and logo
REM    build clean        delete build output
REM
REM  Output lands in artifacts\. See BUILD.md for what each one is for.
REM ---------------------------------------------------------------------------
setlocal
cd /d "%~dp0"

set TARGET=%1
if "%TARGET%"=="" set TARGET=all

if /i "%TARGET%"=="clean" goto :clean
if /i "%TARGET%"=="test" goto :test
if /i "%TARGET%"=="installer" goto :installer
if /i "%TARGET%"=="msix" goto :msix
if /i "%TARGET%"=="store" goto :store
if /i "%TARGET%"=="all" goto :all
echo Unknown target "%TARGET%". Use: test, installer, msix, store, clean.
exit /b 1

:all
call :test || exit /b 1
call :installer || exit /b 1
call :msix || exit /b 1
echo.
echo Done. Artifacts:
echo   artifacts\installer\BreakReminderSetup.exe   direct download
echo   artifacts\msix\BreakReminder.msix            Microsoft Store
exit /b 0

:test
echo === Tests ===
dotnet test tests\BreakReminder.Tests\BreakReminder.Tests.csproj --nologo || exit /b 1
exit /b 0

:installer
echo === EXE installer ===
REM Signed with the self-signed certificate. Swap in a CA certificate before
REM distributing publicly; see Signing\README.md.
powershell -NoProfile -ExecutionPolicy Bypass -File "Packaging\Build-Installer.ps1" ^
    -SignCertificate "Signing\BreakReminder-CodeSigning.pfx" -SignPassword "BreakReminder" || exit /b 1
exit /b 0

:msix
echo === MSIX package ===
REM Left unsigned on purpose: Partner Center signs it during ingestion.
powershell -NoProfile -ExecutionPolicy Bypass -File "Packaging\package.ps1" || exit /b 1
exit /b 0

:store
echo === Store screenshots ===
set BREAKREMINDER_STORE_DIR=%~dp0Store\screenshots
dotnet test tests\BreakReminder.Tests\BreakReminder.Tests.csproj --nologo --filter GenerateStoreScreenshots || exit /b 1
echo Written to Store\screenshots
exit /b 0

:clean
echo === Clean ===
if exist artifacts rmdir /s /q artifacts
for /d /r %%d in (bin obj) do if exist "%%d" rmdir /s /q "%%d"
echo Removed artifacts, bin and obj.
exit /b 0
