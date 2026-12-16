# =====================================================================================
#  Instalador de BIM_ROMS_C3D (BIM_ROMS · Ing. Ronald Muro Sandoval)
#  Copia BIM_ROMS_C3D.bundle a %APPDATA%\Autodesk\ApplicationPlugins.
#  AutoCAD y Civil 3D 2024 a 2027 lo cargan solos al iniciar: pestaña y menú "BIM_ROMS Topografía"
#  (AutoCAD y Civil 3D) y pestaña y menú "BIM_ROMS_C3D" (Civil 3D).
#  No requiere permisos de administrador.
# =====================================================================================
$ErrorActionPreference = 'Stop'
$origen  = Join-Path $PSScriptRoot 'BIM_ROMS_C3D.bundle'
$plugins = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins'
$destino = Join-Path $plugins 'BIM_ROMS_C3D.bundle'

Write-Host ''
Write-Host '  ============================================' -ForegroundColor Cyan
Write-Host '   BIM_ROMS_C3D  ·  AutoCAD y Civil 3D 2024-2027' -ForegroundColor Cyan
Write-Host '   BIM_ROMS · Ing. Ronald Muro Sandoval' -ForegroundColor Cyan
Write-Host '  ============================================' -ForegroundColor Cyan
Write-Host ''

if (-not (Test-Path (Join-Path $origen 'PackageContents.xml'))) {
    Write-Host "  No se encontró la carpeta BIM_ROMS_C3D.bundle junto al instalador." -ForegroundColor Red
    Write-Host "  Descomprima TODO el ZIP y ejecute Instalar_BIM_ROMS_C3D.bat desde esa carpeta." -ForegroundColor Red
    exit 1
}

# Civil 3D bloquea las DLL mientras está abierto
if (Get-Process -Name 'acad' -ErrorAction SilentlyContinue) {
    Write-Host '  Civil 3D / AutoCAD está abierto. Ciérrelo y pulse ENTER para continuar...' -ForegroundColor Yellow
    [void][Console]::ReadLine()
    if (Get-Process -Name 'acad' -ErrorAction SilentlyContinue) {
        Write-Host '  Civil 3D sigue abierto. Ciérrelo y vuelva a ejecutar el instalador.' -ForegroundColor Red
        exit 1
    }
}

# Quita el bloqueo de Windows a los archivos descargados de Internet
Get-ChildItem -Path $origen -Recurse -File | Unblock-File

# Copia (reemplaza la versión anterior si existe)
New-Item -ItemType Directory -Force -Path $plugins | Out-Null
if (Test-Path $destino) { Remove-Item -Recurse -Force $destino }
Copy-Item -Recurse -Force $origen $destino
Get-ChildItem -Path $destino -Recurse -File | Unblock-File

Write-Host "  Instalado en: $destino" -ForegroundColor Green
Write-Host ''
Write-Host '  Siguiente paso:' -ForegroundColor White
Write-Host '   1. Abra AutoCAD o Civil 3D (2024, 2025, 2026 o 2027).'
Write-Host '   2. AutoCAD y Civil 3D: pestaña y menú  BIM_ROMS Topografía  (menús con MENUBAR = 1).'
Write-Host '      Civil 3D además: pestaña y menú  BIM_ROMS_C3D.'
Write-Host '   3. La primera vez se pide la licencia BIM_ROMS.'
Write-Host ''
Write-Host '  IMPORTANTE: si antes cargaba BIM_ROMS_C3D.dll con APPLOAD (Startup Suite / Contenido),' -ForegroundColor Yellow
Write-Host '  quítela de esa lista para que no se cargue dos veces.' -ForegroundColor Yellow
Write-Host '  Si tiene otra app "BIM_ROMS Topografía" (LISP/VBA) con comandos TOPOPOLIG, POLIG, etc.,' -ForegroundColor Yellow
Write-Host '  descárguela para que sus comandos no choquen con los nuevos.' -ForegroundColor Yellow
Write-Host ''
