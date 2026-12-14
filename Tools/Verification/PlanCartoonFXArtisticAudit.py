"""Visual findings from all 24 real-PNG rows; proposed agent decisions, not human approval."""
from pathlib import Path
import json
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXArtisticAudit'

def main():
    rows=[
        ('CONSERVAR','Defensa','',.60,.32,'#A6B5B9',.90,.95,'Destello angular compacto a 80 ms; fragmentos fríos breves a 200 ms, sin halo persistente a 850 ms. Comunica contacto metálico.','Sin cambios de variante; contacto presentado a altura de torso.'),
        ('AJUSTAR','Defensa','parry',.62,.25,'#D3DCE0',.95,1.0,'A 80 ms domina una cúpula blanca y aparecen arcos; la señal se confunde con electricidad y se dispersa a 200 ms.','Retirar cúpula y arcos eléctricos; dos ráfagas de destellos rectos de plata, cortos y concentrados.'),
        ('AJUSTAR','Hacha','sparks',.65,.35,'#D1AA74',.95,.95,'Los pocos puntos descendentes de 80/200 ms son débiles; la lluvia tardía no expresa una colisión contundente.','Sustituir emisión continua por una ráfaga de diez chispas, gravedad y arco corto.'),
        ('DESCARTAR','Estoque','',.52,.32,'#B6A997',.90,.25,'El arco gira de un lado al otro entre 80 y 200 ms: es un barrido circular, incompatible con una estocada dirigida.','Conservar como referencia; no recomendar para integración. No deformar la malla circular para simular una estocada.'),
        ('CONSERVAR','Estoque','',.70,.28,'#CEC6AA',.90,1.0,'Cruz fina y puntual a 80 ms; solo dos acentos diagonales a 200 ms. Se extingue sin cubrir la silueta.','Variante intacta; referencia de contacto a la altura del torso.'),
        ('AJUSTAR','Estados','poison',.55,1.0,'#A3B18B',.55,.12,'A 850 ms aparecen nubes lobuladas delante de las piernas; su volumen y brillo pueden ocultar avisos próximos al suelo.','Niebla baja y menos opaca, flujo y velocidad reducidos, brillo secundario contenido.'),
        ('CONSERVAR','Estados','',.40,1.1,'#A494B6',.90,.25,'Aura violeta tenue con acentos pequeños; el personaje sigue visible en los tres momentos. Se distingue de un contacto físico.','Sin cambios relevantes; reservado a estado mágico, no a parada.'),
        ('AJUSTAR','Arco','bowburst',.34,.55,'#C6A571',.80,1.0,'El pico adaptado de 80 ms se parece a un impacto común y a 200 ms es pequeño; desaparece sin una expansión clara.','Anillo corto y humo escaso para lectura de estallido; retirar trazos largos de cómic y contener el núcleo.'),
        ('DESCARTAR','Bastón','',.40,.65,'#9C99C4',.90,.25,'La forma de estrellas/confeti y los globos de humo siguen presentes a 200 ms pese al tinte violeta.','Conservar como referencia. El motivo festivo está en mallas/texturas; se prefieren sello, runas y motas.'),
        ('DESCARTAR','Hacha','',.38,.65,'#868C91',.90,.25,'La imagen no contiene polvo de ceniza: muestra un agujero/anillo serrado y un punto pequeño. No cumple el uso anunciado.','Retirar de recomendados y conservar la referencia. El polvo breve compartido cubre el contacto terroso.'),
        ('AJUSTAR','Compartido','dust',.55,.55,'#A09B90',.65,.12,'Los puntos de humo son débiles y las estelas dibujan arcos decorativos; el anillo sugiere un efecto mágico.','Polvo cercano al suelo, ocho partículas lentas, sin estelas ni anillo decorativo.'),
        ('AJUSTAR','Compartido','critical',.28,.18,'#DDC99D',.95,1.05,'El núcleo es perceptible a 80 ms, pero los radios crecen a 200 ms y el tono se confunde con impactos normales.','Oro pálido localizado, radios más cortos y disipación de 180 ms como máximo.'),
        ('CONSERVAR','Estoque','',.32,.24,'#D8C6A0',.90,1.0,'Punción de marfil breve a 80 ms y fragmentos mínimos a 200 ms; deja libre la silueta y no prolonga la señal.','Variante intacta; punto de contacto de vista previa a la altura del torso.'),
        ('CONSERVAR','Hacha','',.48,.48,'#BFA475',.90,.8,'Arco de fuerza y rayos pesados de bronce distinguen el hacha del punto del estoque; disipación completa a 850 ms.','Sin cambios de variante. Mantener para golpe pesado, sin convertirlo en un ataque mágico genérico.'),
        ('AJUSTAR','Custodio','bossash',1.0,1.15,'#8A8397',.75,.15,'A 80/200 ms el centro parece una pequeña explosión de fuego; a 850 ms la variante ya pierde presencia.','Retirar bola/cúpula; ceniza violeta gris y ascuas cortas, con humo legible sin pared opaca.'),
        ('DESCARTAR','Custodio','',.75,1.5,'#BAB0C6',.90,.25,'La cabeza redondeada y los ojos grandes siguen siendo caricaturescos a 850 ms. El tinte no modifica su expresión.','Conservar como referencia, sin recomendar para el Custodio. No presentar una calavera reducida como solución artística.'),
        ('AJUSTAR','Bastón','runes',.68,1.5,'#B8ABC9',.90,.05,'A 200/850 ms el círculo adaptado queda reducido a los pies y los pilares dominan respecto a las runas.','Runas de diámetro legible, sin estrellas decorativas y con menos rayos verticales y menor opacidad en ellos.'),
        ('AJUSTAR','Bastón','motes',.80,1.4,'#A1B9B1',.95,.6,'Las motas adaptadas casi no se perciben ni a 850 ms; la distribución es demasiado dispersa para evaluar energía alrededor del bastón.','Distribución compacta de seis motas por segundo, pequeñas y suaves, con un máximo de doce.'),
        ('AJUSTAR','Bastón','seal',.48,.50,'#A89BC4',.85,1.0,'El destello tiene identidad arcana, pero el flare cruza casi toda la vista y la cúpula tapa el torso a 200 ms.','Eliminar el flare horizontal, reducir halo y núcleo; mantener el anillo y contacto violeta antiguo.'),
        ('AJUSTAR','Enemigos','ember',.50,.55,'#D39A63',.95,1.0,'La llama adaptada es una mancha marrón pequeña a 80/200 ms; se pierde la lectura del fuego respecto a la escarcha.','Núcleo de brasa más claro con acentos cálidos, tamaño contenido y ascuas menos veloces.'),
        ('CONSERVAR','Enemigos','',.40,.60,'#9BB9C6',.90,1.0,'Fragmentos de hielo azul gris y acento blanco claro a 80/200 ms; no persiste una nube ni una esfera saturada.','Variante intacta, con referencia del impacto a altura de torso.'),
        ('AJUSTAR','Compartido','souls',.65,1.1,'#AABDBA',.90,.35,'La disipación se lee tarde y las caras del material ghost trail conservan un motivo de fantasma caricaturesco.','Cambiar solo la textura derivada de estela por una cola sin rostro; retirar rayos amplios y reforzar cinco volutas.'),
        ('AJUSTAR','Arco','bowmagic',.62,.40,'#C6B58B',.98,1.0,'La descarga adaptada es casi un punto a 80/200 ms; los anillos del original se pierden y quedan estrellas decorativas.','Conservar dos anillos de energía dorada, retirar estrellas y darles un radio reconocible.'),
        ('AJUSTAR','Arco','arrow',.50,.26,'#BFA77E',1.0,1.0,'El impacto adaptado apenas se lee a 80 ms; el anillo del original sugiere magia incluso para una flecha normal.','Seis astillas cortas y más visibles, sin anillo, con tono de madera/hueso distinto de la descarga especial.'),
    ]
    before=json.loads((BASE/'BeforeSelection.json').read_text(encoding='utf8'));entries=[e for e in before['entries'] if e['selected']];assert len(entries)==len(rows)==24
    plan=[]
    for e,row in zip(entries,rows):
        decision,weapon,preset,scale,duration,color,opacity,height,reason,changes=row
        plan.append(dict(id=e['id'],title=e['title'],decision=decision,weapon=weapon,preset=preset,scale=scale,duration=duration,color=color,opacity=opacity,previewHeight=height,reason=reason,changes=changes,before={k:e[k] for k in ('scale','duration','tint','opacity')},beforeFrames=[f"Docs/Phase4/Evidence/CartoonFXSelection/cfx-capture-20261112-02/{e['id']}-{t}.png" for t in (80,200,850)]))
    (BASE/'ArtisticPlan.json').write_text(json.dumps({'humanApproval':'PENDIENTE','entries':plan},ensure_ascii=False,indent=2),encoding='utf8')
    print({d:sum(e['decision']==d for e in plan) for d in ('CONSERVAR','AJUSTAR','DESCARTAR')})
if __name__=='__main__':main()
