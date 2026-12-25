@echo off
setlocal
cd /d "%~dp0"
set "GAME=%~dp1"
if /i not "%~nx1"=="Miner Warfare.exe" (
  echo Drag your original Miner Warfare.exe onto Install.cmd.
  pause
  exit /b 1
)
set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist build mkdir build
pushd build
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.5/mono.cecil.0.11.5.nupkg' -OutFile cecil.zip; if ((Get-FileHash cecil.zip).Hash -ne '9cf1706f35b4f209c28da7417608bed7a307621b0f0179c52258af78bc4668d0') { throw 'Cecil checksum mismatch' }; Expand-Archive cecil.zip -DestinationPath cecil -Force" || goto fail
copy /y cecil\lib\net40\Mono.Cecil.dll . >nul || goto fail
"%CSC%" /nologo /target:library /out:MinerMods.dll ..\Host.cs || goto fail
"%CSC%" /nologo /r:MinerMods.dll /r:Mono.Cecil.dll ..\Patch.cs || goto fail
if not exist Mods mkdir Mods
"%CSC%" /nologo /target:library /r:MinerMods.dll /out:Mods\Example.dll ..\Example.cs || goto fail
"%CSC%" /nologo /r:MinerMods.dll ..\Test.cs || goto fail
Test.exe || goto fail
Patch.exe "%GAME%." || goto fail
copy /y MinerMods.dll "%GAME%MinerMods.dll" || goto fail
if not exist "%GAME%Mods" mkdir "%GAME%Mods"
if not exist "%GAME%Mods" goto fail
if not exist "%GAME%Mods\Example.dll" copy /y Mods\Example.dll "%GAME%Example.dll.disabled" || goto fail
echo Launch Miner Warfare.Modded.exe with Steam running. See README for the sample.
popd
pause
exit /b 0
:fail
echo Installation failed. Review the error above.
popd
pause
exit /b 1
