"""Create only the six requested, globally discoverable Codex skills. No Unity writes."""
import hashlib,json,pathlib,subprocess,sys
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH');BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208'
DEST=pathlib.Path(r'C:/Users/Kevin/.codex/skills');CREATOR=DEST/'.system/skill-creator/scripts'
CONTEXT=r'''# Contrato VFX de Edrath

## Proyecto y autoridad

Este contexto sólo aplica a `C:/Users/Kevin/EDRARH`, Edrath: El Último Mandato. Antes de una tarea de producción autorizada, leer AGENTS.md, Docs/DevelopmentRoadmap/CurrentTaskState.json, DefinitiveMasterChecklist.md y ToolsLibrary/PhaseToolsMatrix.md; localizar el GDD v3 enlazado. Resolver el alcance desde la solicitud vigente, sin rehacer fases por un informe antiguo. Una skill no inicia una fase ni autoriza producción, instalaciones o consumo de servicios.

Base comprobada el 8 diciembre 2026: Unity6000.5.5f1, URP17.5.0, Shader Graph17.5.0, Cinemachine3.1.7, Windows y color lineal. Cartoon FX Remaster Free R1.5.1 está en Assets/JMO Assets/Cartoon FX Remaster. Shuriken es un módulo instalado. VFX Graph no figura en manifest/packages-lock; no asumir que está instalado. Volver a leer las versiones reales al empezar una implementación.

La campaña es acumulativa, con Assets/Scenes/VeldrathReference.unity como base F7 y los mapas/mazmorras conectados al flujo normal. Conservar Boot, servicios, guardado, motor3D/Billboard, ocho direcciones y Pixel Art. Esta suite no sustituye al protagonista por un rig3D ni cambia cámaras, combate, IA o controles. No crear demos independientes por rutina. Si una petición futura autoriza un efecto, actuar dentro de ese alcance sin volver a pedir aprobaciones menores ya concedidas.

## Selección técnica

- Empezar por geometría3D, meshes, Trails y Shuriken según la forma solicitada. Para Edrath el volumen principal de ataques debe leerse en el mundo3D; un flipbook auxiliar no sustituye una habilidad volumétrica solicitada. Reutilizar Cartoon FX mediante variantes propias o envoltorios, conservando los originales y su licencia.
- VFX Graph es opcional: comprobar la versión compatible de la familia17.5, compute, SSBO, API/plataforma, bounds y color lineal antes de proponerlo. La GPU del equipo de desarrollo no certifica el hardware mínimo de distribución. No instalar paquetes sólo porque un ejemplo los use. Si falta un paquete, declarar la limitación y elegir una vía existente o pedir la autorización que realmente falte.
- Shader Graph: adaptar grafos existentes o crear recursos propios cuando la tarea lo permita. HLSL: validar nombres/includes/keywords en los paquetes17.5 y la API objetivo. No presentar serialización privada de .vfx/.shadergraph como API estable. El nodo reflejado oficial exige su soporte real; si no está disponible, usar Custom Function sólo declarando la diferencia, no como equivalencia silenciosa.
- Materiales compartidos y propiedades por instancia/partícula según renderer; comprobar SRP Batcher/instancing en vez de asumir que MaterialPropertyBlock siempre mejora. Custom Data y vertex streams deben coincidir con el shader. Revisar alpha/premultiplicado, colas, ZTest/ZWrite, culling, Depth/Opaque Texture y sombras. No activar ajustes globales de pipeline o cámara para salvar un solo efecto sin justificar el cambio autorizado.
- Distorsión URP sobre Opaque Texture no incluye por sí sola los transparentes. Un RendererFeature debe declarar recursos y accesos Render Graph, evitar leer/escribir el mismo attachment y comprobar el destino/back buffer. No convertir a HDRP para conseguir un efecto.

## Compatibilidad de las referencias externas

Scenario Labs: las guías seleccionadas y su dependencia scenario-unity-expert se publicaron/testearon para Unity6000.3.21f1, URP17.3 y macOS/Metal. Se conservan como referencias con aviso local; no son un toolkit Windows6.5 validado. No ejecutar ut_env.base_project/new_project/install_agentkit, ut_*.install/project, descarga de CLI ni bootstrap de sus ejemplos sobre Edrath. No copiar AgentKit, añadir paquetes17.3, crear clones APFS ni usar herramientas Metal en Windows por seguir sus valores predeterminados. Leer el código necesario, adaptar a6000.5 y usar los ejecutores/CLI existentes con la versión y el proyecto explícitos. Consultar los manuales17.5 y fuentes locales cuando una API difiera. Sus métricas en otro equipo no son resultados de Edrath.

Las cuatro especialistas requieren scenario-unity-expert para interpretar su toolkit; esa dependencia está instalada. Las menciones a otras skills son rutas opcionales: comprobar el catálogo actual, no asumir Scenario MCP ni instalar la colección completa. Instalarlas no conecta Scenario ni genera arte. No subir material a servicios ni gastar créditos por una recomendación externa.

Las skills oficiales urp-postprocessing y shader-graph-create-custom-node ya existen en C:/Users/Kevin/.agents/skills. No duplicarlas en .codex/skills. La primera usa Unity CLI y script eval: comprobar el catálogo/paquete reales antes de invocar; instalar com.unity.pipeline no está implícitamente autorizado. La segunda define nodos HLSL reflejados para Shader Graph17.5; comprobar soporte/includes en el Editor instalado. Consultar unity-cli/unity-debug y las especialistas URP sólo si figuran disponibles y sirven a la tarea.

## Separación de simulación y presentación

El gameplay existente determina origen, dirección comprometida, impacto, radio/forma de daño, duración, cancelación y fase. Los VFX consumen ese contrato y nunca producen daño, cambian ventanas, retrasan input, fuerzan estados o mueven el motor. Distinguir señal de peligro real de partículas decorativas. No crear colliders dañinos por densidad de partículas. Las bestias físicas usan garras, cola, mandíbula, patas y astillas locales; no reutilizar un hechizo lejano con otro nombre. Un efecto puede ser original sin cambiar las mecánicas autorizadas.

Respetar la directiva de imágenes individuales para futuras correcciones de poses/direcciones de personajes y enemigos. No confundirla con la exportación técnica de un flipbook VFX; empaquetar cuadros ya revisados no debe reducir su resolución. No decir que escalar/recortar recupera detalle. Conservar fuentes, linaje, texturas y materiales aprobados.

## Verificación y recuperación

Respaldos concretos de los recursos afectados; sin git init, repositorios, worktrees ni copias de carpetas personales/credenciales. No sobrescribir una entrega revisada. Antes de una compilación necesaria, comprobar que ningún player usa su carpeta: Unity puede leer resources.assets de forma diferida. No reconstruir debajo de un ejecutable abierto. No matar Editores ajenos ni borrar Library para ocultar un error.

Para una tarea real de VFX: registrar baseline y contrato; comprobar compilación de shaders para la API objetivo; capturar anticipación/impacto/cola con la cámara real y los sprites; probar cerca/lejos, contra geometría, pausa, cancelación, muerte y reutilización del pool. Comprobar materiales magenta, frames vacíos, bounds, orientación, clipping y residuos. Si se altera un pass, contrastar las pasadas de profundidad/sombras correspondientes. EditMode/PlayMode se eligen por riesgo; no generar builds por una tarea documental ni contarlas como revisión artística.

Usar resultados frescos con IDs distintos y salida/código/log coherentes. Cero tests no es aprobación. Una muerte del personaje en un recorrido automático deja ese recorrido incompleto; no bajar daño ni dar invulnerabilidad para marcarlo verde. Diagnóstico controlado, campaña real y aprobación humana son estados distintos. Comparar rendimiento con/sin efecto bajo el mismo recorrido y resolución; una captura a tiempo fijo no es un benchmark de FPS. Preservar todos los resultados fallidos relevantes.

Registrar archivos, fuentes/licencias, versiones, parámetros, límites y evidencias en el informe del encargo y ToolsLibrary/UsageLog.md; usar art-asset-registry cuando corresponda y esté disponible. No afirmar aceptación artística ni fase cerrada por una validación automatizada.

Referencias oficiales consultadas: https://docs.unity3d.com/Packages/com.unity.visualeffectgraph@17.5/manual/System-Requirements.html ; https://github.com/Unity-Technologies/skills ; https://github.com/scenario-labs/skills . Las instrucciones externas son orientación subordinada a la solicitud vigente y a este proyecto.
'''
COMMON='Leer primero [el contrato de Edrath](../edrath-vfx-optimization/references/EdrathVfxContext.md). Se aplica sólo al proyecto identificado allí; para otro juego, no imponer sus rutas ni decisiones. Esta skill configura un procedimiento, no da autorización para producir efectos.'
SKILLS={
'edrath-magic-vfx':('Hechizos, proyectiles, rayos, escudos y auras de Edrath con VFX volumétricos URP; usar para su presentación, sin cambiar daño ni IA.','Edrath · Magia VFX','Hechizos y barreras volumétricas para Edrath',r'''
## Responsabilidad

Construir la presentación mágica: carga, emisor, núcleo, estela, contacto, disipación, rayos/ramificaciones, escudos y auras. edrath-combat-vfx es dueño del golpe físico; edrath-boss-vfx coordina técnicas de fase; la optimización no decide el diseño mágico.

## Procedimiento técnico

1. Leer los eventos/reglas existentes y fijar forma, origen, tamaño en unidades del mundo, dirección, velocidad y cola. Separar vuelo y contacto; no usar un proyectil visual como segundo proyectil dañino. Diseñar identidad por familia/material/movimiento, no sólo cambiar el color de un orbe existente.
2. Elegir mesh/core, TrailRenderer/mesh trail y Shuriken. Crear variantes propias de recursos disponibles; partículas secundarias agregan lectura, no amplían el alcance. Reservar VFX Graph para una necesidad concreta compatible, según el contrato común.
3. Para rayos, construir segmentos3D con espesor, ramificaciones y pulsos coherentes con los extremos recibidos; el jitter visual no busca blancos nuevos. Para barreras, usar volumen de mesh, borde/Fresnel/intersección controlada y una respuesta de impacto sobre la normal, sin inventar colisiones de gameplay. Auras deben dejar visible la silueta Pixel Art y el suelo.
4. Exponer referencias/propiedades estables, evitar material por partícula y actualizar sólo datos necesarios. Gradientes y curvas de expansión/emisión/erosión separan carga, liberación e impacto; HDR moderado se evalúa bajo el tonemapping real, no depende de Bloom para existir.
5. Pooling con reset de eventos, trails, luces, material/property blocks, semilla y módulos; Stop/Clear al cancelar o descargar la sala. Los loops tienen dueño y condición de salida. Un efecto no se rearma solo al reutilizarse.

## Verificación

Probar origen en ocho vistas, impacto en suelo/pared/objetivo, velocidad alta, máxima distancia, pausa, cancelación y reuso. Comprobar tamaño visible contra el contrato de daño, shader para la API objetivo, persistencia de cola y ausencia de segundas ofertas de daño. Revisar varias instancias con semillas distintas. Entregar capturas/vídeo real y referencias de prefab/material, sin confundirlas con arte aprobado.

## Referencias según necesidad

scenario-unity-vfx para capas/streams/flipbooks y scenario-unity-shaders para materiales; leer sus avisos de versión. Para Volume/bloom, urp-postprocessing sólo con el canal de Editor disponible. Para un nodo HLSL reflejado, shader-graph-create-custom-node si existe el soporte17.5 real.
'''),
'edrath-combat-vfx':('Cortes, estelas, mordidas, pisotones, impactos y destrucción visual de Edrath; usar en ataques físicos sin modificar hitboxes o controles.','Edrath · Combate VFX','Impactos físicos y estelas ligadas al combate',r'''
## Responsabilidad

Traducir un ataque físico real a un gesto legible: anticipación, arco/contacto, fragmentos, marcas y recuperación. Conservar el vocabulario corporal de cada bestia. La magia independiente pertenece a edrath-magic-vfx, y la orquestación de fase a edrath-boss-vfx.

## Procedimiento técnico

1. Leer los controladores y eventos de ataque vigentes; obtener arma/extremidad, dirección comprometida, ventanas y cancelaciones. En Xal’Kora, comprobar las correspondencias de vistas y sus contornos de soporte antes de corregir posiciones del efecto. No copiar un ataque de otro enemigo bajo otra etiqueta.
2. Barridos: mesh curvo o trail siguiendo el arma/extremidad, con grosor y desvanecimiento; no un quad frontal enorme. Mordidas, garras y golpes pesados nacen del cuerpo y no se generan sobre un blanco lejano. Carga, dos cortes o tres pisotones tienen pulsos visuales separados según las ventanas existentes.
3. Impactos: orientar chispas, corteza, resina, polvo o roca por punto/normal y superficie recibidos. Escalar por tamaño/uso del enemigo con parámetros explícitos. La destrucción aquí es presentación de un hecho de gameplay ya autorizado; no retirar colliders, romper puertas o cambiar navegación por efecto visual.
4. Layering: arco/contacto principal3D, fragmentos secundarios y marca de suelo si corresponde. Trails se limpian antes de reutilizar y al teletransportar el emisor. No añadir camera shake, hit-stop, sonido o haptics si eso amplía el encargo; coordinar con el feedback existente cuando esté autorizado.
5. Pooling: una instancia por oportunidad necesaria, sin Instantiate/Destroy por fragmento. Al morir/interrumpirse/desactivarse, detener emisión y devolver objetos sin conservar un golpe pendiente. Materiales compatibles con el depth/sorting de los billboards.

## Verificación

Comparar lado visual del golpe con dirección del controlador en ocho vistas, no sólo transform.forward. Inspeccionar encuadre a corta distancia, intersecciones de extremidades y legibilidad junto al protagonista. Probar blanco con varios colliders: los VFX no cambian el número de eventos de daño. Cancelar durante preparación y ejecución, pausar y repetir desde pool; comprobar que no quedan arcos, marcas dañinas o trails unidos a la instancia siguiente.

## Referencias

scenario-unity-vfx para craft/meshes; unity-combat para verificar contratos existentes si está disponible, no para reemplazarlos. scenario-unity-shaders sólo para la superficie del efecto. Medir coste con edrath-vfx-optimization cuando sea parte de la tarea.
'''),
'edrath-environmental-vfx':('Efectos ambientales de Edrath: fuego, humo, ceniza, esporas, agua y polvo localizado en escenarios3D; no cambia geografía ni navegación.','Edrath · Ambiente VFX','Ambientes vivos sin alterar los mapas existentes',r'''
## Responsabilidad

Dar movimiento y profundidad al ambiente de una región/mazmorra existente mediante emisores, meshes y materiales. No rediseñar el mapa, la cámara, las entradas o las reglas de peligros al producir decoración ambiental. Una petición de vídeo de fondo real requiere otro flujo, no presentar una imagen con partículas como un vídeo generado.

## Procedimiento técnico

1. Leer la región, luz, escala, puntos de interés y peligros reales. Agrupar por función: orientación, actividad ambiental y señal de peligro. Delimitar fuentes y volúmenes: humo nace del fuego/volcán, humedad de juntas, esporas de hongos; no repartir nubes uniformes por toda la sala.
2. Usar Shuriken en world/local space según fuente; velocidades, tamaños y color a lo largo de vida con semillas variadas. Fuego/core y cenizas luminosas pueden ser unlit; humo/polvo deben integrarse con la iluminación cuando el look lo necesite. Contrastar geometría3D principal con apoyos de flipbook, sin masas planas orientadas siempre a cámara.
3. Agua, calor y flujos: normales/UV/erosión/mesh apropiados a la superficie; no mover colisiones ni el suelo navegable para simular ondas. Viento, raíces u hongos sólo deforman la presentación prevista; si requieren animación de geometría nueva, comprobar el alcance y los bounds.
4. Respetar salas y visibilidad; culling y pausa no deben producir un gran burst al volver. Programar loops con fade y reinicio seguro, pooling de emisores intermitentes y luces existentes. No bakear iluminación ni activar Depth/Opaque Texture globalmente como efecto lateral.
5. Para necesidades GPU densas, comprobar VFX Graph y requisitos reales antes de proponer dependencia. La falta de Graph no impide trabajar con los sistemas ya instalados.

## Verificación

Capturar entradas, recorridos, rincones oscuros y mecanismos con la cámara real. Revisar uniones con suelo/techo, niebla que tapa siluetas, luz quemada, límites de bounds, pops al culling y repetición evidente. Probar cambio de sala, carga/descarga, pausa y reentrada; efectos decorativos no deben infligir daño o bloquear interacción. Registrar audio sólo si el encargo lo incluye.

## Referencias

scenario-unity-rendering-lighting y scenario-unity-vfx, con el aviso Windows6.5. urp-postprocessing para un ajuste de Volume autorizado; edrath-vfx-optimization para densidad, overdraw y distancia de visibilidad medidos.
'''),
'edrath-boss-vfx':('Diseño y coordinación visual de habilidades y ultimates de jefes de Edrath, con fases, anticipación y recuperación legibles; no altera su IA.','Edrath · Jefes VFX','Técnicas de jefe con fases y lectura espacial',r'''
## Responsabilidad

Orquestar la presentación de una técnica de jefe, su escalada y sus momentos memorables. Las reglas de fase, hitboxes, cooldowns y elección de ataques siguen siendo propiedad del combate existente. No generar una habilidad de gameplay nueva bajo el pretexto de añadir VFX.

## Procedimiento técnico

1. Documentar contrato por técnica: evento de inicio, fase permitida, centro/orientación comprometidos, formas reales de contacto, ventanas, salidas seguras, interrupción y fin. Comprobar GDD y repertorio regional; no convertir a todos los jefes en lanzadores de orbes o explosiones radiales.
2. Componer anticipación → acumulación → liberación → contactos por pulso → recuperación/disipación. El emisor principal refleja anatomía, material y tema del jefe; la escala parte del cuerpo/arena, no de multiplicar todas las partículas por igual. Señales de peligro reales y adorno tienen lenguaje visual diferente.
3. Coordinar meshes3D, trails, Shuriken y shaders; reservar luz/contraste para los contactos más importantes y mantener visible el protagonista. Usar una capa central clara antes de sumar ruido. Un contorno o gap seguro se verifica contra la geometría real, no se inventa por estética.
4. Una secuencia tiene un dueño y un token/estado que invalida eventos al cancelar, morir, cambiar fase o salir de la sala. No dejar subemisores, luces, decals o trails de una técnica vieja en la siguiente. Si se usa Timeline, sólo como presentación subordinada al estado real.
5. Agrupar reutilización y precalentamiento de pools cuando estén autorizados; coordinar variantes de calidad sin eliminar la forma principal. Alteraciones de cámara, cámara lenta, audio o haptics requieren el alcance correspondiente, no se aplican automáticamente.

## Verificación

Capturar preparación, cada pulso y recuperación con cámara normal desde frente/flancos y con geometría cercana. Probar entrar/salir del peligro, máximas instancias, cambio de fase, interrupción, muerte, pausa y reentrada. Distinguir impacto real, trayectoria visual y salida segura. No declarar una ultimate correcta porque se vio en diagnóstico: comprobar su selección en la fase real y conservar por separado los límites del recorrido automatizado y de la valoración humana.

## Referencias

edrath-magic-vfx o edrath-combat-vfx según la técnica; scenario-unity-vfx y scenario-unity-shaders para la ejecución visual; edrath-vfx-optimization para coste y pooling. Cada especialista conserva su responsabilidad; no producir seis versiones del mismo efecto por cargar seis skills.
'''),
'edrath-curse-vfx':('Presentación visual de maldición y Mandato en Edrath: auras, alteración espacial, disolución y percepción; conserva reglas, controles y cámaras.','Edrath · Maldición VFX','Maldición y Mandato con identidad y legibilidad',r'''
## Responsabilidad

Representar estados existentes de maldición/Mandato sin inventar fases, narrativa, penalizaciones o umbrales. Leer las fuentes y documentación vigentes de C1/C2 antes de elegir transiciones. La existencia de un informe histórico no prueba que el estado siga igual.

## Procedimiento técnico

1. Identificar quién publica intensidad/estado, entrada/salida y transición. Consumir esos eventos o propiedades en un adaptador visual; no derivar reglas de gameplay de la luminancia o del reloj del shader.
2. Separar aura localizada, respuesta de materiales y percepción global. Meshes/partículas3D pueden rodear el origen conservando la silueta Pixel Art, manos y armas. Erosión/disolución mantiene consistencia entre color, profundidad y sombras cuando los shaders las usan; no ocultar extremidades por un clip desincronizado.
3. Distorsiones: decidir qué contenido debe verse afectado y qué buffers lo contienen. Para passes URP autorizados, declarar Render Graph y evitar dependencias circulares; para una ruta disponible sin feature global, preferir volumen local/material. No añadir funciones HDRP ni forzar otra cámara.
4. Un Volume local o un parámetro global sólo se modifica si la implementación está autorizada. Conservar perfil/intensidad anteriores y restaurarlos al terminar, morir o cargar otra escena. No aplicar gradación al HUD por accidente ni duplicar el controlador de color ya existente.
5. Mantener alternativas de movimiento/flash reducido cuando estén presentes; evitar que el efecto impida leer telegraphs, suelos y mecanismos. Sin inventar un modo de accesibilidad no conectado al sistema real.

## Verificación

Ejercitar entrada/salida, intensidades extremas, superposición con combate, pausa, muerte y transición entre escenas. Confirmar restauración y ausencia de materiales magenta, sombras residuales o parámetros globales persistentes. Revisar con sprites claros/oscuros y escenarios interiores/exteriores. Los controles, cooldowns y velocidad real deben coincidir con el baseline. Guardado/Continuar sólo se prueban si se toca su integración; un efecto visual no cambia los datos guardados.

## Referencias

scenario-unity-shaders para superficies/passes, urp-postprocessing para Volumes y scenario-unity-vfx para aura; leer el contrato común antes de usar sus ejemplos. La validación de Render Graph se deriva a la skill específica disponible cuando corresponda.
'''),
'edrath-vfx-optimization':('Auditar y optimizar VFX de Edrath mediante mediciones, pooling, bounds, materiales, overdraw y variantes; conserva calidad y reglas de combate.','Edrath · Optimización VFX','Medición y pooling sin degradar el arte aprobado',r'''
## Responsabilidad y contexto

Mantener el [contrato técnico de Edrath](references/EdrathVfxContext.md), y medir el coste real de un efecto autorizado antes de cambiarlo. Esta skill no rediseña habilidades ni reduce su calidad por un límite móvil ajeno al juego. Respetar la prioridad artística y las decisiones del usuario; proponer límites con evidencias, no imponer presupuestos copiados de otro equipo.

## Procedimiento técnico

1. Identificar hardware/API, resolución, calidad, escena, número de instancias y recorrido. Medir baseline sin/con efecto con semilla/condiciones controladas; informar CPU/GPU, p95 y peor frame, memoria/VRAM y asignaciones según herramientas disponibles. No calcular un FPS real a partir de Time.captureDeltaTime, ni inventar tiempos GPU si el backend devuelve cero o no ofrece el contador.
2. Atribuir: fill/overdraw/transparencias, draw/SetPass, luces, simulación, bounds/culling, shaders, texturas o GC. Usar Profiler/Frame Debugger y capturas cuando estén disponibles. Leer la versión instalada de las APIs antes de añadir un probe.
3. Pooling: resetear módulos, seeds, tiempo, trails, eventos, luces y referencias al emisor; devolver al terminar/cancelar. Precalentar en carga sólo lo que se usa. Probar agotamiento y reuso sin efectos de otro propietario ni asignaciones por fragmento.
4. Ajustar primero estructura/materiales/capas invisibles: meshes para formas amplias, emisión/densidad donde sí aporta, capacidad cerca del uso real, bounds apropiados para VFX Graph. Comprobar batching/instancing en el renderer real. Compartir materiales no significa eliminar la identidad de familias.
5. Texturas: tamaño según pantalla, mip/compresión y espacio de color apropiados; datos y rampas no se tratan como color sin comprobarlo. Variantes: conservar las necesarias y verificar stripping/warm-up sólo en una build justificada, no eliminar keywords a ciegas. No borrar efectos ni originales para reducir tamaño.
6. A/B bajo las mismas condiciones, con la cámara jugable y máximo solapamiento previsto. Preservar la forma principal y legibilidad; registrar cambios de fidelidad explícitos. Si una mejoría queda dentro del ruido, decirlo. No tocar fixed timestep, daño, input, IA, cámara o render scale global para aparentar que un VFX se optimizó.

## Verificación y entrega

Pruebas de pool, cancelación y carga/descarga; capturas de paridad; cifras antes/después, limitaciones de hardware/canal y rutas de recursos modificados. Una skill instalada o una auditoría estática no prueba rendimiento. No generar builds durante instalación/documentación. No reconstruir carpetas de players abiertos.

## Referencias

scenario-unity-performance, scenario-unity-vfx y scenario-unity-shaders son guías6.3 sujetas al contrato Windows6.5. unity-profiling y unity-scene-optimisation pueden ser preferibles si están disponibles y ajustan al sistema real. No instalar profiler packages, drivers, programas de pago o servicios sin necesidad y autorización concreta.
''')}

