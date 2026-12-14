const fs=require('fs');const root='Docs/VisualAuditAndCamera/';
const previous=`## Órbita: integración de entrada y ciclo de interfaz — 07-11-2026

Se recuperó la instancia existente, sin repetir promociones. Compilación del lector/control/pausa completada sin errores CS. Modelo angular orbit-model-edit-20261107-01=6/6 y regresión de cámara anterior orbit-previous-camera-play-20261107-01=8/8 reales, cero fallos/omitidas/inconclusas. GameplayInputReader extiende solo su copia runtime con dos acciones de look, rechazo de comandos hasta soltarlos y movimiento neutro tras una interfaz. ThirdPersonOrbitControl coordina cursor/foco/tiempo y reutiliza Personalizar/Arsenal; CameraPauseView expone parámetros del clon runtime. HoldOrbit elimina remanente de suavizado al bloquear. No se modificó el asset de acciones ni el perfil anterior.

Primera ejecución orbit-input-play-20261107-01:6/7; se confirmó giro0,23° al mantener stick derecho inclinado durante pérdida/recuperación de foco. Se añadió neutralización del stick de cámara antes de aceptar una nueva inclinación. Reejecución orbit-input-play-20261107-02-stick:7/7, cero fallos/omitidas/inconclusas. Foco en Editor explícitamente simulado; no equivale a Alt+Tab físico. Se abrió y revisó la hoja de ocho vistas y la pausa real. La nueva cámara completó359,9997° mediante eventos de ratón, sin mover/girar la raíz, y recuperó su distancia tras una pared0,15m.

Activación por API orbit-scene-activation-20261107-01: éxito. Única diferencia de escena: referencia orbitProfile, reconstrucción exacta de la fuente anterior al retirarla. Perfil anterior, Cinemachine y máscara preservados. Nuevo perfil separado en Data/Camera/ThirdPersonOrbitSettings.asset. Los recorridos históricos seleccionan explícitamente el modo anterior y desactivan únicamente la coordinación de órbita durante su regresión; las pruebas nuevas cubren el nuevo modo por separado. Se añadieron matriz real160 muestras desarmado/cuatro armas×dos apariencias×ocho rumbos×caminar/correr y20 capturas GameView de cuatro resoluciones. Ejecución orbit-integrated-play-20261107-01 iniciada; resultado pendiente. Próximo: leer XML/JSON, inspeccionar capturas, corregir fallos; completar verificador nativo, suites finales y build integrada. Pies16/ropa104 todavía pendientes de esa build. No se cierra C/D ni misión; sin Fase4/Veldrath.

`;
for(const name of ['PROGRESS.md','RESUME_INSTRUCTIONS.md','CameraImplementationReport.md']){
 let value=fs.readFileSync(root+name,'utf8');const expression=/## \?rbita: integraci\?n[\s\S]*?Sin Fase4 ni Veldrath\.\r?\n\r?\n/;
 if(!expression.test(value))throw Error('Expected recorded block missing: '+name);
 value=value.replace(expression,previous).replace('Estado hist?rico','Estado histórico');
 if(name==='CameraImplementationReport.md')value=value.replace('# Cámara libre — especificación previa e implementación pendiente','# Cámara libre — integración y verificación en curso');
 fs.writeFileSync(root+name,value);
}
console.log(JSON.stringify({recorded:true,scope:'Current partial state, no closure claims'}));
