# Dota HotKeys

Programa de Windows que muestra encima de Dota 2 cuándo salen Roshan, el Tormentor, las runas y los demás objetivos, para llegar a tiempo. También ayuda a elegir héroe contra el rival, enseña tus notas al elegir héroe, resume cada partida, trae un entrenador para los héroes difíciles y tiene los macros de siempre, que se pueden apagar.

![Aviso en pantalla con Roshan, el Tormentor y dos runas](docs/aviso.png)

## Qué muestra

| Objetivo | Cuándo sale (parche 7.42a) |
| --- | --- |
| Roshan | Entre 8 y 11 minutos después de morir. Cada muerte resta 1 minuto, hasta un mínimo de 5. |
| Égida | Caduca a los 5 minutos de recogerla. |
| Tormentor | A los 15:00, y 10 minutos después de cada muerte. |
| Runas de poder | A los 6:00 y cada 2 minutos. |
| Runas de agua | A los 2:00 y a los 4:00. |
| Runas de recompensa | A los 0:00 y cada 4 minutos. |
| Santuarios de sabiduría | A los 7:00 y cada 7 minutos. |
| Lotos curativos | A los 3:00 y cada 3 minutos. |
| Oleadas con catapulta | A los 5:00 y cada 5 minutos. Desde los 30:00, cada 2:30. |
| Stackear campamentos | Cada minuto desde el 1:53: los campamentos grandes al segundo 53, los medianos al 54 y los pequeños al 55. |
| Glifo enemigo | Dos cargas, y cada una tarda 6 minutos en volver. |
| Buyback enemigo | Vuelve a los 8 minutos de usarlo. |

El aviso para stackear sale 10 segundos antes, para que te dé tiempo a llegar. Los segundos se cambian en TIMERS, y ahí también se apaga. Lo que sale a la vez se dice en una sola frase.

En Turbo cambian algunos tiempos. El programa lo deduce del oro pasivo, y también se puede elegir a mano. Valve no publica cuándo salen las catapultas en Turbo, ni cuánto tardan ahí el glifo y el buyback: se usan los tiempos normales.

Si Valve cambia los tiempos, basta con corregir `timings.json`, que está al lado del programa. No hace falta volver a compilar.

El glifo y el buyback se cuentan cuando el juego los anuncia, o con un atajo que eliges en TIMERS. El programa no sabe si un enemigo tiene oro para el buyback, solo si ya puede volver a usarlo. Si el primer glifo sale antes del minuto 12, pone "como mucho 1 carga", porque Valve no dice con cuántas se empieza.

**Rival perdido:** pulsa Alt+T cuando dejes de ver a tu rival del carril y el aviso cuenta cuánto lleva sin aparecer. A los 15 segundos te lo dice. Con la misma tecla lo quitas cuando vuelve, y si no, se quita solo a los 90 segundos. Lo apuntas tú: no usa ningún dato del juego y no tiene riesgo.

**Enemigos perdidos, automático:** se enciende en TIMERS y viene apagado. Dota le manda al programa los enemigos que se ven en tu minimapa, y con eso avisa:

- hasta los 12:00, si tu rival del carril o el de medio lleva 15 segundos sin verse o aparece en otro carril;
- hasta los 12:00, si cualquier otro enemigo viene a tu carril;
- toda la partida, si no se ve a ningún enemigo desde hace 15 segundos.

De lo que está en la niebla no sabe nada, igual que tú. Al encenderlo hay que reiniciar Dota una vez, y al lado del interruptor pone si ya funciona. **Tiene riesgo:** el acuerdo de Steam (4.B) prohíbe programas no autorizados que den ventaja, y Valve no ha aprobado estos avisos.

## Elegir héroe

En la pestaña **DRAFT** marcas los héroes que ya eligió el rival y salen los mejores contra ellos, con los tuyos primero.

- **Marcar:** clic en la foto, o escribe el nombre y pulsa Intro. Con el botón derecho marcas los de tu equipo y los baneados, que ya no salen en la lista. Se limpia sola al empezar la selección de otra partida.
- **Tus héroes:** los marcas con **Mis héroes**. Hasta que marques el primero, son los que has jugado con el programa abierto. Los cinco mejores salen arriba y el resto, con su estrella, entre los demás.
- **Los números:** debajo de cada rival van los puntos de victoria que el héroe gana o pierde contra él. El total les suma lo que ese héroe gana en general por encima del 50 %. Con pocas partidas, la ventaja se acerca a cero a propósito.
- **Los papeles** (Carry, Support, Iniciador) son los que Valve da a cada héroe. Unos pocos no tienen ninguno de los tres y solo salen en **Todos**.

