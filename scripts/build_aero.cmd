@echo off
setlocal
rem Optional application-owned glass and visualizer helper. Requires MSVC and a Windows SDK.
if "%~1"=="" exit /b 2
if "%~2"=="" exit /b 2
set "TOOLS_VCVARS="
set "TOOLS_ARCH=vcvars64.bat"
if /i "%~3"=="x86" set "TOOLS_ARCH=vcvarsamd64_x86.bat"
if defined VCINSTALLDIR if exist "%VCINSTALLDIR%Auxiliary\Build\%TOOLS_ARCH%" set "TOOLS_VCVARS=%VCINSTALLDIR%Auxiliary\Build\%TOOLS_ARCH%"
if not defined TOOLS_VCVARS if exist "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" for /f "usebackq delims=" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "TOOLS_VCVARS=%%i\VC\Auxiliary\Build\%TOOLS_ARCH%"
if not defined TOOLS_VCVARS (
 echo No MSVC compiler found. Glass and visualizer helper was not built.
 exit /b 3
)
call "%TOOLS_VCVARS%" >nul
if errorlevel 1 exit /b %errorlevel%
if not exist "%~1" mkdir "%~1"
if not exist "%~2" mkdir "%~2"
set "TOOLS_DEST=%~f1"
set "TOOLS_OBJ=%~f2"
pushd "%~dp0..\native\src" || exit /b 4
cl /nologo /std:c++20 /EHsc /O2 /MT /c /permissive- /DUNICODE /D_UNICODE "visualizer.cpp" /Fo"%TOOLS_OBJ%\visualizer.obj"
if errorlevel 1 goto :aero_finished
cl /nologo /std:c++20 /EHsc /O2 /MT /LD /Zc:__cplusplus /permissive- /DUNICODE /D_UNICODE "aero_host_backdrop.cpp" /Fo"%TOOLS_OBJ%\aero_host_backdrop.obj" /Fe"%TOOLS_DEST%\DoomSNESAero.dll" "%TOOLS_OBJ%\visualizer.obj" /link /IMPLIB:"%TOOLS_OBJ%\DoomSNESAero.lib" d3d11.lib dcomp.lib dxgi.lib d2d1.lib dwmapi.lib user32.lib windowsapp.lib CoreMessaging.lib
:aero_finished
set "TOOLS_RESULT=%errorlevel%"
popd
exit /b %TOOLS_RESULT%
