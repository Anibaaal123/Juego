# Guion de la feria — Colossus: Boss Rush (10 min, presentación individual)

Antes de empezar: abrir `Colossus Boss Rush.exe` (no el editor), volumen medio, dificultad Normal ya probada.
Tener a mano el repositorio abierto en el editor de código por si piden ver scripts.

---

## 0:00 – 1:00 · Qué es y a quién va

> «Colossus: Boss Rush es un juego 2D de acción donde enfrentas cinco jefes seguidos con una sola vida.
> Después de cada jefe recibes puntos según qué tan bien peleaste y los gastas en mejorar tu personaje.
> Está pensado para jugadores que disfrutan los retos de patrones al estilo Hollow Knight o Cuphead, en partidas cortas de unos 15 minutos.»

Una frase de apoyo: «Cada jefe se puede leer: todo ataque avisa antes con una marca y un sonido.»

## 1:00 – 4:00 · Demo en vivo (desde el build)

Orden sugerido (3 min):
1. **Menú** (10 s): mostrar que solo está JUGAR; entrar → elegir **Heroína** y **Normal** → EMPEZAR. Decir que cada personaje parte con una habilidad propia.
2. **Tienda inicial** (20 s): comprar una mejora; mencionar que los puntos vienen de la nota S/A/B/C del jefe anterior.
3. **Jefe 1, Demonio** (60 s): mostrar movimiento, golpe, cubrirse y un parry (clic derecho). Señalar la marca roja en el suelo antes del ataque.
4. **Pausa con Esc** (10 s): mostrar Continuar / Volumen / Volver al menú.
5. Si hay tiempo: derrotar o morir a propósito para enseñar **resumen con nota**, **elección de reliquia** o la **pantalla de derrota con reinicio** (morir reinicia la partida desde la Arena 1).
6. Mencionar sin jugar: jefes 2–5, dificultad, récords y tutorial en el menú.

Plan B si falla algo: ir directo al menú → TUTORIAL y RÉCORDS para mostrar interfaz, y seguir con el código.
Para mostrar la victoria final sin jugar 15 min: contar que al derrotar al Dragón sale «¡VICTORIA! Puntaje final y rango».

Controles de memoria: A/D mover · Espacio saltar · clic izq. golpe (mantener = cargado) · clic der. cubrirse/parry · Shift dash · Esc pausa · R reiniciar.

## 4:00 – 6:00 · Decisión de diseño de código

**Problema:** el estado de la partida (puntos, mejoras, habilidades, reliquias) tenía que sobrevivir al cambio de escena entre arenas, pero cada arena es una escena distinta y Unity destruye todo al cargar otra.

**Opciones que consideré:**
- Un objeto `DontDestroyOnLoad` con ese estado → depende de que exista en la escena, hay duplicados al volver al menú y es difícil de probar.
- Guardar todo en PlayerPrefs → persistencia que no necesito para algo que dura una partida.
- **Elegida:** una clase estática `RunState` (datos puros, sin MonoBehaviour) con `Reset()`.

**Por qué:**
- Un solo lugar para el estado: la UI (`SkillHud`, tienda) lo **lee**, no lo guarda ni lo duplica; el criterio de la rúbrica.
- Cada arena arranca con `PlayerRunStats`, que lee `RunState` y aplica la build al jugador; así cualquier arena se puede abrir sola.
- Morir o volver al menú llama a `RunState.Reset()` → un único punto de reinicio.
- Costo aceptado: estado global estático; lo compenso manteniéndolo pequeño y con una sola vía de escritura (`BuildCatalog` para comprar, `BossArenaManager` para puntos y puntaje).

**Segunda decisión, si sobra tiempo:** los jefes son corrutinas con ataques como rutinas independientes que implementan `IStunnable`, en vez de una máquina de estados con enum y `switch`. Cada ataque es una función lineal («avisar → esperar → golpear → recuperar»), fácil de agregar (jefes 4 y 5 salieron en pocas horas reutilizando `BossProjectile` y `GroundWave`). El costo: el estado actual está implícito en la corrutina, no en un campo; para el aturdimiento corto la corrutina y reinicio manual.

