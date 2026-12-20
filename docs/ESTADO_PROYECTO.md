# Estado de Backlauncher

Base para la primera publicación en GitHub. Versión del ejecutable 1.2.0.0. Compila con el compilador de .NET Framework incluido en Windows y librerías WPF. Las pruebas funcionales se compilan con la aplicación y se ejecutan con argumentos de prueba en carpetas aisladas.

## Dónde hacer cambios

| Archivo | Responsabilidad |
| --- | --- |
| `Backlauncher.cs` | Modelo, persistencia, reglas de lanzamiento, List y Covers, formularios y entrada de la aplicación |
| `OptionsFeatures.cs`, `SettingsExtras.cs`, `Colors.cs`, `Fonts.cs` | Opciones, diseño por vista, etiquetas, paleta y fuentes |
| `CoverPicker.cs`, `GameCovers.cs`, `SteamSearch.cs`, `EntrySearch.cs` | Búsquedas y catálogos, índice persistente de Libretro y preparación de entradas |
| `CoverFraming.cs`, `CustomBackground.cs`, `GroupFlowPanel.cs` | Encuadre, carga diferida, imágenes de fondo y distribución de portadas |
| `LibraryTools.cs`, `PortableData.cs`, `Playlist.cs` | Importación y exportación, almacenamiento portátil y playlists |

List permite elegir qué campos llevan etiqueta, ajustar el tamaño y la opacidad de sus fondos y configurar la separación vertical entre filas. El contraste de una etiqueta translúcida toma como referencia el color de superficie de List. Las preferencias anteriores conservan sus valores y estilo inicial.

## Compilar, probar y preparar el ZIP

```powershell
.\Build.ps1
.\Test.ps1 -ExecutablePath .\Backlauncher.exe
.\Package.ps1 -ExecutablePath .\Backlauncher.exe
```

El ZIP resultante es `dist/Backlauncher-Windows.zip`. Contiene el EXE y el README. Adjunta ese archivo a la release con la etiqueta `v1.2.0.0`. GitHub genera sus propios archivos de código fuente.

Deja `Repository.txt` vacío hasta conocer la URL pública definitiva. Si lo rellenas, vuelve a compilar, probar y empaquetar porque el texto se incrusta en el ejecutable. Mantén fuera del repositorio los datos portátiles, portadas, archivos compilados e informes de pruebas. Usa una carpeta aislada para validar el ZIP.
