@echo off
rem Build Autonomous Makro with the C# compiler built into Windows (no install needed).
rem Output: output\Makro.exe  (and output\SelfTest.exe once tests\SelfTest.cs exists)
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist output mkdir output

"%CSC%" /nologo /target:winexe /optimize+ /out:output\Makro.exe src\*.cs
if errorlevel 1 exit /b 1

if exist tests\SelfTest.cs (
  rem SelfTest uses every src file except Program.cs (it has its own Main)
  "%CSC%" /nologo /target:exe /out:output\SelfTest.exe tests\SelfTest.cs src\Steps.cs src\MakFile.cs src\Player.cs
  if errorlevel 1 exit /b 1
)
echo Build OK
