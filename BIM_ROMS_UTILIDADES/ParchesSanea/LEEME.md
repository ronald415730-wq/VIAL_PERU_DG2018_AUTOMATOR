# Parche para SANEA: ventana de opciones legible (BR_TOPO | Configuración global)

Archivo: `Interfaz/Ventanas.cs`. Es una copia corregida del `Ventanas.cs` de SANEA que está en Drive.

**Problema:** en la ventana "BIM_ROMS_SANEA - BR_TOPO | Configuración global", los desplegables (decimales de coordenadas, de hectáreas y de segundos, y método predeterminado) se veían en blanco: texto blanco sobre fondo blanco.

**Causa:** `FormOpciones.Lista` creaba un `ComboBox` con `DropDownList` y `BackColor` oscuro. Con los estilos visuales de Windows, WinForms ignora `BackColor` en ese modo y pinta la caja en blanco, mientras el texto sigue siendo claro.

**Cambios:**

1. `Estilo.ComboOscuro(...)` dibuja la caja y los ítems a mano (`OwnerDrawFixed`): fondo oscuro, texto claro y el ítem seleccionado en color teal. `FormOpciones.Lista` ya lo usa, así que **todas** las ventanas de opciones de SANEA quedan corregidas, no solo la de BR_TOPO.
2. **Transparencia de la ventana:** un deslizador nuevo, junto a Aceptar y Cancelar, permite ver el dibujo detrás de la ventana mientras se configura (de 0 a 60 %).
3. `FormOpciones.Deslizador(clave, etiqueta, min, max, valor, unidad)` sirve para opciones numéricas, por ejemplo la transparencia del sombreado. Se lee con `D(clave, …)`.

**Cómo aplicarlo:** reemplace `C:\BIM_ROMS_UTILIDADES\Interfaz\Ventanas.cs` (o la ruta donde lo tenga) por este archivo y vuelva a compilar SANEA. El resto del archivo no cambió.

> ⚠ En este mismo archivo, `VentanaLicencia` lee el recurso `BimRoms.clave.pem` y genera el código de activación **en el equipo del cliente**. Eso significa que la clave privada viaja dentro de la DLL. Vea la sección de seguridad en `docs/INTEGRAR_EN_SANEA.md`. Ese código no se cambió aquí, para no romper las licencias ya emitidas: hay que rediseñarlo con usted.

## Licencias v2 (clave privada fuera del plugin)

- `App.cs` (en el Drive privado, no en este repo público) e `Interfaz/Ventanas.cs` usan ahora `Licencias/LicenciaSegura.cs`, que solo verifica con la clave pública.
- Se eliminó el botón «Activar este equipo» con contraseña DNI_PLAN: firmaba licencias dentro del plugin con la clave privada incrustada.
- «Desactivar este equipo» ya compila en 2024 (net48 no admite `File.Move` con 3 argumentos).
- Pasos de migración: `docs/LICENCIAS_V2.md`.
