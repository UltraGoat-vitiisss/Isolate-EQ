@echo off
cd /d "%~dp0"
dotnet build IsolateEQ.sln -c Release
if errorlevel 1 pause
