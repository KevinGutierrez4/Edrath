# Arte candidato · Fase 2 · v001

Dirección: ART_DIRECTION.md, Version 1, Status PENDING. Ningún recurso se considera definitivo o aprobado.

| Archivo | Tipo/estado | Tamaño | SHA-256 | Procedencia |
|---|---|---|---|---|
| `ArtDirection/candidates/Phase2_v001/character_directions_source.png` | hoja / candidate | 1254×1254 | `0550888d53001d8220d7cd3c1afa5d7ef03be4e21ceedc7d07fe82b08e1563bd` | imagegen: herramienta integrada, 2026-10-30; modelo raster no expuesto en el resultado |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_Front.png` | sprite / diagnostic | 96×128 | `8090e3a0cabb794bf2f27e1dac5a2a8d093309fe95ec42f93c87aac40195c559` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_FrontLeft.png` | sprite / diagnostic | 96×128 | `d8c496a670f17a6d4ca49252494aa25ffe7b68f60a132e3e9a1df9e625eacc8c` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_Left.png` | sprite / diagnostic | 96×128 | `47d5f17d4c75033e641fec67eb1d5a84c514386237c095b1ed67076bcc6636aa` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_BackLeft.png` | sprite / diagnostic | 96×128 | `3e587ce0254a29a680a5bd556a8266a952ea1d5f1abe27436e137f20da7e7d70` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_Back.png` | sprite / diagnostic | 96×128 | `91723b72826af00bdc46e12c9fda9027072bf3f14b4c3529656fc33e13b071d4` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_BackRight.png` | sprite / diagnostic | 96×128 | `6ce93841004d1035f6d3ce7821e4ba11885324ebb8bdb7982039668f3f05281e` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_Right.png` | sprite / diagnostic | 96×128 | `e2c6b8621c1e06482612cd3a364bf6e885260438fe906684e5427bf513863f27` | recorte, normalización y paleta en Unity Editor desde la hoja original |
| `Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_FrontRight.png` | sprite / diagnostic | 96×128 | `e1345b445b8b30fc18f4de6d78403f7049ee85a4039f883d7ed71ddf1d439553` | recorte, normalización y paleta en Unity Editor desde la hoja original |

Prompt exacto: `ArtDirection/candidates/Phase2_v001/GenerationPrompt.txt`; SHA-256 `0d726ccf54b0ae02ca91e553892468ca74969589f088b7e681d9cd837411e7f7`.

Normalización: `Assets/Game/Scripts/Editor/PhaseTwoPixelArtTasks.cs`; SHA-256 `15b66d6274bda821ed6d145265e923d307f34ca12634062c009894678cb09b8d`.

El original de la sesión del generador se conserva en `C:/Users/Kevin/.codex/generated_images/01a18afa-d047-7331-9975-f271f5065806/exec-5d4425b1-0872-49e6-baa9-607feb4118be.png`; su copia de proyecto coincide. No se ejecutaron motores externos ni se instalaron paquetes.

## Continuación v002 — 2026-10-30

La sección anterior conserva el registro histórico de v001. El usuario aprobó visualmente ese candidato para continuar su desarrollo. `ART_DIRECTION.md`, Version 2, Status LOCKED se limita a su identidad y paleta de prototipo; no aprueba automáticamente las nuevas animaciones ni define la apariencia canónica.

- Referencia: `ArtDirection/anchors/Protagonist_v001_pixel_anchor.png`, compuesta con los ocho PNG v001 sin redibujarlos.
- Fuentes de poses: `ArtDirection/candidates/Phase2Motion_v002/{Walk_A_corrected,Walk_B,Run_A,Run_B}_source.png`, generadas con image_gen y la referencia común. Motor raster/modelo exacto no expuesto por la herramienta. No se usó una API key ni se instalaron dependencias.
- `pose_guide_source.png` es una guía diagnóstica, no recurso del juego. `Walk_A_source.png` original fue descartado por orientación incorrecta del perfil izquierdo; su corrección se conserva por separado.
- `Tools/Art/BuildPixelMotionSheets.cjs` produce 192 PNG de 160×160 y 24 ciclos. Respeta la paleta existente y copia la cabeza original píxel a píxel. `motion_frames.json` contiene SHA-256 y procedencia por fotograma, registro de cabeza y reserva de margen.
- Reposo deriva de los píxeles originales; locomoción usa las poses generadas normalizadas. No se han creado variantes cosméticas. El intento anterior de recortes queda archivado en `discarded_cutout_frames`, `rig_pass01` y los archivos de revisión sin `/final/`; no está referenciado en la escena animada.
- Recursos candidatos: `Assets/Game/Art/Phase2PixelMotion/MotionFrames/`, 24 clips, controller y `PixelMotion.asset`. Estado: prototipo verificado técnicamente, pendiente de revisión humana de las animaciones.
- Galería vigente: `ArtDirection/review/Phase2Motion_v002.html`; APNG vigentes en `Phase2Motion_v002/final/`. Informe: `Docs/Phase2/PixelArt/Motion_v002/Report.md`. Integridad y trazabilidad: `Docs/Verification/Phase2PixelMotion/Integrity.json` y `EvidenceIndex.json`.

No se sobrescriben la hoja original, los ocho sprites ni la escena v001. Los hashes se comprueban contra el respaldo de esta etapa. Ninguna validación automática se considera una aprobación artística humana.
