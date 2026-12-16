# =====================================================================================
#  Generador de claves de licencia BIM_ROMS (solo para BIM_ROMS · Ing. Ronald Muro Sandoval)
#  - Pide el CÓDIGO MAESTRO de forma oculta y lo comprueba contra su hash SHA-256
#    (el código no está escrito en este archivo ni en el programa).
#  - Pide el cliente y los meses (1 a 120) y genera la clave que el cliente escribe
#    en la ventana de activación de AutoCAD / Civil 3D.
#  - La clave se copia al portapapeles. El registro de claves emitidas NO guarda la clave.
# =====================================================================================
$ErrorActionPreference = 'Stop'
$HashCodigo   = '6af3af5b98af8ccc31956e4b9bf72e9a9d423dd55d5d165eae3022450b8fc72c'
$MesesMaximo  = 120
$Registro     = Join-Path $env:APPDATA 'BIM_ROMS\claves_emitidas.csv'

function Sha256Hex([string]$texto) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($texto))
        return (($bytes | ForEach-Object { $_.ToString('x2') }) -join '')
    } finally { $sha.Dispose() }
}

function LeerOculto([string]$mensaje) {
    $s = Read-Host -Prompt $mensaje -AsSecureString
    $p = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($s)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($p) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($p) }
}

Write-Host ''
Write-Host '  ==================================================' -ForegroundColor Cyan
Write-Host '   BIM_ROMS  ·  Generador de claves de licencia' -ForegroundColor Cyan
Write-Host '   Uso exclusivo de BIM_ROMS - no entregar a clientes' -ForegroundColor Cyan
Write-Host '  ==================================================' -ForegroundColor Cyan
Write-Host ''

# 1. Código maestro (oculto) - 3 intentos
$codigo = $null
for ($i = 1; $i -le 3 -and -not $codigo; $i++) {
    $c = (LeerOculto '  Código maestro BIM_ROMS (no se muestra)').Trim()
    if ((Sha256Hex ('BIM_ROMS|clave|' + $c)) -eq $HashCodigo) { $codigo = $c }
    else { Write-Host "  Código incorrecto ($i de 3)." -ForegroundColor Red }
}
if (-not $codigo) { Write-Host '  Se canceló: código incorrecto.' -ForegroundColor Red; exit 1 }
Write-Host '  Código correcto.' -ForegroundColor Green

do {
    Write-Host ''
    $cliente = (Read-Host '  Cliente (nombre o empresa)').Trim()
    $meses = 0
    while ($meses -lt 1 -or $meses -gt $MesesMaximo) {
        $t = Read-Host "  Meses de licencia (1 a $MesesMaximo; 12 = 1 año)"
        [void][int]::TryParse($t, [ref]$meses)
        if ($meses -lt 1 -or $meses -gt $MesesMaximo) { Write-Host "  Escriba un número entre 1 y $MesesMaximo." -ForegroundColor Yellow }
    }

    $clave = "$codigo" + '_' + $meses
    $vence = (Get-Date).AddMonths($meses).ToString('dd/MM/yyyy')
    Write-Host ''
    Write-Host '  -------------------- CLAVE ---------------------' -ForegroundColor Green
    Write-Host "   $clave" -ForegroundColor White
    Write-Host '  ------------------------------------------------' -ForegroundColor Green
    Write-Host "  Cliente: $cliente  ·  $meses meses  ·  si activa hoy, vence el $vence"
    try { Set-Clipboard -Value $clave; Write-Host '  La clave se copió al portapapeles.' -ForegroundColor Green } catch { }

    # Registro sin la clave (fecha, cliente, meses, vencimiento estimado)
    New-Item -ItemType Directory -Force -Path (Split-Path $Registro) | Out-Null
    if (-not (Test-Path $Registro)) { 'Fecha;Cliente;Meses;Vence_si_activa_hoy' | Out-File -FilePath $Registro -Encoding UTF8 }
    "$(Get-Date -Format 'yyyy-MM-dd HH:mm');$($cliente -replace ';',',');$meses;$vence" | Out-File -FilePath $Registro -Encoding UTF8 -Append

    $otra = Read-Host '  ¿Generar otra clave? (S/N)'
} while ($otra -match '^[sS]')

$codigo = $null; $clave = $null
Write-Host ''
Write-Host "  Registro de claves emitidas: $Registro" -ForegroundColor Cyan
Write-Host '  Pulse ENTER para salir.'
[void][Console]::ReadLine()
