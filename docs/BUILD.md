# Build 297.0 · Notas técnicas / Technical notes

## Qué hay aquí / Repository scope

**ES.** Este repositorio contiene el código del asistente de Windows, la reconstrucción de texturas, el empaquetador, las capturas y las guías. El motor x64 y los componentes EC Play ya compilados se distribuyen en el parche de [Releases](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/tag/v297.0). No es una distribución del código fuente integral del motor ni una copia del juego de SEGA. No basta con clonar el repositorio para jugar.

**EN.** This repository contains the Windows installer source, texture reconstruction, packaging tools, screenshots and guides. The prebuilt x64 engine and EC Play components are delivered in the [Releases patch](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/tag/v297.0). This is not a full engine source distribution or a copy of SEGA's game. Cloning the repository is not enough to play.

## Datos / Data

| Componente / Component | Tratamiento / Handling |
|---|---|
| `exe/hod3pc.exe` | Se valida la cabecera x86, sin copiarlo, ejecutarlo ni cambiarlo. / The x86 header is checked; the old executable is never copied, executed or modified. |
| 624 archivos / files | Se cotejan huellas SHA-256 de los datos europeos. / SHA-256 matched against European PC data: 19 × fs, 22 × fs2, 576 × media, 7 × mvi. |
| `SPR.AFS`, 6 × `tex_*.zip` | Diferencias por sectores o bytes, con verificación del resultado. / Sector- or byte-based differences with verified outputs. |
| Logo y título / Logo and title | Dos diferencias respecto a las entradas de la copia local. / Two additional differences against the user's local archives. |
| Portada y trofeos / Cover and trophies | Fondo local opcional `bk.BMP`, grupos de sprites en `SPR.AFS`. / Optional local `bk.BMP` and sprite groups in `SPR.AFS`. |
| HD | 1,527 scenery entries, 228 UI textures, 29 weapon textures. / 1.527 entradas de escenario, 228 texturas de interfaz y 29 de arma. |
| DirectX | Con permiso, descarga directa del [paquete de Microsoft](https://www.nuget.org/packages/Microsoft.DXSDK.D3DX/9.29.952.8), verificación del paquete y de las DLL. / Opt-in Microsoft download with package and DLL checksums. |

**ES.** Para la edición HD, los filtros locales amplían con interpolación cúbica limitada, respetan el alfa y conservan los niveles comprimidos originales cuando corresponde. No se incluyen modelos de IA ni el paquete privado de texturas HD. No se recopilan credenciales de juego en el instalador. Al cancelar, el asistente elimina únicamente sus propios archivos en la carpeta temporal de esa ejecución. Para desinstalar, conserva primero tus partidas y quita solo la carpeta nueva.

**EN.** In HD mode, local filters use clamped cubic interpolation, account for alpha coverage and retain original compressed levels where appropriate. No AI models or private HD texture pack are bundled. The installer does not collect game credentials. Cancelling removes only the staging files created by the current run. To uninstall, back up your saves and remove only the new folder.

## Inspección y recompilación / Inspection and rebuild

**ES.** Para jugar no necesitas estas herramientas. Para inspeccionar sin ejecutar el instalador, usa Node.js 24 o posterior. Para recompilar el asistente, usa PowerShell en Windows x64 con .NET Framework 4.8 y el compilador de Framework64. Guarda el EXE oficial en el directorio de trabajo y verifica primero la suma publicada. Usa nombres de archivo de salida nuevos.

**EN.** Players do not need these tools. To inspect without running the installer, use Node.js 24 or later. To rebuild the installer use PowerShell on x64 Windows with .NET Framework 4.8 and the Framework64 compiler. Place the release EXE in the working directory and verify the published checksum first. Use fresh output filenames.

```powershell
$setup = '.\HOTD3-PC-Remaster-297-x64.exe'
$expected = 'acecbec0c4052da013a2f213cd2a3df36ca14cfca67b5024ac2afed3a62c42f2'
if ((Get-FileHash $setup -Algorithm SHA256).Hash -ne $expected) { throw 'SHA-256' }
node tools/inspect.cjs $setup --files
node tools/inspect.cjs $setup --pc
$payloadHash = '79843ee6a2aa1364628b745cd7119e9ba4fb69a1187ea0a03ca23d5e98054417'
node tools/payload.cjs $setup .\local.bin $payloadHash
.\build.ps1 -Payload .\local.bin -Output .\local-setup.exe
node tools/inspect.cjs .\local-setup.exe
```

**ES.** La suma del paquete interno se mantiene. El EXE recompilado no es necesariamente idéntico byte a byte; el compilador clásico incluye metadatos de compilación. Los comandos no reconstruyen el motor. La inspección verifica las entradas del paquete, no sustituye la comprobación de la procedencia del EXE.

**EN.** The internal payload checksum stays the same. A local EXE is not necessarily byte-identical because the classic compiler includes build metadata. These commands do not rebuild the engine. Inspecting the package index does not establish the provenance of the executable.

## Línea de comandos / Command line

```powershell
$setup = '.\HOTD3-PC-Remaster-297-x64.exe'
$pc = 'D:\SEGA\THE HOUSE OF THE DEAD3_EU'
$out = 'D:\Games\HOTD3 Remaster x64'
& $setup --check --lang es --source $pc | Out-Host
if ($LASTEXITCODE -eq 0) {
    & $setup --install --lang es --source $pc --target $out | Out-Host
}
```

- `--lang es` / `--lang en` · idioma del asistente, menú y subtítulos / setup, menu and subtitle language.
- `--lite` · omite la generación de texturas / skip HD texture generation.
- `--download-dx` · autoriza la descarga opcional / opt in to the Microsoft download.
- `--check` · solo valida los datos originales / verify game data only.
- Códigos / Exit codes: `0` OK, `1` error, `2` cancelado / cancelled, `64` argumentos incompletos / missing arguments.

## Menús y pruebas / Menus and testing

**ES.** La 297 conserva los gráficos del menú en la GPU, reutiliza los rótulos y prepara en segundo plano los textos de opciones y trofeos. La navegación sigue activa durante las transiciones. La frecuencia objetivo de animación se adapta al monitor hasta 144 Hz; en reposo baja a 30 Hz. No modifica la velocidad de la simulación.

**EN.** Build 297 keeps menu graphics on the GPU, reuses labels and prepares settings and trophy text in the background. Navigation remains active during transitions. Menu animation targets the display refresh rate up to 144 Hz and drops to 30 Hz when idle. Gameplay timing is unchanged.

| Cambio de selección / Selection change | Muestras / Samples | 296 | 297 |
|---|---:|---:|---:|
| Inicio / Main menu | 28 | 67.64 ms | 0.16 ms |
| Selector de modo / Mode picker | 12 | 539.04 ms | 3.73 ms |
| Opciones / Settings | 26 | 214.42 ms | 0.14 ms |

**ES.** Medianas de una secuencia automática equivalente en ambas versiones a 3840 × 2160, con D3D9, ventana oculta, sin VSync ni sonido. Se mide el tiempo desde la acción hasta el retorno de `Present`, sin guardar capturas durante la medición. No son FPS de la campaña ni latencia física del monitor. Los resultados pueden variar según el equipo.

**EN.** Medians from the same automated sequence on each build at 3840 × 2160, using D3D9 in a hidden window with VSync and audio off. Timed from input handling until `Present` returned, excluding screenshots. These figures are not gameplay FPS or physical display latency. Results vary by hardware.

**ES.** Instalaciones verificadas: Completa / HD en español y Ligera / PC en inglés, con 624 archivos de origen. Se comprobaron 16 secciones de opciones, cinco idiomas, la rueda, el mando simulado y 60 entradas de teclado y ratón. En ambos perfiles, la prueba de 1.038 fotogramas recorrió 18 paneles de pausa, conservó la partida y reanudó el disparo. No se repitió la campaña completa ni una partida de dos cuentas por Internet para esta entrega.

**EN.** Full / HD in Spanish and Lite / PC in English were installed against 624 source files. Checks covered 16 settings sections, five languages, wheel input, a simulated controller and 60 keyboard and mouse events. On both presets a 1,038-frame test visited 18 pause panels, preserved state, resumed and fired. A complete campaign replay and a two-account Internet session were not repeated for this release.

### Herramientas de empaquetado / Publisher tools

`tools/data.cjs` prepara las diferencias a partir de dos conjuntos locales de datos. `tools/recipe.cjs` guarda posiciones de archivos y metadatos numéricos, no imágenes. `tools/package.cjs` ensambla una lista cerrada de componentes previamente revisados. Estas utilidades requieren archivos de trabajo del mantenedor, que no se distribuyen en el repositorio.

`tools/data.cjs` calculates differences between two local data sets. `tools/recipe.cjs` stores file locations and numerical metadata, not images. `tools/package.cjs` assembles an explicit allow-list of reviewed components. These publishing tools require maintainer inputs that are not distributed in this repository.
