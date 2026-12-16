# =====================================================================================
#  Desinstalador de BIM_ROMS_C3D: borra BIM_ROMS_C3D.bundle de ApplicationPlugins.
#  La licencia (%APPDATA%\BIM_ROMS\licencia.dat) se conserva.
# =====================================================================================
$ErrorActionPreference = 'Stop'
$destino = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\BIM_ROMS_C3D.bundle'

if (Get-Process -Name 'acad' -ErrorAction SilentlyContinue) {
    Write-Host '  Cierre Civil 3D / AutoCAD y vuelva a ejecutar el desinstalador.' -ForegroundColor Red
    exit 1
}
if (Test-Path $destino) {
    Remove-Item -Recurse -Force $destino
    Write-Host '  BIM_ROMS_C3D desinstalado. La pestaña de cinta desaparecerá al abrir Civil 3D.' -ForegroundColor Green
} else {
    Write-Host '  BIM_ROMS_C3D no estaba instalado.' -ForegroundColor Yellow
}
