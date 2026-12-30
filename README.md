# Dota HotKeys

Programa de Windows que muestra encima de Dota 2 cuándo salen Roshan, el Tormentor, las runas y los demás objetivos, para llegar a tiempo. Solo avisa de lo que toca a tu rol. También ayuda a elegir héroe contra el rival, dice qué objetos comprar, dice en qué racha viene cada jugador, enseña tus notas al elegir héroe, resume cada partida y le pone nota, trae un entrenador para los héroes difíciles y tiene los macros de siempre, que se pueden apagar.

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
| Tu buyback | Desde el 30:00: listo, cuánto oro te falta o cuándo vuelve. |
| Tu TP | Desde el 10:00, si llevas un minuto sin él. |

El aviso para stackear sale 10 segundos antes, para que te dé tiempo a llegar. Los segundos se cambian en TIEMPOS, y ahí también se apaga. Lo que sale a la vez se dice en una sola frase.

En Turbo cambian algunos tiempos. El programa lo deduce del oro pasivo, y también se puede elegir a mano. Valve no publica cuándo salen las catapultas en Turbo, ni cuánto tardan ahí el glifo y el buyback: se usan los tiempos normales.

Si Valve cambia los tiempos, basta con corregir `timings.json`, que está al lado del programa. No hace falta volver a compilar.

El glifo y el buyback se cuentan cuando el juego los anuncia, o con un atajo que eliges en TIEMPOS. El programa no sabe si un enemigo tiene oro para el buyback, solo si ya puede volver a usarlo. Si el primer glifo sale antes del minuto 12, pone "como mucho 1 carga", porque Valve no dice con cuántas se empieza.

**Tu buyback y tu TP** salen de tus propios datos. El oro que pide para el buyback cuenta también el que se pierde al morir, y avisa cuando una compra te deja sin él. En Turbo empieza a los 18:00. Si vienes de una versión anterior a la 2.5, reinicia Dota una vez: hasta entonces no manda tus objetos.

### Según tu rol

En TIEMPOS eliges **Auto**, Carry, Mid, Offlane, Support o **Todo**. Cada rol oye y ve solo lo suyo:

| Aviso | Carry | Mid | Offlane | Support |
| --- | --- | --- | --- | --- |
| Runas de poder | | hasta el 30:00 | | hasta el 12:00 |
| Runas de agua | | sí | | |
| Runas de recompensa | | | | sí |
| Santuarios de sabiduría | | | hasta el 21:00 | sí |
| Lotos curativos | hasta el 6:00 | | hasta el 12:00 | sí |
| Oleadas con catapulta | sí | sí | sí | |
| Stackear | | | | hasta el 15:00 |
| Tu buyback | desde el 30:00 | desde el 30:00 | desde el 30:00 | desde el 40:00 |

