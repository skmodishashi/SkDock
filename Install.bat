@echo off
setlocal
title Install SKDock
cd /d "%~dp0"
if not exist "SKDock.cs" (
  echo Please extract the whole zip first: right-click it and choose "Extract All".
  echo Then run Install.bat from the extracted folder.
  pause & exit /b 1
)
set "OUT=%LOCALAPPDATA%\SKDock"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
taskkill /im SKDock.exe /f >nul 2>&1
taskkill /im Kaanch.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
if not exist "%OUT%" mkdir "%OUT%"
echo Building SKDock from its source code...
del "%OUT%\SKDock.exe" >nul 2>&1
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:icon.ico /win32manifest:SKDock.manifest /out:"%OUT%\SKDock.exe" /r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Management.dll SKDock.cs > "%OUT%\build.log" 2>&1
if not exist "%OUT%\SKDock.exe" (
  echo Building did not work on this PC, so the ready-made copy will be used.
  echo The reason is saved in %OUT%\build.log
  copy /y "prebuilt\SKDock.exe" "%OUT%\SKDock.exe" >nul
)
if not exist "%OUT%\SKDock.exe" ( echo Install failed. & pause & exit /b 1 )
rem Remove the older version, which was called Kaanch
if exist "%LOCALAPPDATA%\Kaanch\Kaanch.exe" rmdir /s /q "%LOCALAPPDATA%\Kaanch" 2>nul
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Kaanch.lnk" >nul 2>&1
powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Programs')+'\SKDock.lnk');$s.TargetPath=$env:LOCALAPPDATA+'\SKDock\SKDock.exe';$s.Save()"
start "" "%OUT%\SKDock.exe"
echo.
echo Done. The dock is at the bottom of your screen and the notch is at the top.
echo Right-click the dock for settings.
pause
