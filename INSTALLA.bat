@echo off
chcp 65001 >nul 2>&1
echo.
echo   ================================================================
echo     Revit MCP Plugin - Installer
echo   ================================================================
echo.
echo   Installing...
echo.
powershell -ExecutionPolicy Bypass -File "%~dp0scripts\install.ps1" -RevitVersion REVIT_YEAR -SkipNodeCheck -LocalZip "%~dp0."
echo.
echo   Press any key to close.
pause >nul
