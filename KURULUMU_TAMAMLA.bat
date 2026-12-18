@echo off
rem Projeyi hazirlar: temizlik, veritabani migration, derleme, testler. Sonuc: kurulum_sonucu.txt
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0kurulum_tamamla.ps1"
pause
