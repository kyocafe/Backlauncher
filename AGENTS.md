# Backlauncher — instrucciones de mantenimiento

Lee [docs/ESTADO_PROYECTO.md](docs/ESTADO_PROYECTO.md) antes de editar. Trabaja en esta raíz. El código usa C# 5, WPF y .NET Framework 4.8 en Windows 10/11. Compila con `Build.ps1`, sin NuGet ni proyecto web. Documenta el uso de la aplicación en inglés y mantén estas notas de continuidad en español.

- Conserva el diseño oscuro, el acento celeste y las fuentes predeterminadas Georgia para títulos y Segoe UI para la interfaz. Respeta las preferencias de apariencia que ya estén guardadas.
- Usa datos sintéticos para probar. La biblioteca, preferencias, copias de respaldo y portadas del usuario residen en `data/` y `covers/` junto al ejecutable. Mantén la escritura segura y la validación de rutas de portadas y ZIP.
- No bloquees la interfaz con red o decodificación. Conserva la cancelación y la liberación de imágenes. No fuerces la recolección de basura en el funcionamiento normal.
- En las opciones de lanzamiento, la búsqueda Steam cambia únicamente el App ID. En New entry, conserva Title, Media y los avisos o errores necesarios.
- Ejecuta `Test.ps1` antes de preparar una distribución. Las pruebas usan carpetas temporales y HTTP local. Mantén las listas explícitas de fuentes en `Build.ps1` cuando agregues un archivo.
- Conserva la versión del ensamblado hasta indicación del mantenedor. Publica, añade un remoto o sube commits únicamente por indicación explícita.
