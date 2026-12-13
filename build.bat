@echo off
REM Gera o programa (pasta publish) e o instalador (pasta dist).
REM Requer: .NET 8 SDK e Inno Setup 6 (ISCC.exe) instalados neste computador.
setlocal
cd /d "%~dp0"

dotnet publish AtendimentoPortaria.csproj -c Release -r win-x64 --self-contained false ^
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
if errorlevel 1 goto erro

set ISCC="%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist %ISCC% set ISCC="%ProgramFiles%\Inno Setup 6\ISCC.exe"
%ISCC% installer.iss
if errorlevel 1 goto erro

echo.
echo Pronto: dist\Instalador_AtendimentoPortaria_v3.exe
exit /b 0

:erro
echo.
echo Falha na geracao. Verifique as mensagens acima.
exit /b 1
