@echo off
setlocal
cd /d "%~dp0"
rem Reuse the compiler inputs prepared by Install.cmd.
if not exist build\Mono.Cecil.dll goto setup
if /i not "%~nx1"=="Miner Warfare.Modded.exe" goto setup
pushd build
"%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /r:Mono.Cecil.dll ..\Embed.cs || goto fail
Embed.exe "%~f1" MinerMods.dll MinerWarfare.Modded.exe || goto fail
echo Copy build\MinerWarfare.Modded.exe into the game folder.
echo Move any old MinerMods.dll out of that folder before launching.
popd
pause
exit /b 0
:setup
echo Run Install.cmd first, then drag Miner Warfare.Modded.exe onto BuildStandalone.cmd.
pause
exit /b 1
:fail
popd
pause
exit /b 1
