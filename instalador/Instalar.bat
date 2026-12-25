@echo off
title Instalador de Bloc de Notas para Stardew Valley
rem En el ZIP publicado el script esta en "archivos"; en el codigo fuente, junto a este archivo.
set "SCRIPT=%~dp0archivos\instalar.ps1"
if not exist "%SCRIPT%" set "SCRIPT=%~dp0instalar.ps1"
if not exist "%SCRIPT%" (
  echo.
  echo  Primero extrae el ZIP: clic derecho, "Extraer todo", y abre Instalar.bat
  echo  desde la carpeta extraida.
  echo.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
set RESULTADO=%ERRORLEVEL%
echo.
if not defined BLOCNOTAS_SIN_PAUSA pause
exit /b %RESULTADO%
