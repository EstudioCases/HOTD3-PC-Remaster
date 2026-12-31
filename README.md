# The House of the Dead III · PC Remaster x64

**[Descargar instalador / Download setup · 14.95 MB](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/download/v297.0/HOTD3-PC-Remaster-297-x64.exe)** · [Release 297.0](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/tag/v297.0) · [Español](docs/ES.md) · [English](docs/EN.md)

> **ES** Parche no oficial para quienes tienen la edición europea original de PC. No incluye el juego base.<br>
> **EN** Unofficial patch for owners of the original European PC release. The base game is not included.

| Español | English |
|:---:|:---:|
| [![Inicio en español](docs/img/inicio.png)](docs/img/inicio.png) | [![Main menu in English](docs/img/home.png)](docs/img/home.png) |
| [![Instalador en español](docs/img/setup-es.png)](docs/img/setup-es.png) | [![Installer in English](docs/img/setup-en.png)](docs/img/setup-en.png) |

## Español

**Novedades de la 297:** los menús de inicio, pausa, opciones, trofeos y EC Play responden durante las transiciones. La mira y el resaltado siguen tu selección. La rueda de precisión y el mando permiten recorrer las listas sin saltos involuntarios. Las animaciones se adaptan al monitor hasta 144 Hz, sin cambiar la velocidad del juego.

Instala el remaster **en otra carpeta**. No cambia el juego original, no ejecuta `hod3pc.exe` y no importa partidas ni sesiones privadas. Los gráficos de la instalación HD se reconstruyen en tu equipo a partir de tu copia con filtros clásicos, sin IA. Las imágenes PNG son capturas reales del juego y del instalador.

1. Descarga [HOTD3-PC-Remaster-297-x64.exe](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/download/v297.0/HOTD3-PC-Remaster-297-x64.exe). **No uses “Code → Download ZIP” para instalar**: contiene las fuentes del asistente.
2. Elige **ES**, selecciona la carpeta original que contiene `exe`, `fs`, `fs2`, `media` y `mvi`, y pulsa **Comprobar copia**.
3. Indica un destino nuevo, selecciona **Completa / HD** o **Ligera / PC** y pulsa **Instalar parche**.
4. Pulsa **Jugar**. A partir de entonces, abre `HOTD3Native64.exe` desde la carpeta nueva.

**Si vienes de la 296:** conserva tu carpeta anterior y guarda una copia de `profile`. Usa la instalación original de PC como origen y una carpeta nueva como destino. La 297 no importa el progreso automáticamente.

Incluye campaña con 12 recorridos y cuatro finales, contrarreloj, práctica, cooperativo local, EC Play 2.1, acceso desde el menú y la pausa, y trofeos locales y online. **F3** cambia el idioma del menú y **F4** abre el modo online. No hace falta una cuenta para jugar en local.

[Guía de instalación, controles, salas y problemas frecuentes](docs/ES.md) · [Créditos y licencias](docs/NOTICES.md)

## English

**New in 297:** the main menu, pause screen, settings, trophies and EC Play accept input during transitions. The reticle and highlight follow your selection. Precision scrolling and stick filtering help avoid unintended changes. Menu animations follow the display up to 144 Hz without changing gameplay speed.

Install the remaster **in a separate folder**. Setup leaves your original installation intact, never runs `hod3pc.exe`, and does not import private saves or sign-ins. Full mode rebuilds graphics from your own copy using conventional filters, without AI. The PNG images are actual game and installer screenshots.

1. Download [HOTD3-PC-Remaster-297-x64.exe](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/download/v297.0/HOTD3-PC-Remaster-297-x64.exe). **Do not install from “Code → Download ZIP”**: that contains the installer source.
2. Select **EN**, choose the original folder containing `exe`, `fs`, `fs2`, `media` and `mvi`, and click **Check copy**.
3. Choose a new destination, select **Full / HD** or **Lite / PC**, then click **Install patch**.
4. Select **Play**. Run `HOTD3Native64.exe` in the new folder on subsequent launches.

**Upgrading from 296?** Keep your previous folder and back up `profile`. Select the original PC installation as the source and a new folder as the destination. Build 297 does not import progress automatically.

Includes a campaign with 12 routes and four endings, time attack, practice, local co-op, EC Play 2.1, access from the main and pause menus, and local and online trophies. **F3** changes the menu language and **F4** opens online play. No account is needed to play offline.

[Installation, controls, online rooms and troubleshooting](docs/EN.md) · [Credits and licenses](docs/NOTICES.md)

## Requisitos / Requirements

| | Español | English |
|:--|:--|:--|
| PC | Edición europea instalada, Windows 10/11 x64, .NET Framework 4.8 | Installed European edition, Windows 10/11 x64, .NET Framework 4.8 |
| HD | Reserva 1,5 GB. Reconstruye escenarios, interfaz y escopeta. | Allow 1.5 GB. Rebuilds scenery, UI and shotgun textures. |
| Lite | Reserva 600 MB. Texturas originales y menor carga gráfica. | Allow 600 MB. Original textures and reduced graphics load. |
| DirectX | GPU Direct3D 9 con Shader Model 3.0. Descarga opcional del [componente de Microsoft](https://www.nuget.org/packages/Microsoft.DXSDK.D3DX/9.29.952.8). | Direct3D 9 GPU with Shader Model 3.0. Optional [Microsoft component](https://www.nuget.org/packages/Microsoft.DXSDK.D3DX/9.29.952.8) download. |
| EC Play | Internet, dos cuentas distintas y versiones compatibles para el cooperativo. | Internet, two different accounts and compatible builds for online co-op. |

## Capturas / Screenshots

| Partida / Gameplay | Pausa / Pause | Trofeos / Trophies |
|:---:|:---:|:---:|
| [![Prólogo](docs/img/juego.png)](docs/img/juego.png) | [![Pausa](docs/img/pausa_es.png)](docs/img/pausa_es.png) | [![Trofeos](docs/img/trofeos.png)](docs/img/trofeos.png) |
| [![Prologue](docs/img/game.png)](docs/img/game.png) | [![Pause](docs/img/pause_en.png)](docs/img/pause_en.png) | [![Trophies](docs/img/trophies.png)](docs/img/trophies.png) |

## Verificación / Verification

El instalador no lleva firma digital. Compara el resultado con [SHA256SUMS.txt](https://github.com/EstudioCases/HOTD3-PC-Remaster/releases/download/v297.0/SHA256SUMS.txt).<br>
The installer is unsigned. Compare the result against the release checksum before running it.

```powershell
Get-FileHash .\HOTD3-PC-Remaster-297-x64.exe -Algorithm SHA256
```

```text
acecbec0c4052da013a2f213cd2a3df36ca14cfca67b5024ac2afed3a62c42f2
```

[Detalles técnicos y pruebas / Technical notes and testing](docs/BUILD.md) · [Avisos de terceros / Third-party notices](notices/)

**Proyecto no comercial de Estudio Cases.** Sin afiliación ni respaldo de SEGA. No redistribuyas la carpeta instalada.<br>
**Non-commercial project by Estudio Cases.** Not affiliated with or endorsed by SEGA. Do not redistribute an installed folder.
