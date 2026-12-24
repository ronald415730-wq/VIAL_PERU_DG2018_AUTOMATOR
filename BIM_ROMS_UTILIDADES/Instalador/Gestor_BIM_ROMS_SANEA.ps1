# =====================================================================================
#  Gestor de instalación de BIM_ROMS_SANEA: INSTALAR · REINSTALAR · DESINSTALAR · ESTADO
#  Ing. Ronald Octavio Muro Sandoval · CIP 292149 · BIM_ROMS | HMX Ingeniería & Capacitación
#  Uso:  Gestor_BIM_ROMS_SANEA.ps1 [-Accion Instalar|Reinstalar|Desinstalar|Estado] [-Silencioso]
#  Sin -Accion muestra un menú. No requiere permisos de administrador.
#  La licencia (%APPDATA%\BIM_ROMS_SANEA) NUNCA se borra.
# =====================================================================================
param([ValidateSet('','Instalar','Reinstalar','Desinstalar','Estado')][string]$Accion = '', [switch]$Silencioso)
$ErrorActionPreference = 'Stop'
$Producto = 'BIM_ROMS_SANEA'
$origen   = Join-Path $PSScriptRoot 'BIM_ROMS_SANEA.bundle'
$plugins  = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins'
$destino  = Join-Path $plugins 'BIM_ROMS_SANEA.bundle'
$respaldo = Join-Path $env:TEMP ('BIM_ROMS_SANEA.bundle_respaldo_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))

function Titulo {
    Clear-Host
    Write-Host ''
    Write-Host '  ==============================================================' -ForegroundColor Cyan
    Write-Host "   $Producto  ·  AutoCAD / Civil 3D 2024 · 2025 · 2026 · 2027" -ForegroundColor Cyan
    Write-Host '   BIM_ROMS | HMX Ingeniería & Capacitación' -ForegroundColor Cyan
    Write-Host '   Ing. Ronald Octavio Muro Sandoval · CIP 292149' -ForegroundColor Cyan
    Write-Host '  ==============================================================' -ForegroundColor Cyan
    Write-Host ''
}

function Version([string]$carpeta) {
    $pc = Join-Path $carpeta 'PackageContents.xml'
    if (-not (Test-Path $pc)) { return $null }
    try { return ([xml](Get-Content -Raw -Encoding UTF8 $pc)).ApplicationPackage.AppVersion } catch { return '?' }
}

function Esperar-AutoCAD {
    while (Get-Process -Name 'acad' -ErrorAction SilentlyContinue) {
        if ($Silencioso) { throw 'AutoCAD / Civil 3D está abierto: ciérrelo y repita.' }
        Write-Host '  AutoCAD / Civil 3D está abierto (bloquea las DLL).' -ForegroundColor Yellow
        $r = Read-Host '  Ciérrelo y pulse ENTER para reintentar, o escriba C para cancelar'
        if ($r -match '^[cC]') { throw 'Cancelado por el usuario.' }
    }
}

function Estado {
    $vi = Version $destino; $vo = Version $origen
    if ($vi) { Write-Host "  Instalado: versión $vi  →  $destino" -ForegroundColor Green }
    else     { Write-Host '  Estado: NO instalado.' -ForegroundColor Yellow }
    if ($vo) { Write-Host "  En este paquete: versión $vo" }
    else     { Write-Host "  En este paquete no está la carpeta BIM_ROMS_SANEA.bundle (descomprima TODO el ZIP)." -ForegroundColor Red }
    foreach ($a in '2024','2025','2026','2027') {
        $ok = Test-Path (Join-Path $destino "Contents\$a")
        Write-Host ("   · AutoCAD {0}: {1}" -f $a, $(if ($ok) { 'listo' } else { '—' }))
    }
}

function Desinstalar([bool]$guardarRespaldo) {
    Esperar-AutoCAD
    if (-not (Test-Path $destino)) { Write-Host "  $Producto no estaba instalado." -ForegroundColor Yellow; return }
    if ($guardarRespaldo) { Copy-Item -Recurse -Force $destino $respaldo }
    Remove-Item -Recurse -Force $destino
    Write-Host "  $Producto desinstalado (la licencia se conserva)." -ForegroundColor Green
}

function Instalar {
    if (-not (Test-Path (Join-Path $origen 'PackageContents.xml'))) {
        throw "No se encontró BIM_ROMS_SANEA.bundle junto al instalador. Descomprima TODO el ZIP y ejecute el .bat desde esa carpeta."
    }
    Esperar-AutoCAD
    Get-ChildItem -Path $origen -Recurse -File | Unblock-File
    New-Item -ItemType Directory -Force -Path $plugins | Out-Null
    if (Test-Path $destino) { Remove-Item -Recurse -Force $destino }
    Copy-Item -Recurse -Force $origen $destino
    Get-ChildItem -Path $destino -Recurse -File | Unblock-File
    # Carpetas de trabajo del módulo Enlamine
    foreach ($c in 'C:\BIM_ROMS_UTILIDADES\Planos_PDF','C:\BIM_ROMS_UTILIDADES\Excel','C:\BIM_ROMS_UTILIDADES\Config') {
        try { New-Item -ItemType Directory -Force -Path $c | Out-Null } catch { Write-Host "  (No se pudo crear $c; se usará Documentos)" -ForegroundColor Yellow }
    }
    Write-Host "  Instalado en: $destino  (versión $(Version $destino))" -ForegroundColor Green
    Write-Host '  Abra AutoCAD o Civil 3D: el plugin se carga solo. La primera vez se pide la licencia.'
}

function Reinstalar {
    # Desinstala guardando un respaldo; si la instalación nueva falla, restaura la anterior.
    Desinstalar $true
    try { Instalar }
    catch {
        if (Test-Path $respaldo) { Copy-Item -Recurse -Force $respaldo $destino; Write-Host '  Falló la reinstalación: se restauró la versión anterior.' -ForegroundColor Red }
        throw
    }
    if (Test-Path $respaldo) { Remove-Item -Recurse -Force $respaldo }
    Write-Host '  Reinstalación completa.' -ForegroundColor Green
}

function Ejecutar([string]$a) {
    try {
        switch ($a) {
            'Instalar'    { if (Test-Path $destino) { Write-Host '  Ya estaba instalado: se actualiza (reinstalar).' -ForegroundColor Yellow; Reinstalar } else { Instalar } }
            'Reinstalar'  { Reinstalar }
            'Desinstalar' { Desinstalar $false }
            'Estado'      { Estado }
        }
        return 0
    } catch { Write-Host ("  ERROR: " + $_.Exception.Message) -ForegroundColor Red; return 1 }
}

if ($Accion) { exit (Ejecutar $Accion) }

while ($true) {
    Titulo
    Estado
    Write-Host ''
    Write-Host '   [1] Instalar'
    Write-Host '   [2] Reinstalar  (reemplaza todo; si falla, vuelve a la versión anterior)'
    Write-Host '   [3] Desinstalar (la licencia se conserva)'
    Write-Host '   [4] Ver estado'
    Write-Host '   [0] Salir'
    Write-Host ''
    $op = Read-Host '  Elija una opción'
    switch ($op) {
        '1' { [void](Ejecutar 'Instalar') }
        '2' { [void](Ejecutar 'Reinstalar') }
        '3' { $c = Read-Host "  ¿Seguro que desea desinstalar $Producto? (S/N)"; if ($c -match '^[sS]') { [void](Ejecutar 'Desinstalar') } }
        '4' { }
        '0' { exit 0 }
        default { Write-Host '  Opción no válida.' -ForegroundColor Yellow }
    }
    Write-Host ''
    [void](Read-Host '  Pulse ENTER para volver al menú')
}
