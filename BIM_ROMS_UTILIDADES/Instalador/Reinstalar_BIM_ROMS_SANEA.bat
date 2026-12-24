@echo off
chcp 65001 >nul
title BIM_ROMS_SANEA - Reinstalar
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Gestor_BIM_ROMS_SANEA.ps1" -Accion Reinstalar
pause
