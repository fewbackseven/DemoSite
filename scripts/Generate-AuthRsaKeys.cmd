@echo off
dotnet run --project "%~dp0..\tools\AuthKeyGen\AuthKeyGen.csproj" -- 3072 "%~dp0..\secrets"
exit /b %ERRORLEVEL%
