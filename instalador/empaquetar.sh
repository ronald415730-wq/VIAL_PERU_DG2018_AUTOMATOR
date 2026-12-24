#!/usr/bin/env bash
# =====================================================================================
#  Empaqueta el instalador BIM_ROMS: AutoCAD y Civil 3D 2024, 2025, 2026 y 2027 en un solo bundle.
#  Uso:  bash instalador/empaquetar.sh
#  Resultado: instalador/salida/BIM_ROMS_C3D_Instalador.zip
# =====================================================================================
set -euo pipefail
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
INS="$RAIZ/instalador"
SAL="$INS/salida"
PAQ="$SAL/BIM_ROMS_C3D_Instalador"
BUNDLE="$PAQ/BIM_ROMS_C3D.bundle"

rm -rf "$SAL"
mkdir -p "$BUNDLE/Contents"

compilar() {   # $1 = versión de AutoCAD / Civil 3D (2024, 2025, 2026 o 2027)
  local v="$1"
  # Cada versión compila en su propia carpeta (obj/<v>, bin/Release/<v>): ver src/Directory.Build.props
  dotnet build "$RAIZ/src/VialPeru.Plugin/VialPeru.Plugin.csproj" -c Release -p:Civil3DVersion="$v" -v q -nologo
  mkdir -p "$BUNDLE/Contents/$v"
  # La salida de BIM_ROMS_C3D incluye BIM_ROMS_Topo.dll y todas las dependencias
  cp "$RAIZ/src/VialPeru.Plugin/bin/Release/$v/"* "$BUNDLE/Contents/$v/"
  rm -f "$BUNDLE/Contents/$v/"*.pdb
}
for v in 2024 2025 2026 2027; do compilar "$v"; done

# Suite VBA de poligonales (BR_POLIGONA): el plugin la instala sola en el primer uso
VBA="$BUNDLE/Contents/VBA/POLIGONA"
mkdir -p "$VBA"
cp "$RAIZ/vba/BIM_ROMS_TOPOGRAFIA_POLIGONA/src/"* "$RAIZ/vba/BIM_ROMS_TOPOGRAFIA_POLIGONA/lisp/POLIROMS.lsp" \
   "$RAIZ/vba/BIM_ROMS_TOPOGRAFIA_POLIGONA/LEEME.md" "$RAIZ/vba/BIM_ROMS_TOPOGRAFIA_POLIGONA/ESTRUCTURA_Y_PLAN.md" "$VBA/"

cp "$INS/PackageContents.xml" "$BUNDLE/"
cp "$INS/LEEME.md" "$BUNDLE/Contents/LEEME.md"
cp "$INS/LEEME.md" "$PAQ/LEEME.md"
# Manual de usuario en HTML: junto a los .bat y dentro del bundle (ayuda del plugin)
cp "$RAIZ/docs/Manual_BIM_ROMS.html" "$PAQ/Manual_BIM_ROMS.html"
cp "$RAIZ/docs/Manual_BIM_ROMS.html" "$BUNDLE/Contents/Manual_BIM_ROMS.html"
cp "$INS/BIM_ROMS_C3D_Instalador.bat" "$INS/Instalar_BIM_ROMS_C3D.bat" "$INS/Reinstalar_BIM_ROMS_C3D.bat" "$INS/Desinstalar_BIM_ROMS_C3D.bat" "$INS/Gestor_BIM_ROMS_C3D.ps1" "$PAQ/"
# Windows PowerShell 5.1 necesita UTF-8 con BOM para mostrar bien las tildes
for f in Instalar.ps1 Desinstalar.ps1; do
  printf '\xEF\xBB\xBF' > "$PAQ/$f"; sed 's/$/\r/' "$INS/$f" >> "$PAQ/$f"
done

(cd "$SAL" && zip -qr BIM_ROMS_C3D_Instalador.zip BIM_ROMS_C3D_Instalador)
echo "Listo: $SAL/BIM_ROMS_C3D_Instalador.zip"
