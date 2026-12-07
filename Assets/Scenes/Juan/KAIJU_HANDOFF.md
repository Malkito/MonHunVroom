# Llevar las animaciones del kaiju a la escena del juego

La escena de referencia es Assets/Scenes/Juan/Juan_FantasyGameScene.unity. Todo vive en un solo script, MonsterAttackAnimator, que ya está configurado en `MONSTER_Kaiju.prefab`.

## Qué está conectado

- Blackhole_C_Sling dispara BlackholeAttack. Espera al fotograma 35 y lanza el efecto desde hand.l hacia el objetivo.
- Swarm_A_Exhale dispara BugAttack. Espera al fotograma 20 y crea el enjambre alrededor de Socket_Mouth.
- Death_A se reproduce al llegar la salud a cero. Cada cliente crea una copia visual del modelo que termina la caída mientras el objeto de red desaparece.

En `Assets/Models/Kaiju/MONSTER_Kaiju.prefab` (viaja con el prefab):

- Las fire balls (LaserEyes) salen de Socket_Mouth: los dos elementos de Eyes apuntan ahí.
- EarthThrow reproduce Digging_Faultline y UndergroundAttack reproduce Unburrow_Ambush al salir (entradas de MonsterAttackAnimator).
- Main Structure Tag de Monster Attack Controller es MainBuilding. Si queda vacío, el kaiju no hace nada.

## Cómo integrarlo

1. Haz merge de esta rama (no copies archivos sueltos). Incluye los .meta, los FBX de Preview, Kaiju_Controller.controller y MONSTER_Kaiju.prefab.
2. No hay que añadir ningún componente ni asignar referencias: la escena que use `MONSTER_Kaiju.prefab` las recibe.
3. La tabla de ataques debe incluir BlackholeAttack y BugAttack. Kaiju_AllAttacks ya los incluye.
4. El campo Preview Orb de MonsterAttackAnimator queda vacío en el prefab. Solo la escena de Juan lo usa para ver la esfera de Blender.

La conexión también cambia BlackholeAttack.cs, BugAttack.cs y MonsterHealth.cs (código del equipo); revisen esos tres al hacer merge.

## Prueba

Play en la escena de Juan inicia un host local. Pulsa Ready, elige una habilidad y aparece el vehículo. Escape abre y cierra Opciones. Canvas_Options se guarda cerrado al iniciar para permitir los clics de Ready y las habilidades.

Comprueba en una partida host y cliente que ambos ven los efectos y la muerte. La validación automática de esta tarea cubrió el host. Revisa el aspecto desde la cámara del vehículo.

Todos los clips anteriores y variantes siguen en Assets/Models/Kaiju/Preview. La lista de Blender está en ArtSource/Kaiju/Kaiju_Lista_v04.blend.
