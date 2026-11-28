@echo off
setlocal
cd /d "%~dp0"

title Crasher Editor V1.5 - Build

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
  echo.
  echo ERROR: Windows .NET Framework C# compiler was not found.
  echo Enable/install .NET Framework 4.x, then run this file again.
  echo.
  if defined CI exit /b 1
  pause
  exit /b 1
)

echo.
echo Building Crasher Editor V1.5...
if not exist "%~dp0assets\CrasherEditor.ico" (
  echo Generating icon resource...
  py -3 "%~dp0tools\build_icon.py"
  if errorlevel 1 python "%~dp0tools\build_icon.py"
)
if not exist "%~dp0assets\CrasherEditor.ico" exit /b 1
echo.

"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /debug- ^
  /win32icon:"%~dp0assets\CrasherEditor.ico" ^
  /out:"%~dp0Crasher Editor V1.5.exe" ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  "%~dp0src\CCSaveCrypto.Part01.cs" ^
  "%~dp0src\CCSaveCrypto.Part02.cs" ^
  "%~dp0src\Support.cs" ^
  "%~dp0src\MainForm.Part01.cs" ^
  "%~dp0src\MainForm.Part02.cs" ^
  "%~dp0src\MainForm.Part03.cs" ^
  "%~dp0src\MainForm.Part04.cs" ^
  "%~dp0src\MainForm.Part05.cs" ^
  "%~dp0src\BulkCompletion.cs" ^
  "%~dp0src\MainForm.BulkCompletion.cs" ^
  "%~dp0src\PolishUi.cs" ^
  "%~dp0src\CompactUi.cs" ^
  "%~dp0src\DarkUi.cs" ^
  "%~dp0src\MainForm.Part06.cs" ^
  "%~dp0src\MainForm.Part07.cs" ^
  "%~dp0src\MainForm.Part08.cs" ^
  "%~dp0src\MainForm.Part09.cs" ^
  "%~dp0src\MainForm.Part10.cs" ^
  "%~dp0src\MainForm.Part11.cs" ^
  "%~dp0src\MainForm.Part12.cs" ^
  "%~dp0src\MainForm.Part13.cs" ^
  "%~dp0src\MainForm.Part14.cs" ^
  "%~dp0src\MainForm.Part15.cs" ^
  "%~dp0src\WorkshopSlotLabels.cs" ^
  "%~dp0src\AppTrayIcon.cs" ^
  "%~dp0src\ModernCharacterList.cs" ^
  "%~dp0src\Program.cs"

if errorlevel 1 (
  echo.
  echo BUILD FAILED.
  if defined CI exit /b 1
  pause
  exit /b 1
)

echo.
echo ==========================================
echo  Crasher Editor V1.5 build complete (compile)
echo ==========================================
echo.
echo Output:
echo "%~dp0Crasher Editor V1.5.exe"
echo.

echo Running regression tests...
"%CSC%" /nologo /target:exe /optimize+ /out:"%~dp0BulkCompletionTests.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "%~dp0src\CCSaveCrypto.Part01.cs" "%~dp0src\CCSaveCrypto.Part02.cs" "%~dp0src\BulkCompletion.cs" "%~dp0tests\BulkCompletionTests.cs"
if errorlevel 1 (del /q "%~dp0Crasher Editor V1.5.exe" & exit /b 1)
"%~dp0BulkCompletionTests.exe"
if errorlevel 1 (del /q "%~dp0Crasher Editor V1.5.exe" & exit /b 1)
powershell -NoProfile -Command "$e=Get-Item 'Crasher Editor V1.5.exe'; if($e.VersionInfo.FileVersion -ne '1.5.0.0'){exit 1}; Get-FileHash -Algorithm SHA256 $e.FullName | Format-List"
if errorlevel 1 (del /q "%~dp0Crasher Editor V1.5.exe" & exit /b 1)
if defined CI exit /b 0
pause