Roshan, el Tormentor, el glifo, el buyback enemigo y el TP son para todos. El reparto sale de guías de la 7.42 ([Dota2ProTracker](https://dota2protracker.com/guides/role/mid), [Hotspawn](https://www.hotspawn.com/dota2/guide/dota-2-runes-guide) y otras); donde no dan un minuto, lo hemos puesto nosotros. Se cambia en `timings.json`, en `Positions`: el número es el último segundo en que se avisa, y 0 es toda la partida.

**Auto** lo deduce en cada partida: empieza por donde se suele jugar tu héroe y, desde el 2:30, mira en qué carril estás y tus last hits. Los casos dudosos espera a decidirlos a los 5:00. Mientras duda, avisa de todo lo que te podría tocar. Debajo de los botones pone de qué cree que juegas; si se equivoca, elígelo a mano. Sin conexión con Dota no puede saberlo.

**Rival perdido:** pulsa Alt+T cuando dejes de ver a tu rival del carril y el aviso cuenta cuánto lleva sin aparecer. A los 15 segundos te lo dice. Con la misma tecla lo quitas cuando vuelve, y si no, se quita solo a los 90 segundos. Lo apuntas tú: no usa ningún dato del juego y no tiene riesgo.

**Enemigos perdidos, automático:** se enciende en TIEMPOS y viene apagado. Dota le manda al programa los enemigos que se ven en tu minimapa, y con eso avisa:

- hasta los 12:00, si tu rival del carril o el de medio lleva 15 segundos sin verse o aparece en otro carril;
- hasta los 12:00, si cualquier otro enemigo viene a tu carril;
- toda la partida, si no se ve a ningún enemigo desde hace 15 segundos.

De lo que está en la niebla no sabe nada, igual que tú. Al encenderlo hay que reiniciar Dota una vez, y al lado del interruptor pone si ya funciona. **Tiene riesgo:** el acuerdo de Steam (4.B) prohíbe programas no autorizados que den ventaja, y Valve no ha aprobado estos avisos.

## Elegir héroe

En la pestaña **DRAFT** marcas los héroes que ya eligió el rival y salen los mejores contra ellos, con los tuyos primero.

- **Marcar:** clic en la foto, o escribe el nombre y pulsa Intro. Con el botón derecho marcas los de tu equipo y los baneados, que ya no salen en la lista. Se limpia sola al empezar la selección de otra partida.
- **Tus héroes:** los marcas con **Mis héroes**. Hasta que marques el primero, son los que has jugado con el programa abierto. Los cinco mejores salen arriba y el resto, con su estrella, entre los demás.
- **Los números:** debajo de cada rival van los puntos de victoria que el héroe gana o pierde contra él. El total les suma lo que ese héroe gana en general por encima del 50 %. Con pocas partidas, la ventaja se acerca a cero a propósito.
- **Las posiciones** (Carry, Mid, Offlane, Sup. 4 y Sup. 5) son en las que se juega cada héroe en la 7.42a, según [Dota2ProTracker](https://dota2protracker.com/) y [dotacoach](https://dotacoach.gg/en/heroes). Un héroe sale en todas las que supongan al menos una de cada ocho partidas suyas, más o menos. Están en `Class/HeroCatalog.cs`.

Los datos se cuentan en [OpenDota](https://www.opendota.com/), con las partidas clasificatorias del último mes, hasta 300.000. La primera vez tienes que pulsar **Descargar**; después se renuevan solos cada semana al abrir la pestaña. No se envía tu cuenta ni la de nadie.

En la lista, tus héroes llevan tus propios números: cuántas partidas tienes con cada uno y cuántas ganas.

## Objetos

La pestaña **OBJETOS** dice con qué empezar, qué hacer después y qué conviene contra los rivales de la partida.

- **En el juego:** al elegir héroe sale la compra inicial. Durante la partida, el aviso enseña el siguiente objeto y cuánto oro te falta, y dice en voz alta cuándo te llega. Si esa compra te deja sin buyback, lo pone. Alt+I enseña el plan entero. Cada cosa se apaga en la pestaña.
- **De dónde sale:** de las últimas partidas de profesionales con ese héroe en el parche, contadas en [OpenDota](https://www.opendota.com/), y de los de tu rol si hay bastantes. El porcentaje dice en cuántas se hizo cada objeto. Si empiezas otro camino que también se hace, el plan te sigue, y lo barato que te saltaste al principio deja de aconsejarlo. Con menos de 5 partidas, o sin internet, usa la guía que trae Dota.
- **Contra tus rivales:** mira qué hacen los héroes enemigos (evasión, invisibilidad, curación, ilusiones...) y propone el objeto que lo frena, entre los que se hacen con tu héroe. Qué hace cada héroe lo hemos puesto nosotros en `items.json`.
- **Qué se envía:** el número del héroe, y nada tuyo. Viene encendido; se apaga con **Mirar en OpenDota**. Lo descargado se guarda una semana.
- Los precios son de los archivos del parche 7.42a. Tras un parche se corrigen en `items.json`, sin volver a compilar.

Los iconos de los objetos y los de los avisos (Roshan, Tormentor, runas y demás) son los de tu instalación de Dota. Si no la encuentra, usa los que trae el programa en `Icons`, sacados del parche 7.42a.

Necesita la conexión con Dota para saber qué llevas. Sin ella, la pestaña sirve para mirar el plan de cualquier héroe.

## Rachas de los jugadores

La pestaña **JUGADORES** enseña tu racha, tus últimas 20 partidas y los héroes que más juegas. Cuando acaba la selección de héroes, enseña lo mismo de los diez de la partida, con el héroe de cada uno y cómo le va con él. En el juego sale una tarjeta a la izquierda hasta el 0:30; Alt+P la quita y la vuelve a poner.

**Durante la selección solo se ve lo tuyo.** Valve [esconde quiénes son los demás](https://dev.overwolf.com/ow-native/guides/game-compliance/dota-2/) hasta que acaba, y en 2024 [sancionó a usuarios de un programa que lo enseñaba](https://esports.gg/news/dota-2/dota-coach-mag-banned-overplus/). Hasta entonces, el programa no lo busca.

Viene apagado. Para encenderlo:

1. Hace falta la conexión con Dota (pestaña TIEMPOS). En JUGADORES, activa **Buscar rachas**. Tu racha sale en cuanto el programa te haya visto en una partida, porque así sabe cuál es tu cuenta.
2. Para ver las de la partida hace falta una clave de Steam, que es gratis. Pulsa **Conseguirla**, pega la clave y pulsa **Guardar**. Steam solo la da a cuentas que han gastado al menos 5 dólares.

- **De dónde sale:** Dota apunta en la carpeta de Steam en qué servidor juegas, y Steam dice con ese número quién está en la partida. Las partidas de cada uno las da [OpenDota](https://www.opendota.com/). No se lee la memoria del juego.
- **Qué se envía:** a OpenDota, tu número de cuenta y, al acabar la selección, los de la partida. A Steam, tu clave y el número del servidor. No se guarda nada de los demás.
- **La clave** se guarda cifrada con tu cuenta de Windows. No se la des a nadie.
- **Sin historial público:** quien no expone sus partidas en Dota sale así. Para que salgan las tuyas, activa "Exponer datos públicos de partidas" en los ajustes de Dota.
- Los héroes tardan unos dos minutos más que los nombres, porque Steam los manda con retraso.

La forma de encontrar a los jugadores está tomada de [claude-dota2-gcOverlay](https://github.com/Dimoniada/claude-dota2-gcOverlay), que la comprobó en una partida real. Aquí está escrita de nuevo y todavía sin probar en una.

## Notas, resumen y entrenador

- **Notas:** escríbelas en la página de cada héroe. Salen a la derecha del juego al elegirlo, y Alt+N las quita y las vuelve a poner.
- **Resumen:** al acabar la partida enseña tu oro y tus last hits por minuto, comparados con tus últimas 20 partidas con el mismo héroe. Si has jugado menos de 3 con él, compara con todas. Las de práctica o con bots se guardan, pero no cuentan para la media. La pestaña **PARTIDAS** guarda hasta 1000, en `%AppData%\Dota HotKeys\matches.json`. No salen de tu PC. Necesita la conexión con Dota.
- **Nota del 1 al 100:** sale en el resumen y en PARTIDAS, con lo que hiciste bien y lo que puedes mejorar. 50 es una partida corriente.
  - Compara tu oro, experiencia, last hits y muertes con los de la gente que juega ese héroe, según OpenDota. Si no hay datos, y siempre en Turbo, los compara con lo normal de tu rol.
  - La participación en las peleas y los last hits al 10:00 se comparan siempre con lo normal del rol. Esos valores son aproximados y los hemos puesto nosotros, en `Score/MatchScore.cs`.
  - A un support no se le miran los last hits, y le cuentan más las peleas y las muertes. Ganar suma, pero no manda. Morir con 1000 de oro sin gastar resta 3 puntos cada vez, hasta 9.
  - No tienen nota las partidas con bots, las de menos de 10 minutos ni las guardadas antes de la versión 2.7.
- **Muertes:** el resumen dice también cuándo y dónde moriste y con cuánto oro sin gastar; en rojo, desde 1000. En PARTIDAS, pulsa una partida para verlas todas. Desde el 30:00 no cuenta el oro que hay que guardar para el buyback.
- **Entrenador:** en la pestaña **ENTRENADOR** eliges uno de los 16 héroes difíciles y practicas sus combos con tus teclas. Cuenta el tiempo y los fallos, guarda tu mejor marca y puede esconder las teclas para que las recuerdes. No envía nada al juego.
  - Invoker tiene su propia práctica, con orbes e invocaciones.
  - Los demás son Arc Warden, Meepo, Tinker, Lone Druid, Visage, Earth Spirit, Ember Spirit, Storm Spirit, Void Spirit, Brewmaster, Shadow Fiend, Puck, Morphling, Kez y Tiny. Sus 70 combos son del parche 7.42a y están en `Trainer/HeroCombos.cs`; al cambiar un héroe en un parche, hay que repasar los suyos.

## Fotos animadas

Las fotos grandes y los vídeos de los héroes son los de tu propia instalación de Dota: el programa los lee de ahí y no los incluye. Si no encuentra Dota, usa las fotos fijas que trae, una por cada uno de los 128 héroes. Para moverlas hace falta [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/), que ya viene con Windows 11 y con casi todos los Windows 10.

## Idioma

El programa habla español e inglés, y de entrada usa el idioma de Windows. Se cambia con la rueda de arriba a la izquierda, en **IDIOMA**: los textos y la voz cambian al momento.

La voz la pone Windows. Si no tiene ninguna en ese idioma, los avisos suenan sin hablar y los ajustes lo dicen. Para añadirla: Configuración de Windows > Hora e idioma > Voz > Administrar voces > **Agregar voces**.

## Ponerlo en marcha

1. Abre `Dota HotKeys.exe` y entra en **TIEMPOS**.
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
| Alt+I | Mostrar u ocultar el plan de objetos |
| Alt+P | Mostrar u ocultar las rachas |
| Alt+Inicio | Mostrar u ocultar la ventana |

Se cambian en TIEMPOS (el de las rachas, en JUGADORES, y el de los objetos, en OBJETOS), donde también puedes poner uno para el glifo y otro para el buyback. Con Dota conectado, el juego avisa solo de la muerte de Roshan. La del Tormentor también debería llegar sola, pero no está comprobado en el parche actual: si no aparece, usa Alt+J.

## Cuentas y sanciones

- **Avisos:** usan [Game State Integration](https://developer.valvesoftware.com/wiki/Counter-Strike:_Global_Offensive_Game_State_Integration), la vía de Valve para que el juego mande datos. El programa no lee ni toca la memoria de Dota. Valve no ha aprobado de forma expresa los avisos de este tipo; en torneos, apágalos.
- **Rachas:** las de los demás salen solo cuando acaba la selección de héroes, que es cuando el juego ya dice quién es cada uno.
- **Macros:** el [acuerdo de Steam](https://store.steampowered.com/subscriber_agreement/) (4.C) prohíbe los macros. Vienen encendidos; se apagan con el interruptor **Macros activados** en la página de cualquier héroe.

## Compilar

Abre `Dota HotKeys.sln` con Visual Studio 2019 o posterior y .NET Framework 4.7.2. El proyecto `Tests` es un programa de consola: ejecútalo y termina con error si falla alguna prueba.

El macro de Invoker necesita `Invoker_Script.exe` y su carpeta `img` en `Dota HotKeys/Macros/Invoker`. No están en el repositorio; el `.ahk` se compila con AutoHotkey 1.1.

Las DLL de WebView2 que hay en `libs` son de Microsoft, con la licencia de `libs/WebView2-LICENSE.txt`.