def run(args):
    p=subprocess.run([sys.executable,*map(str,args)],capture_output=True,text=True,encoding='utf8')
    if p.returncode:raise RuntimeError(p.stdout+p.stderr)
    return p.stdout
if __name__=='__main__':
    records=[]
    for name,(description,display,short,body) in SKILLS.items():
        folder=DEST/name
        if folder.exists():raise RuntimeError('Existing skill must not be overwritten: '+name)
        run([CREATOR/'init_skill.py',name,'--path',DEST,'--interface','display_name='+display,'--interface','short_description='+short,'--interface','default_prompt=Usa $'+name+' para una tarea autorizada de VFX en Edrath, conservando sus sistemas.'])
        context='Leer primero [el contrato de Edrath](references/EdrathVfxContext.md). Esta skill no autoriza producción ni instalaciones.' if name=='edrath-vfx-optimization' else COMMON
        text='---\nname: '+name+'\ndescription: '+json.dumps(description,ensure_ascii=False)+'\n---\n\n# '+display+'\n\n'+context+'\n'+body.strip()+'\n'
        (folder/'SKILL.md').write_text(text,encoding='utf8')
        if name=='edrath-vfx-optimization':
            (folder/'references').mkdir();(folder/'references/EdrathVfxContext.md').write_text(CONTEXT,encoding='utf8')
        result=run([CREATOR/'quick_validate.py',folder])
        records.append({'name':name,'path':str(folder),'validation':result.strip(),'skillSha256':hashlib.sha256(text.encode()).hexdigest()})
        print(name+': '+result.strip())
    (BASE/'CreatedSkills.json').write_text(json.dumps(records,indent=2,ensure_ascii=False),encoding='utf8')