Los datos se cuentan en [OpenDota](https://www.opendota.com/), con las partidas clasificatorias del último mes, hasta 300.000. La primera vez tienes que pulsar **Descargar**; después se renuevan solos cada semana al abrir la pestaña. No se envía tu cuenta ni la de nadie.

El programa no enseña el nombre, el historial ni las rachas de los demás jugadores: Valve [los oculta](https://dev.overwolf.com/ow-native/guides/game-compliance/dota-2/) hasta que acaba la selección.

## Notas, resumen y entrenador

- **Notas:** escríbelas en la página de cada héroe. Salen a la derecha del juego al elegirlo, y Alt+N las quita y las vuelve a poner.
- **Resumen:** al acabar la partida enseña tu oro y tus last hits por minuto, comparados con tus últimas 20 partidas. Las de práctica o con bots se guardan, pero no cuentan para la media. La pestaña **MATCHES** guarda hasta 200, en `%AppData%\Dota HotKeys\matches.json`. No salen de tu PC. Necesita la conexión con Dota.
- **Entrenador:** en la pestaña **ENTRENADOR** eliges uno de los 16 héroes difíciles y practicas sus combos con tus teclas. Cuenta el tiempo y los fallos, guarda tu mejor marca y puede esconder las teclas para que las recuerdes. No envía nada al juego.
  - Invoker tiene su propia práctica, con orbes e invocaciones.
  - Los demás son Arc Warden, Meepo, Tinker, Lone Druid, Visage, Earth Spirit, Ember Spirit, Storm Spirit, Void Spirit, Brewmaster, Shadow Fiend, Puck, Morphling, Kez y Tiny. Sus 70 combos son del parche 7.42a y están en `Trainer/HeroCombos.cs`; al cambiar un héroe en un parche, hay que repasar los suyos.

## Fotos animadas

Las fotos grandes y los vídeos de los héroes son los de tu propia instalación de Dota: el programa los lee de ahí y no los incluye. Si no encuentra Dota, usa las fotos fijas que trae, una por cada uno de los 128 héroes. Para moverlas hace falta [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/), que ya viene con Windows 11 y con casi todos los Windows 10.

## Ponerlo en marcha

1. Abre `Dota HotKeys.exe` y entra en **TIMERS**.
2. Pulsa **Conectar con Dota**. Crea un archivo en la carpeta de Dota para que el juego mande la hora de la partida.
3. En Steam, clic derecho en Dota 2 > Propiedades > Parámetros de lanzamiento, y pega `-gamestateintegration`.
4. En Dota, Vídeo > Modo de pantalla > **Ventana sin bordes**. En pantalla completa exclusiva no se ve nada encima del juego.
5. Reinicia Dota.

Sin ese paso también funciona: pulsa **Empezar en 0:00** cuando suene el cuerno.

### Atajos

| Tecla | Qué hace |
| --- | --- |
| Alt+H | Roshan acaba de morir |
| Alt+J | El Tormentor acaba de morir |
| Alt+K | Mostrar u ocultar el aviso |
| Alt+T | Tu rival del carril ha desaparecido, o ya volvió |
| Alt+N | Mostrar u ocultar las notas o el resumen |
| Alt+Inicio | Mostrar u ocultar la ventana |

Se cambian en TIMERS, donde también puedes poner uno para el glifo y otro para el buyback. Con Dota conectado, el juego avisa solo de la muerte de Roshan. La del Tormentor también debería llegar sola, pero no está comprobado en el parche actual: si no aparece, usa Alt+J.

## Cuentas y sanciones

- **Avisos:** usan [Game State Integration](https://developer.valvesoftware.com/wiki/Counter-Strike:_Global_Offensive_Game_State_Integration), la vía de Valve para que el juego mande datos. El programa no lee ni toca la memoria de Dota. Valve no ha aprobado de forma expresa los avisos de este tipo; en torneos, apágalos.
- **Macros:** el [acuerdo de Steam](https://store.steampowered.com/subscriber_agreement/) (4.C) prohíbe los macros. Vienen encendidos; se apagan con el interruptor **Macros activados** en la página de cualquier héroe.

## Compilar

Abre `Dota HotKeys.sln` con Visual Studio 2019 o posterior y .NET Framework 4.7.2. El proyecto `Tests` es un programa de consola: ejecútalo y termina con error si falla alguna prueba.

El macro de Invoker necesita `Invoker_Script.exe` y su carpeta `img` en `Dota HotKeys/Macros/Invoker`. No están en el repositorio; el `.ahk` se compila con AutoHotkey 1.1.

Las DLL de WebView2 que hay en `libs` son de Microsoft, con la licencia de `libs/WebView2-LICENSE.txt`.
