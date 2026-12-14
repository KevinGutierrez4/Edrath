# Edrath: El Último Mandato — dirección artística del prototipo

Status: LOCKED
Version: 2
Fecha: 2026-10-30 (America/La_Paz)

La dirección general procede del GDD v3 y del pedido «Dirección artística Pixel Art — Trabajo limitado a la Fase 2». El usuario revisó v001 y aprobó expresamente el candidato para continuar su desarrollo. LOCKED se limita a su identidad visual y paleta en este prototipo; no fija un protagonista canónico definitivo ni aprueba arte de otras fases. No se cambia el GDD. Los nuevos ciclos deben conservar cabello, rostro, ropa, proporciones y los mismos 32 colores.

## Alcance

Protagonista provisional y prueba aislada de presentación en la cámara perspectiva trasera existente. Suelo XZ, altura Y, CharacterController e Input System actuales. No hay cámara orbital ni cambio a física 2D. La sala gris existente sirve como entorno de medición: no se producen escenarios, enemigos, armas, interfaz final, partículas ni Veldrath.

## STYLE PREAMBLE

Detailed, deliberately authored-looking 2D pixel art for a dark-fantasy action RPG, rendered as directional sprites in a three-dimensional world. Muted forest greens, cool slate greys and earthy browns; readable silhouettes and restrained contrast, with highlights reserved for expression and visual readability. Crisp square pixel clusters, selective dark outlines, compact material shading and no photorealism, no smooth painted gradients, no glossy 3D rendering. Characters remain expressive and distinct from the background. The current behind-the-character perspective camera is retained.

## Motor de generación y preparación

- Exploración: herramienta integrada image_gen mediante skill imagegen, sin API key adicional ni instalaciones. Su resultado original se conserva y se mide; no se asume resolución ni paleta exacta.
- codex-visual aporta control de estilo, hojas, separación entre candidato y aprobado y comprobaciones. Su ejecutor CLI ha fallado en este entorno con «Could not find home directory»; no se declara operativo.
- Ensayo técnico v001: normalización de celdas y paleta en el Editor. v002: registro de poses generadas mediante Node ya instalado, cabeza original conservada y respiración derivada de los píxeles aprobados; importación Single nativa. No se usa el proveedor de Sprite Editor ni se instala com.unity.2d.sprite.
- ArtDirection/candidates/ conserva originales, prompt y trazabilidad. Assets/Game/Art/Phase2PixelProbe/ queda reservado a derivados de diagnóstico para una escena aislada; no son recursos finales aprobados.
- Registro de procedencia y SHA-256. El candidato v001 aprobado por el usuario es la referencia de identidad. Las nuevas animaciones siguen sujetas a revisión; no se consideran recursos definitivos ni shipped.

## Métricas propuestas

- Pantalla de referencia: 1920×1080, 16:9; comparación adicional 1280×960, 2560×1080 y 900×1600.
- v001 conservado: ocho PNG de 96×128. v002 añade margen transparente para la zancada: lienzo 160×160, cuerpo de referencia 116 píxeles, pivote (80,20), PPU 64, Point, sin mipmaps, sin compresión y alpha binario. El margen no aumenta el detalle del personaje.
- Altura física 1,8 heredada del controlador, sin alterar sus parámetros. La escala de la presentación se aproxima a esa altura con texeles proyectados enteros; la cápsula conserva su tamaño exacto.
- Reposo, caminar y correr: ocho fotogramas por ciclo y ocho direcciones (192 PNG, 24 clips). Ataque/esquiva/daño/muerte y personalización siguen pendientes.
- v002 usa un plano de sprite paralelo al plano de imagen para evitar compresión vertical y píxeles trapezoidales. Selección de vista por orientación relativa cámara/actor, con histéresis angular. Solo el hijo visual ajusta orientación, escala y anclaje a píxeles; raíz y cámara conservan sus escritores existentes.
- Cuadrícula del mundo en v002: altura lógica de referencia 540, anchura derivada del aspecto, RenderTexture Point sin MSAA y ampliación entera centrada. 1920×1080 usa 960×540 ampliado ×2. Se permiten bandas para conservar texeles enteros; la interfaz de diagnóstico existente mantiene su resolución independiente.
- La cuantización de escala puede producir un salto de tamaño al cruzar un múltiplo entero durante acercamientos fuertes de cámara. No se promete suavidad continua y píxel de fuente entero simultáneamente. Se evalúa este compromiso en el prototipo antes de generalizarlo.