**Arquitectura en 20 segundos (por si la piden):**
- Jugador: `PlayerMovement`, `PlayerAttack`, `PlayerGuard`, `PlayerHealth`, `PlayerRunStats` — una responsabilidad cada uno.
- Jefes: `EnemyHealth` (vida) + un script de IA por jefe.
- Partida: `RunState` (estado), `BuildCatalog`/`RelicCatalog`/`CharacterCatalog` (datos), `BossArenaManager` (flujo de la arena), `GameSettings`/`SaveData` (preferencias y récords).
- UI: `MainMenu`, `PauseMenu`, `RunPanels`, `SkillHud` — solo leen estado.
- Editor: `ArenaBuilder`/`MenuBuilder` generan escenas por código para poder reconstruirlas.

## 6:00 – 8:00 · Qué quedó fuera del GDD y por qué

Decir con naturalidad que cambiar de opinión no es un defecto:
- **Estamina, endlag y ventanas exactas de i-frames:** no las hice; prioricé variedad de jefes, habilidades, reliquias y dificultad. El dash sigue con valores simples.
- **Piso eléctrico de la Arena 2 → fuego:** cambió para que encajara con el jefe.
- **Bordes peligrosos que se achican en la Arena 3:** probado y retirado porque volvía el duelo injusto.
- **Puntaje global:** el GDD pedía +1000 por jefe con rango S/A/B/C; lo implementé en versión simple (1000 + 10 × nota por jefe, rango final por promedio).
- Lo que **sumé** que no estaba: 2 jefes extra con muchos ataques, 9 habilidades, reliquias, segundo personaje, tres dificultades, tutorial, récords, pausa.
- Pendiente a futuro: soporte de gamepad y reemplazar assets de terceros antes de publicar.

## 8:00 – 10:00 · Preguntas probables y respuestas cortas

- **¿Cómo se gana y cómo se pierde?** Ganas al derrotar al Dragón (jefe 5) → pantalla de victoria con puntaje y rango, vuelve al menú. Pierdes al quedarte sin vida → la partida se reinicia desde la Arena 1 (una sola vida).
- **¿Cómo se sale del juego?** Menú → SALIR, o Esc → Volver al menú.
- **¿Dónde está el enemigo con máquina de estados?** En `DemonBoss`/`KnightBoss`…: elige ataque, avisa, ataca, recupera; cambia a fase 2 por debajo de cierta vida.
- **¿La UI guarda estado?** No: lee `RunState`, `GameSettings`, `PlayerHealth`.
- **¿Qué hace `PerformanceReport`?** Calcula nota: tiempo 40, golpes recibidos 40, precisión 20 → S ≥ 85, A ≥ 65, B ≥ 40, C.
- **¿Por qué se puede entrar a cualquier arena sola?** Cada arena es autocontenida y lee `RunState`.
- **¿Por qué las escenas se generan por código?** Para reconstruirlas de forma reproducible y mantener el trabajo en scripts revisables; eso está en `Editor/`.
- **¿Qué borraste?** Scripts del prototipo sin uso (`EnemyAttack`, `Collectible`, `DamageZone`, `ScoreManager`) y el atajo de pruebas F1–F5.
- **¿Qué cambiarías?** Quitaría estado estático por un servicio inyectable, añadiría pruebas automáticas de `PerformanceReport` y gamepad.
- **Trabajo en equipo:** trabajé solo; todo el código y el diseño son míos (los assets son paquetes de terceros).

## Checklist final
- [ ] Build copiado y probado en otro computador sin Unity
- [ ] Salir del juego funciona (menú → SALIR)
- [ ] README coherente con lo que dices (diferencias con el GDD)
- [ ] Música/arte: citar créditos del README si preguntan por licencias
