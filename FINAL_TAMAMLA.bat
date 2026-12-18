@echo off
rem 15. hafta final: derleme, testler + kapsam, test raporu, git commit, v1.0.0 etiketi, push. Sonuc: final_sonucu.txt
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0final_tamamla.ps1"
pause
