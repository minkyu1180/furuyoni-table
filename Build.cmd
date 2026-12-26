@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "mode=both"
if /i "%~1"=="exe" set "mode=exe"
if not "%~1"=="" if not "%mode%"=="exe" goto usage
if not exist "source\Overlay.cs" goto missing
if not exist "source\catalog.tsv" goto missing
if not exist "source\Honoka.ico.b64" goto missing
if not exist "packaging\StoreBuild.cs" goto missing
if not exist "packaging\AppxManifest.xml" if "%mode%"=="both" goto missing

set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%compiler%" goto nocompiler
set "stage=.furuyoni-build-%RANDOM%-%RANDOM%-%RANDOM%"
mkdir "%stage%" || goto failed
echo Preparing build tools...
"%compiler%" /nologo /target:exe /platform:anycpu /optimize+ /codepage:65001 /r:System.Core.dll /r:System.Drawing.dll /r:System.Xml.dll /out:"%stage%\StoreBuild.exe" "packaging\StoreBuild.cs"
if errorlevel 1 goto helpererror
"%stage%\StoreBuild.exe" "%compiler%" "%mode%"
set "rc=%errorlevel%"
goto cleanup

:helpererror
set "rc=1"
:cleanup
if exist "%stage%\StoreBuild.exe" del /q "%stage%\StoreBuild.exe"
rmdir "%stage%" 2>nul
if exist "%stage%\" echo Temporary build files remain in "%stage%".
if not "%rc%"=="0" goto failed
popd
exit /b 0

:usage
echo Usage: Build.cmd [exe]
goto failed
:missing
echo Place Build.cmd, packaging and the complete source folder side by side.
echo If you downloaded the source ZIP, extract it completely before building.
goto failed
:nocompiler
echo The Windows .NET Framework 4.x C# compiler was not found.
:failed
echo Build incomplete. Do not upload an older package.
popd
if not defined FURUYONI_NO_PAUSE pause
exit /b 1
