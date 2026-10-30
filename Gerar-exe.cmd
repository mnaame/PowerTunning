@echo off
rem ===========================================================================
rem  Gera o PowerTuning.exe (um arquivo só, com o .NET dentro) e cria o atalho
rem  "Power Tuning" na área de trabalho. Dê dois cliques sempre que quiser o .exe
rem  atualizado com as últimas mudanças do código.
rem ===========================================================================
chcp 65001 >nul
cd /d "%~dp0"

echo Gerando o PowerTuning.exe (leva cerca de 1 minuto)...
if exist publish rmdir /s /q publish
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
if errorlevel 1 (
    echo.
    echo ERRO: nao foi possivel gerar o .exe. Veja as mensagens acima.
    pause
    exit /b 1
)

rem Atalho na área de trabalho (a pasta Desktop pode estar no OneDrive: o PowerShell descobre a certa)
powershell -NoProfile -Command "$atalho = (New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Desktop') + '\Power Tuning.lnk'); $atalho.TargetPath = '%~dp0publish\PowerTuning.exe'; $atalho.WorkingDirectory = '%~dp0publish'; $atalho.Description = 'Power Tuning - otimizacao e atendimento'; $atalho.Save()"

echo.
echo Pronto!
echo   .exe:   %~dp0publish\PowerTuning.exe
echo   Atalho: "Power Tuning" na area de trabalho
echo.
echo Para levar ao cliente, copie so o PowerTuning.exe para o pendrive.
pause
