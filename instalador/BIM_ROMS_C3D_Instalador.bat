@echo off
chcp 65001 >nul
title BIM_ROMS_C3D - Instalar / Reinstalar / Desinstalar
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Gestor_BIM_ROMS_C3D.ps1"
pause
