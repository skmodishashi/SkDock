@echo off
title Uninstall SKDock
set "OUT=%LOCALAPPDATA%\SKDock"
taskkill /im SKDock.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
if exist "%OUT%\SKDock.exe" start /wait "" "%OUT%\SKDock.exe" --restore all
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v SKDock /f >nul 2>&1
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\SKDock.lnk" >nul 2>&1
rmdir /s /q "%OUT%" 2>nul
rmdir /s /q "%APPDATA%\SKDock" 2>nul
echo SKDock is removed and your Windows taskbar is back.
pause
