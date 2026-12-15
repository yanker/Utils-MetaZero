# MetaZero

**Consulta y limpia metadatos de tus archivos en Windows.** MetaZero es una aplicación de escritorio portable, gratuita y de código abierto. Selecciona un archivo, revisa los metadatos detectados y crea una copia limpia sin modificar el original.

[Descargar MetaZero para Windows](https://yanker.github.io/Utils-MetaZero/) · [Código fuente en GitHub](https://github.com/yanker/Utils-MetaZero) · [Informar de un problema](https://github.com/yanker/Utils-MetaZero/issues)

## Funciones

- Interfaz en español con selector de archivos y arrastrar y soltar.
- Muestra los metadatos detectados que se pueden eliminar mediante ExifTool.
- Permite elegir etiqueta por etiqueta qué eliminar; todo aparece seleccionado por defecto.
- Crea una copia con la selección aplicada; nunca sobrescribe el archivo original.
- Funciona sin instalación y no envía archivos ni metadatos a Internet.
- Diseñada para Windows 10 y 11.

## Formatos

La limpieza está habilitada para **PDF, JPEG/JPG, PNG, WebP, DOC, XLS, PPT, DOCX, XLSX y PPTX**. En otros tipos, la aplicación muestra información básica del sistema de archivos y desactiva la limpieza.

La lista refleja los formatos habilitados por MetaZero; ExifTool reconoce otros formatos que la aplicación todavía no ofrece para limpieza.

### Límites a tener en cuenta

- **PDF:** se limpian los campos de metadatos que ExifTool puede editar. Algunos PDF guardan revisiones incrementales; por eso no se garantiza que los valores anteriores sean irrecuperables mediante análisis forense.
- **Documentos Office:** quitar propiedades no elimina nombres, direcciones u otra información escrita dentro del contenido, comentarios, imágenes o contenido incrustado.
- La copia nueva recibe sus propias fechas del sistema de archivos. Estas fechas no son metadatos internos del documento.
- Comprueba el resultado en el programa que normalmente abre el archivo y conserva el original hasta verificar la copia.

## Descargar y usar

1. Descarga `MetaZero-portable.zip` desde la [página del proyecto](https://yanker.github.io/Utils-MetaZero/).
2. Si Windows marca el ZIP como bloqueado, haz clic derecho sobre él, abre **Propiedades** y selecciona **Desbloquear** antes de descomprimirlo.
3. Como el ejecutable no está firmado digitalmente, Windows SmartScreen podría mostrar una advertencia. Si decides abrirlo, pulsa **Más información** y luego **Ejecutar de todas formas**. Puedes comprobar que el paquete coincide con el publicado comparando la huella SHA-256 de la página con `Get-FileHash .\MetaZero-portable.zip -Algorithm SHA256` en PowerShell.
4. Descomprime el ZIP en una carpeta local o en una memoria USB. No ejecutes MetaZero directamente dentro del ZIP.
5. Abre `MetaZero.exe`, selecciona o arrastra un archivo y revisa la información.
6. Pulsa **Crear copia sin metadatos** y elige dónde guardar el resultado.

El paquete incluye MetaZero, ExifTool y los archivos necesarios para ejecutarlo. No requiere instalar ExifTool por separado ni conexión a Internet.

## Compilar desde el código fuente

Requisitos: Windows, .NET Framework 4.x con el compilador `csc.exe`, PowerShell y la distribución portable oficial de ExifTool para Windows de 64 bits.

Coloca `exiftool.exe` y la carpeta `exiftool_files` en `tools/exiftool/`, y ejecuta:

```powershell
./build.ps1
```

El ejecutable queda en `dist/MetaZero/MetaZero.exe` y el paquete portable en `dist/MetaZero-portable.zip`.

## Privacidad y seguridad

MetaZero procesa los archivos localmente. No incorpora analítica, telemetría, actualizaciones automáticas ni conexión de red. Revisa los metadatos antes de compartir cualquier archivo y verifica la copia limpia: ningún limpiador puede detectar toda la información personal que podría estar escrita o representada en el contenido.

El ejecutable no está firmado digitalmente; Windows SmartScreen podría mostrar una advertencia. Para compilar desde fuentes, revisa el código y utiliza una copia de ExifTool obtenida desde su [sitio oficial](https://exiftool.org/).

## Licencias

El código de MetaZero se publica bajo la [licencia MIT](LICENSE). MIT permite usar, modificar y redistribuir el código, incluso con fines comerciales, siempre que se conserve el aviso de copyright y la licencia.

El ZIP portable también incluye **ExifTool**, que es software de terceros y se distribuye bajo sus propias licencias **GPL o Artistic**. Sus avisos y licencias se incluyen en `tools/exiftool/exiftool_files/`; la licencia MIT de MetaZero no sustituye ni cambia las condiciones de ExifTool.

## Contribuir

Las sugerencias y errores se pueden registrar en [GitHub Issues](https://github.com/yanker/Utils-MetaZero/issues). Al enviar cambios, incluye pasos claros para reproducir los problemas y evita adjuntar archivos con información privada.
