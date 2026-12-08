@echo off
rem Builds HappKillSwitch.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
rem Then builds and runs the tests on fake data. Nothing here touches the network.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist build mkdir build
set REFS=/r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll

"%CSC%" /nologo /target:exe /out:build\IconGen.exe /r:System.Drawing.dll /r:System.Core.dll tools\IconGen.cs || exit /b 1
build\IconGen.exe build\app.ico unix\icon.png || exit /b 1

"%CSC%" /nologo /target:winexe /optimize+ /out:build\HappKillSwitch.exe /win32icon:build\app.ico /win32manifest:src\app.manifest ^
  /resource:src\apply.ps1,apply.ps1 %REFS% src\Core.cs src\Lang.cs src\LangText.cs src\LangInfo.cs src\Json.cs src\WinSystem.cs src\Ui.cs src\Program.cs || exit /b 1

copy /y build\HappKillSwitch.exe HappKillSwitch.exe >nul 2>&1 || echo NOTE: HappKillSwitch.exe is open - the new build is build\HappKillSwitch.exe

rem Tests: Core + Json only - the Windows layer is not compiled in.
"%CSC%" /nologo /target:exe /out:build\Tests.exe /r:System.Web.Extensions.dll src\Core.cs src\Lang.cs src\LangText.cs src\LangInfo.cs src\Json.cs tests\Tests.cs || exit /b 1
build\Tests.exe src\apply.ps1 || exit /b 1

if /i "%1"=="preview" (
  "%CSC%" /nologo /target:exe /main:PreviewMain /out:build\Preview.exe %REFS% src\Core.cs src\Lang.cs src\LangText.cs src\LangInfo.cs src\Json.cs src\Ui.cs tests\Tests.cs tests\Preview.cs || exit /b 1
  build\Preview.exe build\preview || exit /b 1
)
echo BUILD OK
