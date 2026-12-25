# Bloc de Notas para Stardew Valley

> [!IMPORTANT]
> **Este mod se ha mudado a [StardewMods](https://github.com/d3lion/StardewMods)**, junto con el resto de mis mods. Las versiones nuevas, desde la 1.1.0, se publican allí. Se instala encima de la que tengas y conserva tus notas.

Un bloc de notas dentro del juego para apuntar objetivos y recordatorios. Se abre desde una libretita en la esquina superior izquierda.

**[⬇ Descargar la última versión](https://github.com/d3lion/StardewBlocNotas/releases/latest)**

## Instalar en Windows

1. Descarga `StardewBlocNotas-1.0.1.zip`.
2. Clic derecho en el ZIP → **Extraer todo**.
3. Abre la carpeta extraída y haz doble clic en **`Instalar.bat`**.

El instalador busca el juego, copia el mod y crea el acceso directo «Stardew Valley (con mods)» en el escritorio. Si no tienes [SMAPI](https://smapi.io), el cargador de mods, lo descarga de su GitHub oficial y lo instala sin preguntar. También funciona desde el código fuente: en ese caso descarga el mod compilado de la última versión.

Si Windows muestra un aviso azul, es porque el instalador no está firmado: **Más información → Ejecutar de todas formas**. Es un script de texto que puedes leer en [`instalador/`](instalador/).

> Juega abriendo `StardewModdingAPI.exe` o el acceso directo «Stardew Valley (con mods)». Desde el ejecutable normal los mods no se cargan. Para abrirlo desde Steam, sigue la [guía de SMAPI](https://smapi.io/install).

### Linux, macOS o instalación manual

Instala [SMAPI](https://smapi.io) y copia la carpeta `archivos/StardewBlocNotas` del ZIP dentro de la carpeta `Mods` del juego. Solo se ha probado en Windows.

## Uso

| Acción | Cómo |
|---|---|
| Abrir | Clic en la libretita o tecla `N` |
| Cerrar | `Esc` o la X |
| Cambiar de página | Flechas `<` `>` o `Re Pág` / `Av Pág` |
| Añadir página | **Nueva** |
| Borrar página | **Borrar** (si tiene texto, pide un segundo clic) |

Las notas se guardan solas y son distintas para cada partida y personaje. Actualizar o quitar el mod no las borra.

## Configuración

Después de abrir el juego una vez con el mod, edita `Mods/StardewBlocNotas/config.json`:

- `AbrirBloc`: tecla para abrirlo (`N`).
- `MostrarIcono`: muestra u oculta la libretita.
- `IconoX`, `IconoY`: posición del icono.

## Requisitos

Stardew Valley 1.6 y SMAPI 4.1 o posterior. Probado con Stardew Valley 1.6.15 y SMAPI 4.5.2.

## Desinstalar

Borra la carpeta `Mods/StardewBlocNotas` del juego.

## Compilar

Con el SDK de .NET, el juego y SMAPI instalados: `dotnet build`. Si no encuentra el juego, indica su carpeta con `-p:GamePath="..."`. `empaquetar.ps1` genera el ZIP.

## Licencia

[MIT](LICENSE). Mod no oficial, sin relación con ConcernedApe.
