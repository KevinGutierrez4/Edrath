const fs=require('fs');
const report=`# Cámara libre — implementación y verificación

Estado07-11-2026: implementada y asignada en PrototypeRoom. Editor verificado; segunda ejecución Windows en curso. No se cierra la misión antes de su evidencia final. La build01 no se aprueba como ejecución completa: pasó262 comprobaciones pero su prueba de foco expiró.

## Integración

Se conserva Cinemachine3.1.7, su ThirdPersonFollow y el único CinemachineBrain de actualización manual. ThirdPersonCameraRig adapta la pose; solo el Brain escribe la cámara de salida. El mismo adaptador conserva seguimiento automático anterior y alternativa ortográfica. El motor original sigue siendo el único escritor físico del protagonista. La única diferencia serializada de PrototypeRoom al activar la órbita es la referencia orbitProfile: [preservación exacta](Evidence/orbit-scene-activation-20261107-01/preservation.json).

~~~mermaid
flowchart LR
  Mouse[Ratón / stick derecho] --> Reader[GameplayInputReader: copia privada]
  Reader --> Control[OrbitControl: orden50, cursor y bloqueo]
  Control --> Rig[CameraRig: orden200, modelo angular]
  Rig --> Brain[CinemachineBrain]
  Brain --> Camera[Cámara de salida]
  Reader --> Motor[Controlador100 y motor existentes]
  Camera --> Avatar[PixelMotionAvatar300: ocho vistas]
  Avatar --> Billboard[BillboardY310]
  Billboard --> Clothes[Cosméticos y sockets existentes]
~~~

El asset compartido de Input System conserva sus11 acciones y sus IDs. Solo la copia runtime añade CameraLookDelta y CameraLookStick. El ratón representa grados/píxel; el stick, grados/segundo. El modelo angular es independiente de dispositivos. En modo libre, CameraRelativeMoveFrame usa continuamente la base horizontal renderizada; en seguimiento anterior conserva la base retenida por gesto. Se mantiene el filtro de liberación W+D, normalización diagonal, motor y colisiones originales.

Se reutilizan la selección de ocho vistas, histéresis y fase del avatar, sin un sprite fijo de espaldas. Billboard sigue limitado aY. El modo libre apunta en el rumbo horizontal de la cámara: no incorpora disparo vertical ni altera daño, alcance, pagos, ventanas, cooldowns o reserva de flechas. El apuntado de puntero/stick anterior permanece al recuperar su modo.

## Parámetros

Perfil nuevo: Assets/Game/Data/Camera/ThirdPersonOrbitSettings.asset. El perfil anterior permanece intacto. La interfaz modifica un clon runtime; no escribe preferencias ni el asset al guardar/descansar.

| Parámetro | Valor inicial |
|---|---:|
| Sensibilidad ratón X/Y |0,12/0,12 grados/píxel|
| Velocidad stick X/Y |140/110 grados/s|
| Invertir vertical |No|
| Distancia / altura |6/2,8|
| Pitch inicial / límites |17° / −8°..40°|
| Suavizado angular / máximo |0,08s /360°/s|
| Seguimiento / encuadre |0,18s /0,18s|
| Recuperación tras obstáculo |0,8s|
| Recentrado |Desactivado; configurable, espera2s y90°/s|

El Inspector expone también límites y velocidad de seguimiento. Se mantiene la envolvente del plano cercano y la resolución de colisiones de ThirdPersonFollow. No se añade otro escritor de posición ni se sustituye el sistema de cámara.

## Interfaz, foco y recuperación

Esc/Start abre pausa con cursor libre y acceso a Personalizar/Arsenal existentes. El mundo conserva el cursor capturado y usa el ratón para mirar. El controlador restaura el valor previo de Time.timeScale y de navegación UI al salir, cambiar de modo o descargar escena. Los botones mantenidos se rechazan hasta soltarlos; movimiento y stick de cámara requieren volver a neutro. Se descartan deltas iniciales al recuperar control y HoldOrbit elimina el remanente de suavizado. La pausa cancela una carga no comprometida mediante la API existente, sin pagar ni lanzar.

Se corrigió una fuga confirmada de Submit: South podía activar el botón de descanso seleccionado mientras se manejaba el mundo. EventSystem.sendNavigationEvents se suspende solo durante el control libre y restaura su valor anterior para menús/modos previos. El EventSystem y su puntero permanecen. Negativo0/2 (junto al instrumento de colisión), posterior2/2 y regresión21/21.

Recuperación para revisión: Esc/Start → Seguimiento anterior o Vista ortográfica → Continuar. Volver a Cámara libre no crea otra cámara, controlador, personaje ni arma.

## Errores encontrados y evidencia

| Caso | Causa y resultado |
|---|---|
| Giro al regresar con stick mantenido |0,23° en prueba real; se exige neutro antes de aceptar nueva inclinación. Aisladas posteriores7/7.|
| Pasillo estrecho, falso solapamiento |La primera comprobación usaba DefaultRaycastLayers e incluía el collider del protagonista, capa8 excluida por la máscara real. Cuatro testigos, todos del sujeto; paredes/suelo/techo libres. Se rectificó la prueba, sin modificar física ni ocultar sala.|
| Submit al HUD desde el mundo |Un evento real South produjo un clic de descanso. Navegación mundial bloqueada/restaurada; menús conservan Submit.|
| Ataques desviados en modo libre |La intersección del centro de pantalla con el plano de mano y=1,08, bajo hombro0,35/pitch17°, devolvía(0,95189,0,−0,30644). Cuatro activaciones, cero blancos frontales. Ahora usa el rumbo horizontal renderizado: cuatro impactos reales, uno por arma. Antes0/1; después1/1.|
| Foco Windows, método inicial |El peer lanzado por Node cerró0 pero no produjo callbacks de pérdida/recuperación en el padre. Player262 checks sin errores, timeout y salida2: conservado como no aprobado.|

Windows restringe la activación de ventanas; el primer resultado es compatible con esas restricciones, no demuestra por sí solo qué regla se aplicó. [Documentación primaria de Microsoft](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow). El segundo método lanza el mismo EXE desde el jugador con Process.Start, sin shell, SetForegroundWindow ni inyección de teclas. El cierre requiere callbacks reales y salida nativa del peer; nunca se sustituyen por ApplyApplicationFocus simulado. Este segundo método está pendiente de su resultado Windows al registrar este informe.

## Pruebas ejecutadas

- EditMode actual completo:102/102, [JSON](../Verification/Phase2Billboard/runs/visual-audit-final-edit-20261107-02-forward.json), [XML](../Verification/Phase2Billboard/runs/visual-audit-final-edit-20261107-02-forward.xml).
- PlayMode completo inicial:106/107, único fallo del instrumento de máscara descrito; no se presenta como suite aprobada. Regresión posterior19/19 y final ampliada21/21, [resultado](../Verification/Phase2Billboard/runs/orbit-forward-combat-ui-final-play-20261107-01.json).
- Combate mid-action posterior:1/1, trece acciones con contacto, guardia/parada/contraataque y152 vistas. [Resultado](../Verification/Phase2Billboard/runs/orbit-combat-midpoint-editor-20261107-01.json), [índice152 imágenes](Evidence/orbit-combat-midpoint-review-20261107-01/index.json). Son96 vistas de ataques/especiales,16 de carga,32 de guardia(Idle+prop existente) y8 de trampa(Dodge existente), no152 ataques reales. Los104 renders de ataques/trampa están a fase0,350..0,366. Se revisaron sus19 hojas.
- Matriz160 de movimiento: desarmado/cuatro armas, aspecto original/combinado, ocho rumbos, caminar/correr, yaw0/90 y pitch10/30. Cinco hojas revisadas: [índice](Evidence/orbit-motion-review-20261107-01/index.json).
- Cuatro resoluciones GameView reales:1280×960,1920×1080,2560×1080,900×1600;16 imágenes de equipo y4 de pausa. Se conservan también las regresiones de píxeles lógicos, alfa, sombras y cámaras anteriores.

## Límites y puerta Windows pendiente

En un pasillo extremo la resolución de colisión acerca la cámara y puede recortar al sujeto: no equivale a atravesar una pared ni se oculta geometría para aprobarlo. [Testigo de encuadre comprimido](../Verification/VisualAuditAndCamera/orbit-play-20261107T072810091/passage-90--8.png). La perspectiva y BillboardY conservan su escorzo; ampliación entera del buffer lógico no significa que cada texel de origen tenga idéntica proyección a cualquier inclinación.

Las inspecciones de poses de combate son síncronas y no adelantan tiempo entre sus ocho vistas. Solo se suspende el collider del blanco invisible de ensayo durante la foto; se restaura antes de avanzar y comprobar contactos. La matriz de obstáculos usa colisiones reales por separado. No es una solución que desactive geometría de la sala.

La build02 se generó con cero avisos/errores y está ejecutándose. Pendientes: veredicto nativo completo, foco real del segundo método,80 muestras de movimiento,152 poses de combate y contactos reales en el EXE,16 renders de resolución, seis ventanas de rendimiento/catálogo, reapertura separada de perfil, revisión de imágenes, correspondencia de fuente y cierre documental. El player usa una ventana efectiva1280×720; los otros tamaños nativos se identifican como renders fuera de pantalla. DS4 físico sigue aplazado; los eventos del mando son virtuales. El foco simulado del Editor no se cuenta como prueba de Alt+Tab físico. No Fase4 ni Veldrath.
`;
fs.writeFileSync('Docs/VisualAuditAndCamera/CameraImplementationReport.md',report,'utf8');console.log(JSON.stringify({written:true,state:'Windows02 pending; no false closeout'}));
