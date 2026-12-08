#!/bin/sh
# Linux / macOS builds (needs .NET 9 SDK). Builds and tests only: nothing is installed.
set -e
cd "$(dirname "$0")"
dotnet build unix/tests/UnixTests.csproj -c Release -nologo -v q -o build/unix-tests
dotnet build/unix-tests/UnixTests.dll
for r in linux-x64 linux-arm64 osx-x64 osx-arm64; do
  dotnet publish unix/HappKillSwitch.csproj -c Release -r "$r" -nologo -v q -o "build/$r"
done
python3 -I tools/pack.py
echo UNIX BUILD OK
