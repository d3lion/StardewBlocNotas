@echo off
title Instalador de Bloc de Notas para Stardew Valley
if not exist "%~dp0archivos\instalar.ps1" (
  echo.
  echo  Primero extrae el ZIP: clic derecho, "Extraer todo", y abre Instalar.bat
  echo  desde la carpeta extraida.
  echo.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0archivos\instalar.ps1" %*
set RESULTADO=%ERRORLEVEL%
echo.
if not defined BLOCNOTAS_SIN_PAUSA pause
exit /b %RESULTADO%
