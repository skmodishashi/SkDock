@echo off
taskkill /im SKDock.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
start /wait "" "%LOCALAPPDATA%\SKDock\SKDock.exe" --restore
