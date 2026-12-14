# Ampliación autorizada del prototipo: acciones y cosméticos v003

La autorización del 4 de noviembre de 2026 permite variantes conservadoras y nuevas animaciones sin alterar el aspecto predeterminado ni los archivos v002. `ART_DIRECTION.md` y sus 32 colores siguen intactos. Esta ampliación no redefine la identidad aprobada.

- Cuatro hojas independientes creadas con la herramienta integrada `image_gen.imagegen`: ataque sin arma, paso evasivo, reacción a daño y caída/muerte sin violencia gráfica. Cada acción tiene ocho vistas.
- Los originales, prompts exactos y SHA-256 están en `candidates/Phase2Actions_v003/`. La importación produce 256 PNG de 160×160, alfa binario, PPU 64, pivote (80,20), Point, sin mipmaps ni compresión.
- El primer fotograma copia el reposo v002 aprobado. Ataque/esquiva/daño regresan a ese reposo; muerte retiene su pose final. El nuevo controlador referencia los 24 clips v002 originales junto con 32 clips adicionales. No se reescriben los originales.
- La revisión de siluetas detectó recortes en la extracción por filas fijas. `registration_pass2/` conserva la derivación corregida mediante componentes completos por columna. El primer pase y su manifiesto se conservaron en `.phase-backups/Phase2ActionRegistration_20261104_Pass1/` antes de reemplazar derivados.
- La personalización es una capa opcional en memoria: variantes discretas de piel, rasgos, cabello recogido/corto, color de cabello, ojos, ropa y broche/cinta. Usa exclusivamente colores de la paleta bloqueada. No escribe PNG ni cambia estadísticas. La selección predeterminada devuelve los objetos Sprite originales. Cabello/rasgos se registran respecto a la pose mostrada; no constituyen nuevos personajes.
- La marca se selecciona y conserva como dato de creación; no aparece en gameplay ni adelanta la introducción o la Fase 5. Las voces son tres timbres no verbales sintetizados para el prototipo, sin grabaciones de actores ni dependencias nuevas.

Estos recursos están habilitados para la revisión del prototipo dentro de la autorización vigente. No se registra aprobación artística humana ni estado de recurso definitivo/shipped. La herramienta Python del skill `art-asset-registry` no está disponible en este entorno; no se declara ejecutada. La trazabilidad real se conserva en los manifiestos JSON y respaldos verificados del proyecto.
