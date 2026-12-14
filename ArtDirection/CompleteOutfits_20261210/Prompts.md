# Conjuntos completos — instrucciones de arte

Modo: herramienta integrada imagegen, dos ediciones con fondo transparente. Referencia de identidad y ocho vistas: OriginalReference8Views.png. No API ni claves externas.

Invariantes compartidas: conservar al Errante original, rostro, cabello castaño despeinado, proporciones, altura, manos visibles y pies apoyados. Una hoja de cuatro columnas y dos filas: Front, FrontLeft, Left, BackLeft; Back, BackRight, Right, FrontRight. Personajes enteros vestidos; sin armas, capas, sombreros, sombras de suelo, texto ni fondo. Pixel Art detallado, grupos de píxeles definidos, contornos selectivos, rampas de cuatro tonos, paleta apagada de bosque/pizarra/tierra, sin brillo plástico ni desenfoque.

## Jubón pizarra

Jubón entallado de manga larga en azul pizarra apagado, cuello corto, cierre diagonal de cuero marrón, un broche pequeño de latón, cinturón y bolsa pequeña, pantalón marrón carbón y botas de viaje oscuras. Evitar parches blancos y asimetrías de mangas.

## Explorador del bosque

Chaqueta de explorador verde bosque oscuro con cuello y piezas discretas de hombros de cuero marrón, dos cierres funcionales en el pecho, cinturón y bolsa pequeña, pantalones carbón con rodillas reforzadas y botas marrones. Misma identidad y proporciones de la referencia.

## Adaptación técnica

Las imágenes generadas son fuentes de diseño candidatas. Los sprites finales recuperan la cabeza original y transfieren el dibujo de la ropa a la silueta de cada fotograma existente. Se conservan los PNG originales. La salida jugable es un personaje completo por fotograma, empaquetado en atlas; nunca una prenda superpuesta en ejecución. La normalización de alfa, paleta, escalado nearest y transferencia de poses son operaciones locales de preparación, no otra generación.
