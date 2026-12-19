# CalendarScreenSaver para Windows (sin probar en Windows todavía)

Salvapantallas con los eventos pendientes de hoy: **Trabajo** (rojo, izquierda) y **Personal** (azul, derecha). Los eventos vienen de **Outlook de escritorio** (API COM). Las cuentas de Gmail añadidas a Outlook aparecen como calendarios personales.

## Componentes

- `agenda/Get-Agenda.ps1`: lee los eventos de hoy de Outlook y escribe `%LOCALAPPDATA%\CalendarScreenSaver\agenda.json`.
- `agenda/Install-Task.ps1`: programa `Get-Agenda.ps1` cada 30 minutos con el Programador de tareas.
- `saver/CalendarScreenSaver.cs` y `saver/build.ps1`: el salvapantallas (`.scr`), compilado con el `csc.exe` de .NET Framework que trae Windows.

## Pasos para probar

1. Tener **Outlook de escritorio clásico** instalado y configurado. Añadir Gmail en Outlook si se quiere ver en personal.
2. En PowerShell, desde `windows\agenda`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Get-Agenda.ps1
   ```
   Debe crear `%LOCALAPPDATA%\CalendarScreenSaver\agenda.json` sin errores. Revisar que `work` y `personal` tengan los eventos de hoy.
3. Programar la tarea cada 30 minutos:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\Install-Task.ps1
   ```
4. Compilar el salvapantallas, desde `windows\saver`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```
   Debe generar `CalendarScreenSaver.scr`.
5. Instalar: clic derecho sobre `CalendarScreenSaver.scr` → **Instalar**. Después probarlo con clic derecho → **Probar** (o `CalendarScreenSaver.scr /s`).

## Qué comprobar

- Aparecen los eventos pendientes (los que ya terminaron no salen).
- Trabajo en rojo, personal en azul.
- Cerrar moviendo el ratón o pulsando una tecla.
- Si Outlook no está disponible, el salvapantallas muestra "Outlook no está disponible".

## Pendiente

- La clasificación actual es: trabajo = calendario predeterminado de Outlook; personal = el resto. Si la cuenta de trabajo no es la predeterminada, ajustarla en `Get-Agenda.ps1`.
- La vista previa del salvapantallas (`/p`) no está soportada.
