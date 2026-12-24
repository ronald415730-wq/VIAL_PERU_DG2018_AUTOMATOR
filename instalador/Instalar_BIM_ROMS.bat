@echo off
chcp 65001 >nul
title BIM_ROMS_CARRETERAS - Instalar
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Gestor_BIM_ROMS.ps1" -Accion Instalar
pause
