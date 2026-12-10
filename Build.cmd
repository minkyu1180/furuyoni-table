@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "source\Overlay.cs" goto incomplete
if not exist "source\catalog.tsv" goto incomplete
if not exist "source\Honoka.ico.b64" goto incomplete

set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" goto nocompiler

set "stage=.furuyoni-build-%RANDOM%-%RANDOM%"
mkdir "%stage%" || goto failed
"%SystemRoot%\System32\certutil.exe" -f -decode "source\Honoka.ico.b64" "%stage%\Honoka.ico" >nul
if errorlevel 1 goto iconerror

echo Building Furuyoni_Table.exe...
"%compiler%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 ^
    /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
    /win32icon:"%stage%\Honoka.ico" /resource:"source\catalog.tsv",catalog.tsv ^
    /out:"%stage%\Furuyoni_Table.exe" "source\Overlay.cs"
if errorlevel 1 goto cleanup

echo Checking portrait recognition...
start "" /wait "%stage%\Furuyoni_Table.exe" --check-faces
if errorlevel 1 goto testerror
move /y "%stage%\Furuyoni_Table.exe" "Furuyoni_Table.exe" >nul
if errorlevel 1 goto moveerror
del /q "%stage%\Honoka.ico"
rmdir "%stage%"
echo Built and checked "%CD%\Furuyoni_Table.exe".
popd
exit /b 0

:incomplete
echo Extract the entire ZIP before running Build.cmd. The source folder must be next to this file.
goto failed
:nocompiler
echo The Windows .NET Framework 4.x C# compiler was not found.
goto failed
:iconerror
echo Could not read the Honoka icon.
goto cleanup
:testerror
echo The new EXE failed its portrait checks.
goto cleanup
:moveerror
echo Close the running overlay and run Build.cmd again.
:cleanup
if exist "%stage%\Furuyoni_Table.exe" del /q "%stage%\Furuyoni_Table.exe"
if exist "%stage%\Honoka.ico" del /q "%stage%\Honoka.ico"
rmdir "%stage%"
:failed
popd
pause
exit /b 1
         	          
