@echo off
rem build.bat <the app's zip of a release>: makes mirrorsea-studio-setup.exe beside this file. Nothing has to be installed: every Windows 10 and 11 has this compiler.
setlocal & cd /d "%~dp0"
if "%~1"=="" echo Drop the app's zip (mirrorsea-studio-^<version^>-win64.zip) on this file. & pause & exit /b 1
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 /win32icon:setup.ico /win32manifest:setup.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.IO.Compression.dll /resource:side.jpg,side.jpg /resource:logo.png,logo.png
%CSC% /out:remove.exe Setup.cs Texts.cs || (pause & exit /b 1)
%CSC% /resource:"%~1",app.zip /resource:remove.exe,remove.exe /out:mirrorsea-studio-setup.exe Setup.cs Texts.cs || (pause & exit /b 1)
del remove.exe & echo mirrorsea-studio-setup.exe is ready.
