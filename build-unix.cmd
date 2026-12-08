@echo off
rem Linux / macOS builds (needs .NET 9 SDK). Builds and tests only: nothing is installed or run on this PC.
setlocal
cd /d "%~dp0"
dotnet build unix\tests\UnixTests.csproj -c Release -nologo -v q -o build\unix-tests || exit /b 1
build\unix-tests\UnixTests.exe || exit /b 1
for %%R in (linux-x64 linux-arm64 osx-x64 osx-arm64) do (
  dotnet publish unix\HappKillSwitch.csproj -c Release -r %%R -nologo -v q -o build\%%R || exit /b 1
)
python -I tools\pack.py || exit /b 1
echo UNIX BUILD OK
