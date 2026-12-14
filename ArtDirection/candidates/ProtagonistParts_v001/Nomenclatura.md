# Piezas del protagonista: vistas y huesos

10 de diciembre de 2026. Convención para el personaje articulado nuevo; no acredita aprobación artística ni cierre de la personalización.

Cada PNG y su Sprite de Unity se llaman **`Vista_Parte_Lado_Variante`**. Se omite el lado en las piezas centrales y se omite la variante cuando es la base. El archivo y el Sprite tienen el mismo nombre.

Ejemplos:

- `Front_Head`: cabeza de frente.
- `FrontLeft_UpperArm_L`: brazo superior izquierdo, visto de frente e izquierda.
- `Back_Hand_R_Grip`: mano derecha cerrada para agarre, vista de espaldas.
- `Left_Hair_ClassicShort`: cabello corto clásico, perfil izquierdo.

**L y R designan los lados anatómicos del personaje.** No cambian cuando la cámara pasa a la espalda y no significan izquierda o derecha de la pantalla. `FrontLeft` designa la vista completa, mientras que el sufijo `_L` designa el miembro anatómico.

## Las ocho vistas

| Dirección existente | Prefijo | Vista |
|---|---|---|
| 0 | `Front` | Frente |
| 1 | `FrontLeft` | Frente izquierdo |
| 2 | `Left` | Perfil izquierdo |
| 3 | `BackLeft` | Espalda izquierda |
| 4 | `Back` | Espalda |
| 5 | `BackRight` | Espalda derecha |
| 6 | `Right` | Perfil derecho |
| 7 | `FrontRight` | Frente derecho |

## Piezas y unión estable

| Parte del Sprite | Pieza | Hueso del rig |
|---|---|---|
| `Head` | Cabeza | `head` |
| `Hair` | Cabello | `hair` |
| `Torso` | Torso | `spine` |
| `Pelvis` | Pelvis | `pelvis` |
| `UpperArm_L` | Brazo superior izquierdo | `arm_upper_l` |
| `Forearm_L` | Antebrazo izquierdo | `arm_lower_l` |
| `Hand_L` | Mano izquierda | `hand_l` |
| `UpperArm_R` | Brazo superior derecho | `arm_upper_r` |
| `Forearm_R` | Antebrazo derecho | `arm_lower_r` |
| `Hand_R` | Mano derecha | `hand_r` |
| `Thigh_L` | Muslo izquierdo | `leg_upper_l` |
| `Shin_L` | Pierna inferior izquierda | `leg_lower_l` |
| `Foot_L` | Pie izquierdo | `foot_l` |
| `Thigh_R` | Muslo derecho | `leg_upper_r` |
| `Shin_R` | Pierna inferior derecha | `leg_lower_r` |
| `Foot_R` | Pie derecho | `foot_r` |

Los nombres de los huesos permanecen estables al girar. Sus objetos de geometría sí muestran `piece_` seguido del nombre del Sprite actual, incluida la vista. Así puede verse qué pieza usa cada unión sin cambiar la identidad del hueso.

## Variantes y catálogo

Por vista hay 16 piezas base, dos manos `_Grip` y dos peinados `_ClassicUpdo` / `_ClassicShort`: **20 piezas por vista, 160 en total**. Los nombres identifican piezas y variantes; no equivalen a 160 fotogramas de animación.

Los archivos se organizan por vista en [ProtagonistPuppet_v001](../../../Assets/Game/Art/ProtagonistPuppet_v001). El [índice completo](PartsIndex.json) relaciona cada pieza con su vista, lado anatómico, variante, hueso, ruta, GUID, dimensiones, pivote y píxeles por unidad.

Al añadir variantes se conserva el nombre del hueso y se cambia la referencia del Sprite. Cualquier traslado de assets existentes debe realizarse con `AssetDatabase.MoveAsset` y conservar el GUID. No renombrar los huesos según la cámara ni invertir las etiquetas L/R en la vista trasera.
