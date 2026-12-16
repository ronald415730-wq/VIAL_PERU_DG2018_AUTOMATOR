# BIM_ROMS_C3D · Instalador para Civil 3D 2025 / 2026

BIM_ROMS · Ing. Ronald Muro Sandoval

## Instalar

1. Cierre Civil 3D.
2. Clic derecho en el ZIP → **Propiedades** → marque **Desbloquear** → **Aceptar**.
3. Descomprima **todo** el ZIP.
4. Doble clic en **`Instalar_BIM_ROMS_C3D.bat`**.
5. Abra Civil 3D: aparecen la **pestaña de cinta BIM_ROMS_C3D** y el **menú desplegable BIM_ROMS_C3D**. Si no ve la barra de menús, escriba `MENUBAR` y luego `1`.

No hace falta NETLOAD, APPLOAD ni agregar ubicaciones de confianza. Si antes cargaba la DLL con APPLOAD (Startup Suite), quítela de esa lista.

## Dos formas de trabajar

| Opción | Cómo |
|---|---|
| **Ventana completa** | Botón **Abrir BIM_ROMS_C3D** de la cinta, o el comando `BIM_ROMS_C3D` / `BRC3D` |
| **Cinta y menú** | Un panel por módulo (0 a 9): botón para abrir esa pestaña, acciones directas y la lista **Todas las acciones** |

Cada acción de la cinta usa los datos y opciones que tenga esa pestaña del formulario. Por ejemplo, el alineamiento elegido o la velocidad de diseño.

## Comandos

| Comando | Qué hace |
|---|---|
| `BIM_ROMS_C3D`, `BRC3D` | Abre la ventana completa |
| `BR_PLANTILLA`, `BR_PUNTOS`, `BR_ALINEAMIENTO`, `BR_PERFIL`, `BR_CORREDOR`, `BR_SECCIONES`, `BR_METRADOS`, `BR_MEMBRETES`, `BR_LAYOUTS`, `BR_PLOTEO` | Abre la pestaña 0 a 9 |
| `BR_ACCION` | Ejecuta una acción por el nombre de su botón (p. ej. `BR_ACCION btnCrearTin`) |
| `PLOTMEMB` | Abre la pestaña de membretes |
| `BIM_ROMS_LICENCIA` | Activa o renueva la licencia |
| `BR_CINTA` | Vuelve a crear la pestaña de cinta y el menú |

## Desinstalar

Doble clic en **`Desinstalar_BIM_ROMS_C3D.bat`**. La licencia se conserva.
