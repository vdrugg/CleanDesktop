@echo off
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo Error: .NET Framework 4.x csc.exe not found!
    pause
    exit /b 1
)

"%CSC%" /nologo /target:winexe /optimize+ /out:"%~dp0CleanDesktop.exe" ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    "%~dp0src\NativeMethods.cs" ^
    "%~dp0src\DesktopStore.cs" ^
    "%~dp0src\Triggers.cs" ^
    "%~dp0src\DrawerForm.cs" ^
    "%~dp0src\Program.cs"

if %ERRORLEVEL% EQU 0 (
    echo Build succeeded: %~dp0CleanDesktop.exe
) else (
    echo Build failed!
)
