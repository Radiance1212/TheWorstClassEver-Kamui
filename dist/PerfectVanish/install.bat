@echo off
chcp 65001 >nul
echo ============================================
echo  PerfectVanish 完美虚化 - installer
echo ============================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
echo.
pause
