# Dota HotKeys

Programa de Windows que muestra encima de Dota 2 cuándo salen Roshan, el Tormentor, las runas y los demás objetivos, para llegar a tiempo. También guarda notas por héroe y tiene los macros de siempre, que se pueden apagar.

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

El aviso para stackear sale 10 segundos antes, para que te dé tiempo a llegar. Los segundos se cambian en TIMERS, y ahí también se apaga. Lo que sale a la vez se dice en una sola frase.

En Turbo cambian algunos tiempos. El programa lo deduce del oro pasivo, y también se puede elegir a mano. Valve no publica cuándo salen las catapultas en Turbo: se usan los tiempos normales.

Si Valve cambia los tiempos, basta con corregir `timings.json`, que está al lado del programa. No hace falta volver a compilar.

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
| Alt+Inicio | Mostrar u ocultar la ventana |

Se cambian en TIMERS. Con Dota conectado, el juego avisa solo de la muerte de Roshan. La del Tormentor también debería llegar sola, pero no está comprobado en el parche actual: si no aparece, usa Alt+J.

## Cuentas y sanciones

- **Avisos:** usan [Game State Integration](https://developer.valvesoftware.com/wiki/Counter-Strike:_Global_Offensive_Game_State_Integration), la vía de Valve para que el juego mande datos. El programa no lee ni toca la memoria de Dota. Valve no ha aprobado de forma expresa los avisos de este tipo; en torneos, apágalos.
- **Macros:** el [acuerdo de Steam](https://store.steampowered.com/subscriber_agreement/) (4.C) prohíbe los macros. Vienen encendidos; se apagan con el interruptor **Macros activados** en la página de cualquier héroe.

## Compilar

Abre `Dota HotKeys.sln` con Visual Studio 2019 o posterior y .NET Framework 4.7.2. El proyecto `Tests` es un programa de consola: ejecútalo y termina con error si falla alguna prueba.

El macro de Invoker necesita `Invoker_Script.exe` y su carpeta `img` en `Dota HotKeys/Macros/Invoker`. No están en el repositorio; el `.ahk` se compila con AutoHotkey 1.1.