## Palette

Paleta candidata de 32 colores; cada material usa un subconjunto. Alpha 0 no cuenta como color. Los tonos de piel y ropa del muñeco de ensayo no son opciones canónicas ni una apariencia definitiva. Los acentos de magia/maldición se reservan en la guía, sin implementar efectos.

| role | hex | usage |
|---|---|---|
| ink-0 | #11151D | contorno profundo |
| ink-1 | #1E242B | sombra fría |
| ink-2 | #303940 | sombra de material |
| ink-3 | #4B555B | borde iluminado |
| stone-0 | #66716F | neutral medio |
| stone-1 | #8A958A | neutral claro |
| stone-2 | #B1BBA4 | luz tenue |
| stone-3 | #D9DFC4 | luz máxima puntual |
| forest-0 | #172A25 | verde profundo |
| forest-1 | #284235 | verde de sombra |
| forest-2 | #3F5B42 | verde medio |
| forest-3 | #64805A | verde iluminado |
| earth-0 | #2A2324 | tierra profunda |
| earth-1 | #45352D | cuero oscuro |
| earth-2 | #674B38 | cuero medio |
| earth-3 | #916C49 | cuero iluminado |
| skin-0 | #704B43 | muestra provisional de sombra |
| skin-1 | #A8755F | muestra provisional media |
| skin-2 | #CEA184 | muestra provisional de luz |
| skin-3 | #EDC8A0 | muestra provisional de brillo |
| cloth-0 | #273743 | tela fría oscura |
| cloth-1 | #3C5362 | tela fría media |
| cloth-2 | #607A85 | tela fría clara |
| cloth-3 | #93AAAC | borde frío |
| magic-0 | #283F4C | acento reservado |
| magic-1 | #417886 | acento reservado |
| magic-2 | #71B5AE | acento reservado |
| magic-3 | #BCE0C5 | acento reservado |
| curse-0 | #2C203C | acento reservado |
| curse-1 | #523252 | acento reservado |
| curse-2 | #8A5279 | acento reservado |
| curse-3 | #C78DAB | acento reservado |

## Animación, iluminación y consistencia

Animación v002 por fotogramas con pies registrados, sin interpolación bilineal ni desplazamiento de raíz por el Animator. Un puente lee la velocidad real del motor y dirige un reloj de presentación compartido entre vistas. Reposo nominal 5 fps; caminar 10 y correr 14, con cadencia de locomoción proporcional a velocidad real. Son parámetros de presentación, no estadísticas de juego. Las futuras capas de cabello/ropa/accesorios deberán compartir lienzo, pivote y calendario; no se crean variantes ahora.

La luz pintada del sprite debe ser suave y compatible con la luz dominante de la escena; no hornear sombras negras ni brillos direccionales fuertes. Se conserva material unlit de transparencia recortada para juzgar el color. v002 añade una sombra de contacto sobre la superficie detectada, con tinta de la paleta y alpha por bandas. Normales y respuesta del personaje a luces 3D quedan pendientes.

Mantener la profundidad de escenarios 3D estilizados y la jerarquía de valores. La base sombría solicitada no elimina los contrastes y acentos regionales del GDD. Enemigos, objetos e interfaz se regirán por esta guía cuando llegue su fase; no se producen ahora.

## Configuración recomendada, pendiente de verificación visual

URP 3D existente, Cinemachine existente, texturas Point/Clamp sin compresión ni mipmaps para el personaje de prueba. No usar PixelPerfectCamera como sustituto de la cámara perspectiva. Evitar TAA/FXAA, motion blur, profundidad de campo y bloom intenso durante la evaluación de nitidez; no cambiar los assets URP globales para este ensayo.

La escena de evaluación debe ser independiente de Boot/MainMenu/PrototypeRoom. No añadirla al flujo de juego ni a Build Settings. Verificar referencias, única entrada, movimiento, oclusión y cuatro aspectos; conservar todas las implementaciones previas.
