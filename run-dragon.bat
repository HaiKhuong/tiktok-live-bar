@echo off
setlocal EnableExtensions
chcp 65001 >nul

set "ROOT=%~dp0"
set "BRIDGE_DIR=%ROOT%TikTokBridge"
set "GAME_EXE=%ROOT%BuildDragon\LongTocDaiChien_Live.exe"
set "BRIDGE_PORT=3000"

echo =======================================
echo     KHOI DONG LONG TOC DAI CHIEN LIVE
echo =======================================
echo.

if not exist "%GAME_EXE%" (
    echo [LOI] Chua co file %GAME_EXE%. Hay chay build-dragon.bat truoc.
    pause
    exit /b 1
)

where node >nul 2>&1
if errorlevel 1 (
    echo [LOI] Khong tim thay Node.js.
    pause
    exit /b 1
)

pushd "%BRIDGE_DIR%"
for /f "usebackq delims=" %%p in (`node -e "const e=require('./src/config/environment');e.loadEnvironmentFile();process.stdout.write(String(e.getServerSettings().port))"`) do set "BRIDGE_PORT=%%p"
popd

netstat -ano | findstr /r /c:":%BRIDGE_PORT% .*LISTENING" >nul 2>&1
if errorlevel 1 (
    echo [1/2] Dang khoi dong TikTok Bridge tren cong %BRIDGE_PORT%...
    start "TikTok Bridge" /D "%BRIDGE_DIR%" cmd /k "npm start"
    ping 127.0.0.1 -n 4 >nul
) else (
    echo [1/2] TikTok Bridge dang chay san tren cong %BRIDGE_PORT%.
)

echo [2/2] Dang mo LongTocDaiChien_Live.exe...
start "" "%GAME_EXE%"
exit /b 0

