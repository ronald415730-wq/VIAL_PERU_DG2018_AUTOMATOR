# =====================================================================================
#  Desinstalador de BIM_ROMS_CARRETERAS: borra BIM_ROMS.bundle de ApplicationPlugins.
#  La licencia (%APPDATA%\BIM_ROMS\licencia.dat) se conserva.
# =====================================================================================
$ErrorActionPreference = 'Stop'
$destino = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\BIM_ROMS.bundle'

if (Get-Process -Name 'acad' -ErrorAction SilentlyContinue) {
    Write-Host '  Cierre Civil 3D / AutoCAD y vuelva a ejecutar el desinstalador.' -ForegroundColor Red
    exit 1
}
$antiguo = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\BIM_ROMS_C3D.bundle'
if (Test-Path $antiguo) { Remove-Item -Recurse -Force $antiguo }
if (Test-Path $destino) {
    Remove-Item -Recurse -Force $destino
    Write-Host '  BIM_ROMS_CARRETERAS desinstalado. La pestaña de cinta desaparecerá al abrir Civil 3D.' -ForegroundColor Green
} else {
    Write-Host '  BIM_ROMS_CARRETERAS no estaba instalado.' -ForegroundColor Yellow
}
