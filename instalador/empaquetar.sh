#!/usr/bin/env bash
# =====================================================================================
#  Empaqueta el instalador de BIM_ROMS_C3D (Civil 3D 2025 + 2026 en un solo bundle).
#  Uso:  bash instalador/empaquetar.sh
#  Resultado: instalador/salida/BIM_ROMS_C3D_Instalador.zip
# =====================================================================================
set -euo pipefail
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
INS="$RAIZ/instalador"
SAL="$INS/salida"
PAQ="$SAL/BIM_ROMS_C3D_Instalador"
BUNDLE="$PAQ/BIM_ROMS_C3D.bundle"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

rm -rf "$SAL"
mkdir -p "$BUNDLE/Contents"

compilar() {   # $1 = versión de Civil 3D
  local v="$1"
  # Copia limpia del código para que cada versión tenga su propia carpeta obj/
  rm -rf "$TMP/src-$v"; cp -r "$RAIZ/src" "$TMP/src-$v"
  rm -rf "$TMP/src-$v"/*/bin "$TMP/src-$v"/*/obj
  dotnet build "$TMP/src-$v/VialPeru.Plugin/VialPeru.Plugin.csproj" -c Release -p:Civil3DVersion="$v" -v q -nologo
  mkdir -p "$BUNDLE/Contents/$v"
  cp "$TMP/src-$v/VialPeru.Plugin/bin/Release/net8.0-windows/"* "$BUNDLE/Contents/$v/"
  rm -f "$BUNDLE/Contents/$v/"*.pdb
}
compilar 2025
compilar 2026

cp "$INS/PackageContents.xml" "$BUNDLE/"
cp "$INS/LEEME.md" "$BUNDLE/Contents/LEEME.md"
cp "$INS/LEEME.md" "$PAQ/LEEME.md"
cp "$INS/Instalar_BIM_ROMS_C3D.bat" "$INS/Desinstalar_BIM_ROMS_C3D.bat" "$PAQ/"
# Windows PowerShell 5.1 necesita UTF-8 con BOM para mostrar bien las tildes
for f in Instalar.ps1 Desinstalar.ps1; do
  printf '\xEF\xBB\xBF' > "$PAQ/$f"; sed 's/$/\r/' "$INS/$f" >> "$PAQ/$f"
done

(cd "$SAL" && zip -qr BIM_ROMS_C3D_Instalador.zip BIM_ROMS_C3D_Instalador)
echo "Listo: $SAL/BIM_ROMS_C3D_Instalador.zip"
