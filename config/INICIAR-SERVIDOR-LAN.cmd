@echo off
cd /d "%~dp0"
if not exist "hmw-mod.exe" (echo Copiar este archivo a la carpeta del juego.& pause & exit /b 1)
if not exist "server.cfg" (echo Falta server.cfg.& pause & exit /b 1)
"%~dp0hmw-mod.exe" "%~dp0." -dedicated -memoryfix +set net_port 27016 +exec server.cfg +map_rotate
