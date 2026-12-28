# Build 296.0 · Notas técnicas / Technical notes

## Qué hay aquí / Repository scope

**ES.** Este repositorio contiene el código del asistente de Windows, la reconstrucción de texturas, el empaquetador, las capturas y las guías. El motor x64 y los componentes EC Play ya compilados se distribuyen en el parche de [Releases](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/tag/v296.0). No es una distribución del código fuente integral del motor ni una copia del juego de SEGA. No basta con clonar el repositorio para jugar.

**EN.** This repository contains the Windows installer source, texture reconstruction, packaging tools, screenshots and guides. The prebuilt x64 engine and EC Play components are delivered in the [Releases patch](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/tag/v296.0). This is not a full engine source distribution or a copy of SEGA's game. Cloning the repository is not enough to play.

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
$setup = '.\HOTD3-PC-Remaster-296-x64.exe'
$expected = 'f955a8973bec71eae5fee53b84f1e2b2bce760bd2872ffa17a845660264eb9e4'
if ((Get-FileHash $setup -Algorithm SHA256).Hash -ne $expected) { throw 'SHA-256' }
node tools/inspect.cjs $setup --files
node tools/inspect.cjs $setup --pc
$payloadHash = '39570a81fd989eeb0ae1ddb4695f20063b7fbd18de3a08d3f0eceb1f297b0362'
node tools/payload.cjs $setup .\local.bin $payloadHash
.\build.ps1 -Payload .\local.bin -Output .\local-setup.exe
node tools/inspect.cjs .\local-setup.exe
```

**ES.** La suma del paquete interno se mantiene. El EXE recompilado no es necesariamente idéntico byte a byte; el compilador clásico incluye metadatos de compilación. Los comandos no reconstruyen el motor. La inspección verifica las entradas del paquete, no sustituye la comprobación de la procedencia del EXE.

**EN.** The internal payload checksum stays the same. A local EXE is not necessarily byte-identical because the classic compiler includes build metadata. These commands do not rebuild the engine. Inspecting the package index does not establish the provenance of the executable.

## Línea de comandos / Command line

```powershell
$setup = '.\HOTD3-PC-Remaster-296-x64.exe'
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

## Pruebas / Testing

**ES.** Se probó la edición europea con datos limpios reconstruidos a partir de una instalación y sus respaldos, y con una instalación previamente modificada. Se compararon las 624 huellas antes y después. Se comprobó el rechazo de una carpeta incorrecta, de destinos existentes y del directorio original. También se interrumpió la creación HD al 43 % para comprobar la limpieza. Se verificaron los gráficos de 26 trofeos y el inicio en español e inglés. En ambos perfiles, el motor recorrió 1.038 fotogramas, abrió 18 paneles de pausa, conservó la partida y reanudó el disparo. No se repitió la campaña completa ni una partida de dos cuentas por Internet para esta entrega.

**EN.** Tested on European PC data reconstructed from an installation and its original backups, and on a previously modified installation. All 624 checksums were compared before and after. An invalid game folder, existing destinations and the original directory were rejected. A full install was cancelled at 43% to verify cleanup. All 26 trophy graphics and the English and Spanish home menus were checked. Both presets ran a 1,038-frame game test covering 18 pause panels, preserved state, resume and firing. A complete campaign replay and a two-account Internet session were not repeated for this release.

### Herramientas de empaquetado / Publisher tools

`tools/data.cjs` prepara las diferencias a partir de dos conjuntos locales de datos. `tools/recipe.cjs` guarda posiciones de archivos y metadatos numéricos, no imágenes. `tools/package.cjs` ensambla una lista cerrada de componentes previamente revisados. Estas utilidades requieren archivos de trabajo del mantenedor, que no se distribuyen en el repositorio.

`tools/data.cjs` calculates differences between two local data sets. `tools/recipe.cjs` stores file locations and numerical metadata, not images. `tools/package.cjs` assembles an explicit allow-list of reviewed components. These publishing tools require maintainer inputs that are not distributed in this repository.
