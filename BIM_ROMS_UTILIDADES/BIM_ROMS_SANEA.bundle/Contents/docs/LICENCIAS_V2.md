# Licencias v2 · BIM_ROMS_SANEA

**Autor:** Ing. Ronald Octavio Muro Sandoval · CIP 292149 · BIM_ROMS | HMX Ingeniería & Capacitación · Tel. 906490045 · Chiclayo

## Por qué se cambió

La versión anterior incrustaba la clave privada (`BimRoms.clave.pem`) dentro de la DLL que se entrega al cliente. El botón **«Activar este equipo»** usaba esa clave para firmar la licencia en el propio PC del cliente. Cualquiera que abriera la DLL podía sacar la clave y fabricar licencias permanentes.

## Cómo funciona ahora

| Dónde | Qué tiene | Qué puede hacer |
|---|---|---|
| Plugin (cliente) | Solo la **clave pública** (`Licencias/LicenciaSegura.cs`) | **Verificar** licencias. No puede crearlas. |
| Generador v2 (solo usted) | Clave **privada cifrada** (AES-256, frase de paso) | **Firmar** licencias. |

- El código tiene esta forma: `ROMS2-<datos>.<firma RSA-3072 SHA-256>`.
- Los datos incluyen producto, cliente, ID del equipo, plan, emisión, vencimiento y número de serie. Si alguien cambia un solo carácter, la firma deja de valer.
- Planes: `D1`–`D30` (días de prueba), `M1`–`M120` (meses) y `P` (permanente).
- Si la fecha del PC retrocede más de un día, la licencia se bloquea hasta que se corrija.
- El ID de equipo es el mismo que antes (`LicenciaCore.IdEquipo`), así que los clientes no tienen que enviarlo de nuevo.
- El cliente puede pegar el mensaje de WhatsApp completo. El plugin extrae el código solo, aunque venga partido en varias líneas.

## Migración, paso a paso (una sola vez)

1. **Compile el generador** en su PC:
   ```bat
   cd GeneradorLicenciasV2
   dotnet build -c Release
   ```
2. **Pestaña 1 · Claves → «Crear par de claves NUEVO».**
   - Use una frase de paso de 14 caracteres o más, con palabras. No use su DNI.
   - La clave queda cifrada en `Documentos\BIM_ROMS_ADMIN_LICENCIAS_V2\CLAVE_PRIVADA_V2_CIFRADA.pem`.
   - **Haga copia del .pem y anote la frase en un lugar seguro.** Sin ellos no podrá emitir más licencias.
3. **«Copiar bloque»** y péguelo en `Licencias/LicenciaSegura.cs`, en lugar de las dos líneas `ClavePublicaModulo` y `ClavePublicaExponente`.
4. **En el proyecto SANEA:**
   - Copie `Licencias/LicenciaSegura.cs` y reemplace `App.cs` e `Interfaz/Ventanas.cs` por los de `ParchesSanea/`.
   - En el `.csproj` de SANEA, **borre** la línea `EmbeddedResource … BimRoms.clave.pem`.
   - Borre también el archivo `.pem` antiguo de la carpeta del proyecto.
   - Recompile para 2024–2027.
5. **Pestaña 3 · Reemitir lote:** elija el registro del generador antiguo.
   - Se crea un `.lic` y un mensaje de WhatsApp por cada equipo **vigente**, con la misma fecha de vencimiento.
   - Las licencias vencidas no se reemiten.
6. **Envíe** a cada cliente el plugin nuevo y su código.
   - El cliente escribe `ROMS_LICENCIA`, pega el código y pulsa «Activar con código».
   - Las licencias antiguas aparecen como *«formato antiguo: solicite la reemisión gratuita»*.
7. **Retire** el generador antiguo y `CLAVE_PRIVADA_BIM_ROMS.pem`.
   - Esa clave debe considerarse **comprometida**: estuvo dentro de DLL entregadas.

> Hasta que pegue la clave pública (paso 3), el plugin muestra *«Plugin sin clave pública configurada»* y no acepta ninguna licencia. Así no se puede distribuir por error un plugin que acepte cualquier firma.

## Emitir una licencia nueva (uso diario)

1. El cliente ejecuta `ROMS_ID` y le envía su ID.
2. En el Generador v2:
   - Pestaña 1: desbloquee la clave con su frase.
   - Pestaña 2: escriba cliente, ID y plan, y pulse **Generar código**.
   - Pulse **Copiar mensaje WhatsApp** y envíelo.
3. Todo queda registrado en `REGISTRO_LICENCIAS_V2.csv`.

## Qué se probó

- **10 pruebas automáticas** (`GeneradorLicenciasV2/PruebasLicencia.cs`, carpeta interna), con un par de claves temporal que se borra al terminar:
  - código válido en su equipo;
  - rechazo en otro equipo;
  - rechazo de código alterado (por ejemplo, cambiar el plan a permanente);
  - rechazo de firma hecha con otra clave;
  - licencia vencida y licencia permanente;
  - formato antiguo y reloj atrasado;
  - plugin sin clave pública;
  - frase de paso débil y clave cifrada;
  - reemisión en lote.
- La ventana de licencia compila para **2024, 2025, 2026 y 2027**.
- **No se ha probado dentro de AutoCAD/Civil 3D.**
