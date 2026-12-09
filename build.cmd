@echo off
rem Build Autonomous Makro with the C# compiler built into Windows (no install needed).
rem Output: output\Makro.exe and output\SelfTest.exe
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist output mkdir output

rem The program: every .cs file under src\ (all folders)
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:output\Makro.exe /r:Microsoft.VisualBasic.dll /recurse:src\*.cs
if errorlevel 1 exit /b 1

rem The tests: the non-GUI parts only (SelfTest has its own Main)
"%CSC%" /nologo /codepage:65001 /target:exe /out:output\SelfTest.exe tests\SelfTest.cs src\Core\Steps.cs src\Core\MakFile.cs src\Playback\Player.cs src\Playback\InputSender.cs src\Playback\StepRunner.cs src\Recording\Recorder.cs
if errorlevel 1 exit /b 1
echo Build OK
