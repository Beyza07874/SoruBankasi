@echo off
rem Eski / yanlis yere kopyalanmis dosyalari _eski_dosyalar klasorune tasir (silmez).
rem Visual Studio kapaliyken calistirin.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0temizle.ps1"
pause
