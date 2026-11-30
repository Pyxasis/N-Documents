@echo off
setlocal

set "SERVER_PATH=%~1"
if not defined SERVER_PATH set "SERVER_PATH=%~dp0..\scp-sl-server"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "MANAGED=%SERVER_PATH%\SCPSL_Data\Managed"
set "EXILED_API=%APPDATA%\SCP Secret Laboratory\LabAPI\dependencies\global\Exiled.API.dll"
set "EXILED_EVENTS=%APPDATA%\EXILED\Plugins\Exiled.Events.dll"
set "OUTPUT_DIR=%~dp0bin\Release"
set "OUTPUT=%OUTPUT_DIR%\N-Documents.dll"

if not exist "%CSC%" (
    echo C# compiler not found: %CSC%
    exit /b 1
)
if not exist "%MANAGED%\Assembly-CSharp.dll" (
    echo SCP:SL server assemblies not found under: %MANAGED%
    exit /b 1
)
if not exist "%EXILED_API%" (
    echo Exiled.API.dll was not found. Install EXILED first.
    exit /b 1
)
if not exist "%EXILED_EVENTS%" (
    echo Exiled.Events.dll was not found. Install EXILED first.
    exit /b 1
)

if not exist "%OUTPUT_DIR%" mkdir "%OUTPUT_DIR%"

"%CSC%" /nologo /target:library /platform:x64 /optimize+ /out:"%OUTPUT%" ^
    /reference:"%EXILED_API%" ^
    /reference:"%EXILED_EVENTS%" ^
    /reference:"%MANAGED%\Assembly-CSharp.dll" ^
    /reference:"%MANAGED%\CommandSystem.Core.dll" ^
    /reference:"%MANAGED%\Mirror.dll" ^
    /reference:"%MANAGED%\UnityEngine.CoreModule.dll" ^
    /reference:"%MANAGED%\UnityEngine.PhysicsModule.dll" ^
    /reference:"%MANAGED%\netstandard.dll" ^
    /reference:"%MANAGED%\LabApi.dll" ^
    "%~dp0NDocuments.cs" "%~dp0Documents.cs" "%~dp0ScpArchive.cs"

if errorlevel 1 exit /b %ERRORLEVEL%

echo Built %OUTPUT%
if /I "%~2"=="install" (
    if not exist "%APPDATA%\EXILED\Plugins" mkdir "%APPDATA%\EXILED\Plugins"
    copy /Y "%OUTPUT%" "%APPDATA%\EXILED\Plugins\N-Documents.dll" >nul
    if errorlevel 1 exit /b %ERRORLEVEL%
    echo Installed N-Documents.dll to %APPDATA%\EXILED\Plugins
)

exit /b 0
