@echo off
set "root=%~dp0"
setlocal enabledelayedexpansion
if not defined GAMEDIR set "GAMEDIR=C:\Program Files (x86)\Steam\steamapps\common\Bopl Battle"
set "dllname=SuperBoplBattle.dll"
set "outdir=!root!bin\Release\netstandard2.1"
set "plugins=!GAMEDIR!\BepInEx\plugins"
set "package=!root!release\SuperBoplBattle.zip"
set "stage=!root!obj\package"
set "tar=%SystemRoot%\System32\tar.exe"
set /a "fc=0, fi=0, fr=0, fn=0, fh=0"

for %%a in (%*) do (
    set "arg=%%~a"
    if not "!arg:~0,1!"=="-" (
        echo Unknown argument: %%~a. Use -h.
        exit /b 1
    )
    set "flags=!arg:~1!"
    if "!flags!"=="" (
        echo Unknown argument: %%~a. Use -h.
        exit /b 1
    )
    if not "!flags:~16!"=="" (
        echo Unknown argument: %%~a. Use -h.
        exit /b 1
    )
    for /l %%i in (0,1,15) do (
        set "ch=!flags:~%%i,1!"
        if not "!ch!"=="" (
            set "known="
            if /i "!ch!"=="c" (set "fc=1" & set "known=1")
            if /i "!ch!"=="i" (set "fi=1" & set "known=1")
            if /i "!ch!"=="r" (set "fr=1" & set "known=1")
            if /i "!ch!"=="n" (set "fn=1" & set "known=1")
            if /i "!ch!"=="h" (set "fh=1" & set "known=1")
            if not defined known (
                echo Unknown flag: -!ch!. Use -h.
                exit /b 1
            )
        )
    )
)

if "!fh!"=="1" (
    echo Usage: build.bat [-c] [-i] [-r] [-n] [-h]
    echo   -c  clean: delete previous build output first
    echo   -i  install: copy the build to !plugins!
    echo   -r  release: package the build as a Thunderstore archive into !package!
    echo   -n  nobuild: skip the build, reuse existing output ^(needs -i and/or -r, not with -c^)
    echo   -h  show this help
    echo Game folder: !GAMEDIR! ^(override with the GAMEDIR environment variable^)
    echo Build output: !outdir!\!dllname!
    echo Release:      !package!
    exit /b 0
)

set /a "ir=fi+fr"
if "!fn!"=="1" if "!fc!"=="1" (
    echo -n cannot be combined with -c.
    exit /b 1
)
if "!fn!"=="1" if "!ir!"=="0" (
    echo -n needs -i and/or -r.
    exit /b 1
)

if "!fc!"=="1" (
    if exist "!root!bin" rmdir /s /q "!root!bin"
    if exist "!root!obj" rmdir /s /q "!root!obj"
)

if "!fn!"=="0" (
    where dotnet >nul 2>nul
    if errorlevel 1 (
        echo dotnet SDK not found.
        exit /b 1
    )
    if not exist "!GAMEDIR!\BoplBattle_Data\Managed\Assembly-CSharp.dll" (
        echo Game not found in !GAMEDIR!. Set GAMEDIR to the game folder.
        exit /b 1
    )
    if not exist "!GAMEDIR!\BepInEx\core\BepInEx.dll" (
        echo BepInEx not found in !GAMEDIR!. Install it first.
        exit /b 1
    )
    dotnet build "!root!SuperBoplBattle.csproj" -c Release -p:GameDir="!GAMEDIR!" --nologo -v q
    if errorlevel 1 (
        echo Build failed.
        exit /b 1
    )
)

if not exist "!outdir!\!dllname!" (
    echo Build output not found: !outdir!\!dllname!
    exit /b 1
)

if "!fi!"=="1" (
    if not exist "!plugins!" mkdir "!plugins!"
    copy /y "!outdir!\!dllname!" "!plugins!\" >nul
    if errorlevel 1 (
        echo Install failed. Run as administrator if the game is in Program Files.
        exit /b 1
    )
    echo Installed to !plugins!
)

if "!fr!"=="1" (
    if not exist "!tar!" (
        echo tar not found: !tar!
        exit /b 1
    )
    set "version="
    for /f "tokens=3 delims=<>" %%v in ('findstr /c:"<Version>" "!root!SuperBoplBattle.csproj"') do set "version=%%v"
    if not defined version (
        echo Version not found in SuperBoplBattle.csproj.
        exit /b 1
    )
    if exist "!stage!" rmdir /s /q "!stage!"
    mkdir "!stage!"
    copy /y "!outdir!\!dllname!" "!stage!\!dllname!" >nul
    copy /y "!root!readme.md" "!stage!\README.md" >nul
    copy /y "!root!assets\icon.png" "!stage!\icon.png" >nul
    (
        echo {
        echo     "name": "SuperBoplBattle",
        echo     "version_number": "!version!",
        echo     "website_url": "https://git.superstas0.fun/SuperStas0/SuperBoplBattle",
        echo     "description": "Settings menu with presets, extended pause menu, ability bans, player memory, extra match options and a match randomizer.",
        echo     "dependencies": [
        echo         "BepInEx-BepInExPack-5.4.2305"
        echo     ]
        echo }
    ) > "!stage!\manifest.json"
    if not exist "!root!release" mkdir "!root!release"
    if exist "!root!release\!dllname!" del /q "!root!release\!dllname!"
    if exist "!package!" del /q "!package!"
    "!tar!" -a -cf "!package!" -C "!stage!" manifest.json icon.png README.md !dllname!
    if errorlevel 1 (
        echo Release failed.
        exit /b 1
    )
    echo Release: !package!
)
