# Integrar el Enlamine en BIM_ROMS_SANEA (C:\BIM_ROMS_UTILIDADES)

## Dos formas de compilar

```
dotnet build BIM_ROMS_SANEA_COMPLETO.csproj -c Release -p:Platform=x64 -p:Civil3DVersion=2024   (net48)
dotnet build BIM_ROMS_SANEA_COMPLETO.csproj -c Release -p:Platform=x64 -p:Civil3DVersion=2025   (net8.0-windows)
dotnet build BIM_ROMS_SANEA_COMPLETO.csproj -c Release -p:Platform=x64 -p:Civil3DVersion=2026   (net8.0-windows)
dotnet build BIM_ROMS_SANEA_COMPLETO.csproj -c Release -p:Platform=x64 -p:Civil3DVersion=2027   (net10.0-windows)
```

- **Independiente** (así viene en el ZIP): genera `BIM_ROMS_SANEA_Enlamine.dll`. No trae licencia propia: usa la de BIM_ROMS_SANEA ya cargada en AutoCAD (`Independiente\PuenteLicenciaSanea.cs`). Si SANEA no está cargado, los comandos no se ejecutan.
- **Integrado:** copie las carpetas de SANEA (`Interfaz\`, `Comun\`, `App.cs`…) junto al `.csproj`. El proyecto detecta `Interfaz\` y compila todo en una sola `BIM_ROMS_SANEA.dll`. En `PackageContents.xml`, cambie `ModuleName` a `BIM_ROMS_SANEA.dll`.

## Botones en la cinta (`Interfaz.Catalogo.Nativas()`)

```csharp
H("Enlamine Automático", "Enlaminar", "▦", "CMD:ROMS_ENLAMINAR_AUTO", "Poligonales → láminas con membrete, norte, ubicación y grilla", true),
H("Enlamine Automático", "Membretes 12", "▭", "CMD:ROMS_MEMBRETE_12", "12 membretes A0–A4 con vista previa", false),
H("Enlamine Automático", "Nortes 12", "⬆", "CMD:ROMS_NORTE_12", "12 nortes auto-rotados", false),
H("Enlamine Automático", "Ubicación 12", "⌖", "CMD:ROMS_UBICACION_12", "12 planos de ubicación del Perú", false),
H("Enlamine Automático", "Textos 12", "A", "CMD:ROMS_TEXTOS_12", "12 diseños de colores, máscara y transparencia", false),
H("Enlamine Automático", "Grilla UTM", "#", "CMD:ROMS_GRILLA_UTM_VP", "Grilla UTM 0.13 mm en la ventana", false),
H("Enlamine Automático", "PDF", "⎙", "CMD:ROMS_EXPORTAR_PDF", "PDF a Planos_PDF", false),
H("Enlamine Automático", "Excel", "▤", "CMD:ROMS_ENLAMINE_EXCEL", "Excel de ida y vuelta", false),
```

## ⚠ Seguridad: clave privada dentro de la DLL

El `.csproj` original de SANEA tenía esta línea:

```xml
<EmbeddedResource Include="..\..\..\00_ADMIN_LICENCIAS\CLAVE_PRIVADA_BIM_ROMS.pem" />
```

Con ella, la **clave privada** de firma de licencias viaja dentro de la DLL que reciben los clientes. Cualquiera puede extraerla con ILSpy o dnSpy y fabricar licencias válidas.

Haga lo siguiente:

1. Quite esa línea. El nuevo `.csproj` ya no la incluye.
2. Para validar licencias, incruste solo la **clave pública** (`CLAVE_PUBLICA_BIM_ROMS.pem`). El nuevo `.csproj` la incluye si existe.
3. Deje la privada únicamente en el generador interno.
4. Como esa clave ya salió en DLL entregadas, conviene **generar un par de claves nuevo** y reemitir las licencias.

## Arreglo de la ventana "BR_TOPO | Configuración global" (texto blanco sobre fondo blanco)

La ventana es `FormOpciones`, en `Interfaz/Ventanas.cs` de SANEA (WinForms). La versión corregida está en `ParchesSanea/Interfaz/Ventanas.cs`, y el detalle en `ParchesSanea/LEEME.md`:

- desplegables dibujados a mano, con fondo oscuro y texto claro, en todas las ventanas de opciones;
- deslizador de transparencia de la ventana;
- nuevo control `Deslizador` para opciones numéricas.
