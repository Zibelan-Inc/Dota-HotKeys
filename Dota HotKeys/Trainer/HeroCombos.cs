using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Trainer
{
    /// <summary>Una tecla de un combo y lo que hace.</summary>
    public sealed class ComboStep
    {
        public GameKey Key { get; private set; }
        public string Name { get; private set; }

        public ComboStep(GameKey key, string name)
        {
            Key = key;
            Name = name;
        }
    }

    public sealed class HeroCombo
    {
        /// <summary>Con el que se guarda el mejor tiempo: no cambiarlo.</summary>
        public string Id { get; private set; }
        public string Name { get; private set; }
        /// <summary>Cuando se usa.</summary>
        public string When { get; private set; }
        public IList<ComboStep> Steps { get; private set; }

        /// <param name="steps">"Q Flux, attack {Ataque|Attack}": tecla y nombre, separados por comas.</param>
        internal HeroCombo(string id, string es, string en, string steps, string whenEs, string whenEn)
        {
            Id = id;
            Name = Txt.Get(es, en);
            When = Txt.Get(whenEs, whenEn);
            Steps = Array.AsReadOnly(steps.Split(new[] { ", " }, StringSplitOptions.None).Select(Parse).ToArray());
        }

        private static ComboStep Parse(string step)
        {
            int space = step.IndexOf(' ');
            string name = Regex.Replace(step.Substring(space + 1), @"\{(.*?)\|(.*?)\}", m => Txt.Get(m.Groups[1].Value, m.Groups[2].Value));
            return new ComboStep(KeyOf(step.Substring(0, space)), name);
        }

        private static GameKey KeyOf(string text)
        {
            int ability = "QWEDFR".IndexOf(text, StringComparison.Ordinal);
            return ability >= 0 ? GameKey.Ability1 + ability : (GameKey)Enum.Parse(typeof(GameKey), text, true);
        }
    }

    /// <summary>Un heroe dificil con sus combos.</summary>
    public sealed class HeroDrill
    {
        /// <summary>Como lo llama Dota por dentro, igual que en HeroCatalog.</summary>
        public string HeroKey { get; private set; }
        public IList<HeroCombo> Combos { get; private set; }
        public string SeriesId { get { return HeroKey + "_series"; } }

        private HeroDrill(string heroKey, params HeroCombo[] combos)
        {
            HeroKey = heroKey;
            Combos = Array.AsReadOnly(combos);
        }

        /// <summary>
        /// Combos del parche 7.42a, sacados de guias publicas (dota2protracker, dotaguide.net,
        /// teamsmurf, dotafire, juked.gg, dotacoach...) y comparados uno a uno con las
        /// habilidades de ese parche: que la tecla sea la suya y que el orden se pueda hacer.
        /// Al cambiar un heroe en un parche, repasar los suyos.
        /// </summary>
        // Se crean cada vez para que salgan en el idioma puesto. Los nombres de las
        // habilidades y los objetos van en ingles, como los llaman los jugadores.
        public static IList<HeroDrill> All()
        {
            return new[]
            {
                new HeroDrill("arc_warden",
                    new HeroCombo("arc_flux_spark", "Flux y Spark Wraith", "Flux and Spark Wraith",
                        "Q Flux, E Spark Wraith, attack {Ataque|Attack}",
                        "Contra alguien solo: Flux no hace daño si tiene a otro al lado. La ralentización hace que el Spark Wraith acierte.",
                        "Against a lone enemy: Flux does no damage with another one next to him. The slow makes Spark Wraith land."),
                    new HeroCombo("arc_double_gleipnir_bloodthorn", "El doble ata, tú silencias", "Double roots, you silence",
                        "R Tempest Double, others {Elegir el doble|Select the double}, item1 Gleipnir, hero {Volver a Arc Warden|Back to Arc Warden}, item2 Bloodthorn",
                        "Para cazar a uno: el doble lo sujeta con su Gleipnir y tú lo silencias con Bloodthorn.",
                        "To catch one hero: the double roots him with its Gleipnir and you silence him with Bloodthorn."),
                    new HeroCombo("arc_double_gleipnir_full", "El doble lanza todo", "The double casts everything",
                        "R Tempest Double, others {Elegir el doble|Select the double}, item1 Gleipnir, Q Flux, E Spark Wraith, W Magnetic Field",
                        "Para empezar la pelea con el doble mientras tú te quedas a salvo.",
                        "To start the fight with the double while you stay safe."),
                    new HeroCombo("arc_double_flux", "Doble Flux y dos Wraith", "Double Flux, two Wraiths",
                        "Q Flux, R Tempest Double, others {Elegir el doble|Select the double}, Q Flux {(doble)|(double)}, E Spark Wraith {(doble)|(double)}, hero {Volver a Arc Warden|Back to Arc Warden}, E Spark Wraith",
                        "Para matar a uno solo sin objetos: los dos Flux se suman.",
                        "To kill a lone target without items: both Flux stack."),
                    new HeroCombo("arc_double_flux_field", "Doble Flux y Magnetic Field", "Double Flux, Magnetic Field",
                        "Q Flux, R Tempest Double, others {Elegir el doble|Select the double}, Q Flux {(doble)|(double)}, E Spark Wraith {(doble)|(double)}, hero {Volver a Arc Warden|Back to Arc Warden}, E Spark Wraith, others {Elegir el doble|Select the double}, W Magnetic Field {(doble)|(double)}",
                        "La versión larga: el doble acaba con Magnetic Field para rematar o proteger a los dos.",
                        "The long version: the double ends with Magnetic Field to finish the kill or protect both.")),

                new HeroDrill("meepo",
                    new HeroCombo("meepo_net_poof", "Earthbind y Poof en grupo", "Earthbind and group Poof",
                        "Q Earthbind, W Poof {(lanzado con Alt)|(alt-cast)}, attack {Ataque|Attack}",
                        "Un Meepo ya está junto al enemigo: con Poof en modo Alt, todos los demás le caen encima a la vez.",
                        "One Meepo is already next to the enemy: with Poof in alt-cast mode, all the others land on him at once."),
                    new HeroCombo("meepo_blink_poof_net", "Blink, Poof y Earthbind", "Blink, Poof and Earthbind",
                        "item1 Blink Dagger, W Poof {(lanzado con Alt)|(alt-cast)}, Q Earthbind, attack {Ataque|Attack}",
                        "Entras con el Meepo principal, llamas a los demás con Poof y sujetas al enemigo mientras llegan.",
                        "Jump in with the main Meepo, call the others with Poof and hold the enemy until they land."),
                    new HeroCombo("meepo_net_chain", "Cadena de Earthbind", "Earthbind chain",
                        "all {Elegir a todos|Select them all}, Q Earthbind {(1.er Meepo)|(1st Meepo)}, next {Meepo siguiente|Next Meepo}, Q Earthbind {(2.º Meepo)|(2nd Meepo)}, next {Meepo siguiente|Next Meepo}, Q Earthbind {(3.er Meepo)|(3rd Meepo)}",
                        "Con tres Meepos nadie se te escapa. En el juego, lanza cada red cuando la anterior esté acabando (2 s).",
                        "With three Meepos nobody gets away. In the game, throw each net as the previous one ends (2 s)."),
                    new HeroCombo("meepo_tab_poof_blink_3", "Poof con Tab y Blink (3)", "Tab-Poof and Blink (3)",
                        "others {Elegir a los clones|Select the clones}, W Poof {(clon 1)|(clone 1)}, next {Clon siguiente|Next clone}, W Poof {(clon 2)|(clone 2)}, hero {Meepo principal|Main Meepo}, item1 Blink Dagger, Q Earthbind",
                        "La entrada clásica con dos clones: haz Blink justo antes de que acabe el Poof y caeréis todos juntos.",
                        "The classic entry with two clones: Blink right before Poof ends and you all land together."),
                    new HeroCombo("meepo_tab_poof_blink_4", "Poof con Tab y Blink (4)", "Tab-Poof and Blink (4)",
                        "others {Elegir a los clones|Select the clones}, W Poof {(clon 1)|(clone 1)}, next {Clon siguiente|Next clone}, W Poof {(clon 2)|(clone 2)}, next {Clon siguiente|Next clone}, W Poof {(clon 3)|(clone 3)}, hero {Meepo principal|Main Meepo}, item1 Blink Dagger, Q Earthbind",
                        "La misma entrada con tres clones, desde el nivel 17.",
                        "The same entry with three clones, from level 17.")),

                new HeroDrill("tinker",
                    new HeroCombo("tinker_march_loop", "Ciclo de March y Rearm", "March and Rearm loop",
                        "F Keen Conveyance, W March of the Machines, R Rearm",
                        "Para empujar líneas: teletransporte, March sobre la oleada, Rearm y a la siguiente.",
                        "To push lanes: teleport, March over the wave, Rearm and on to the next one."),
                    new HeroCombo("tinker_bottle_loop", "Bottle y vuelta al mapa", "Bottle and back",
                        "item1 Bottle, F Keen Conveyance {(a la base)|(home)}, R Rearm, F Keen Conveyance {(al mapa)|(back)}",
                        "Para recargar en la fuente y volver enseguida.",
                        "To refill at the fountain and come straight back."),
                    new HeroCombo("tinker_tree_march", "March desde los árboles", "March from the trees",
                        "F Keen Conveyance, item1 Blink Dagger, W March of the Machines, E Deploy Turrets, R Rearm",
                        "Para farmear una línea sin que te vean: Blink a los árboles y Rearm escondido.",
                        "To farm a lane unseen: Blink into the trees and Rearm out of sight."),
                    new HeroCombo("tinker_hex_laser", "Hex y dos Laser", "Hex and two Lasers",
                        "item1 Blink Dagger, item2 Scythe of Vyse, Q Laser, R Rearm, Q Laser",
                        "Para matar a uno, con Rearm a nivel 3: los dos Laser caben dentro del hex.",
                        "To kill one hero, with level 3 Rearm: both Lasers fit inside the hex."),
                    new HeroCombo("tinker_full_cycle", "Ciclo completo dos veces", "Full cycle twice",
                        "W March of the Machines, E Deploy Turrets, Q Laser, R Rearm, W March of the Machines, E Deploy Turrets, Q Laser",
                        "Para defender la base o en peleas largas. Gasta mucho maná.",
                        "For high-ground defence or long fights. It needs a lot of mana.")),

                new HeroDrill("lone_druid",
                    new HeroCombo("ld_bear_root_roar", "Raíz del oso y Roar", "Bear root into Roar",
                        "others {Elegir el oso|Select the bear}, attack {Ataque del oso|Bear attack}, hero {Volver al druida|Back to the druid}, E Savage Roar",
                        "El oso pega hasta enraizar (5 golpes) y entonces Savage Roar. El oso también ruge: quédate detrás.",
                        "The bear hits until it roots (5 hits), then Savage Roar. The bear roars too, so stay behind."),
                    new HeroCombo("ld_stacks_entangle_roar", "Oso, Entangle y Roar", "Bear, Entangle and Roar",
                        "others {Elegir el oso|Select the bear}, attack {Ataque del oso|Bear attack}, hero {Volver al druida|Back to the druid}, Q Entangle, E Savage Roar",
                        "Con 3 golpes del oso, Entangle completa los 5 y enraíza al momento. Después, Savage Roar.",
                        "After 3 bear hits, Entangle completes the 5 and roots at once. Then Savage Roar."),
                    new HeroCombo("ld_true_form_all_in", "True Form a fondo", "True Form all-in",
                        "R True Form, others {Elegir el oso|Select the bear}, attack {Ataque del oso|Bear attack}, hero {Volver al druida|Back to the druid}, Q Entangle, E Savage Roar, attack {Ataque|Attack}",
                        "Cuando ves venir la pelea: transfórmate antes, porque tarda casi 2 segundos.",
                        "When you see the fight coming: transform first, it takes almost 2 seconds.")),

                new HeroDrill("visage",
                    new HeroCombo("visage_chill_soul", "Chill, golpe y Soul", "Chill, hit and Soul",
                        "Q Grave Chill, attack {Ataque|Attack}, W Soul Assumption",
                        "En la línea: ralentiza, pega hasta tener cargas y remata con Soul Assumption.",
                        "In lane: slow him, hit until you have charges and finish with Soul Assumption."),
                    new HeroCombo("visage_grave_gank", "Llegar volando y rematar", "Fly in and finish",
                        "F Silent as the Grave, Q Grave Chill, attack {Ataque|Attack}, W Soul Assumption",
                        "Para cazar: vuelas por encima del terreno, y el primer hechizo acaba el vuelo.",
                        "To gank: fly over the terrain; the first spell ends the flight."),
                    new HeroCombo("visage_two_stuns", "Dos stuns de familiares", "Two familiar stuns",
                        "others {Elegir a los familiares|Select the familiars}, Q Stone Form {(1.º)|(1st)}, next {Familiar siguiente|Next familiar}, Q Stone Form {(2.º)|(2nd)}",
                        "En el juego, lanza el segundo cuando el primero esté acabando: 0,8 s después a nivel 1 y 1,2 s a nivel 3.",
                        "In the game, use the second one as the first ends: 0.8 s later at level 1, 1.2 s at level 3."),
                    new HeroCombo("visage_four_stuns", "Cadena de cuatro stuns", "Four-stun chain",
                        "D Stone Form {(1.º)|(1st)}, D Stone Form {(2.º)|(2nd)}, R Summon Familiars, D Stone Form {(3.º)|(3rd)}, D Stone Form {(4.º)|(4th)}",
                        "Pelea grande con Summon Familiars listo: los nuevos llegan con Stone Form preparado.",
                        "Big fight with Summon Familiars ready: the new ones come with Stone Form ready."),
                    new HeroCombo("visage_level6_all_in", "Todo o nada a nivel 6", "Level 6 all-in",
                        "Q Grave Chill, others {Elegir a los familiares|Select the familiars}, attack {Ataque|Attack}, hero {Volver a Visage|Back to Visage}, W Soul Assumption, others {Elegir a los familiares|Select the familiars}, Q Stone Form {(1.º)|(1st)}, next {Familiar siguiente|Next familiar}, Q Stone Form {(2.º)|(2nd)}",
                        "Para matar en la línea en cuanto tienes familiares: los stuns, cuando intente huir.",
                        "Lane kill as soon as you have familiars: save the stuns for when he runs.")),

                new HeroDrill("earth_spirit",
                    new HeroCombo("earth_spirit_roll_kick", "Rodar y patear de vuelta", "Roll and kick back",
                        "W Rolling Boulder, D Stone Remnant, Q Boulder Smash",
                        "Pon la piedra delante mientras empieza a rodar, y patea al enemigo hacia los tuyos.",
                        "Drop the stone ahead as the roll starts, then kick the enemy towards your team."),
                    new HeroCombo("earth_spirit_slow_silence", "Ralentizar y silenciar", "Slow into silence",
                        "D Stone Remnant, Q Boulder Smash, E Geomagnetic Grip",
                        "A distancia: la piedra lo ralentiza al ir y lo silencia al volver.",
                        "From range: the stone slows him on the way out and silences him on the way back."),
                    new HeroCombo("earth_spirit_silence_roll_kick", "Silenciar, rodar y patear", "Silence, roll and kick",
                        "D Stone Remnant, E Geomagnetic Grip, W Rolling Boulder, Q Boulder Smash",
                        "Contra los que se escapan con hechizos: pon la piedra detrás de él y tráela para silenciarlo.",
                        "Against heroes who escape with spells: put the stone behind him and pull it through."),
                    new HeroCombo("earth_spirit_teamfight_opener", "Abrir la pelea de equipo", "Teamfight opener",
                        "W Rolling Boulder, D Stone Remnant, R Magnetize, D Stone Remnant, E Geomagnetic Grip",
                        "La segunda piedra silencia a todos los que tengan Magnetize.",
                        "The second stone silences everyone under Magnetize."),
                    new HeroCombo("earth_spirit_full_kill", "Combo completo", "Full kill combo",
                        "D Stone Remnant, W Rolling Boulder, R Magnetize, D Stone Remnant, Q Boulder Smash, D Stone Remnant, E Geomagnetic Grip",
                        "Contra uno solo, desde el nivel 6. Gasta tres piedras; la primera va en el camino.",
                        "Single target, from level 6. It uses three stones; the first one goes in your path.")),

                new HeroDrill("ember_spirit",
                    new HeroCombo("ember_spirit_guard_sleight_chains", "Flame Guard, tajo y raíz", "Flame Guard, slash, root",
                        "E Flame Guard, W Sleight of Fist, Q Searing Chains",
                        "El básico: lanza Searing Chains en mitad del tajo, cuando estás junto al enemigo.",
                        "The basic one: cast Searing Chains mid-slash, while you are next to the enemy."),
                    new HeroCombo("ember_spirit_triple_remnant", "Tres Remnants a la vez", "Triple Remnant burst",
                        "R Fire Remnant {(1.º)|(1st)}, R Fire Remnant {(2.º)|(2nd)}, R Fire Remnant {(3.º)|(3rd)}, D Activate Fire Remnant",
                        "Los tres en el mismo sitio y actívalos. No te queda ninguno para escapar.",
                        "All three on the same spot, then activate. You keep none to escape."),
                    new HeroCombo("ember_spirit_sleight_remnant_out", "Tajo, raíz y salida", "Slash, root and leave",
                        "W Sleight of Fist, R Fire Remnant, Q Searing Chains, D Activate Fire Remnant",
                        "Pegar y salir: manda el Remnant a un sitio seguro durante el tajo. Hay que ser muy rápido.",
                        "Hit and run: send the Remnant somewhere safe during the slash. You must be very quick."),
                    new HeroCombo("ember_spirit_remnant_dive", "Entrar con Fire Remnant", "Remnant dive",
                        "E Flame Guard, R Fire Remnant, D Activate Fire Remnant, Q Searing Chains, W Sleight of Fist",
                        "Para matar desde el nivel 6: viajas hasta el enemigo y lo enraízas al llegar.",
                        "Kill from level 6: travel to the enemy and root him on arrival."),
                    new HeroCombo("ember_spirit_chains_vessel_remnant", "Raíz, Vessel y persecución", "Root, Vessel and chase",
                        "W Sleight of Fist, Q Searing Chains, item1 Spirit Vessel, R Fire Remnant, D Activate Fire Remnant",
                        "Contra el que huye: enraízalo desde lejos y síguelo con el Remnant.",
                        "Against a fleeing hero: root him from range and follow with the Remnant.")),

                new HeroDrill("storm_spirit",
                    new HeroCombo("storm_spirit_basic_gank", "Gank básico", "Basic gank",
                        "R Ball Lightning, W Electric Vortex, Q Static Remnant, attack {Ataque|Attack}",
                        "Desde el nivel 6: suelta el Remnant a tus pies mientras lo atraes.",
                        "From level 6: drop the Remnant at your feet while you pull him."),
                    new HeroCombo("storm_spirit_bkb_zip", "Entrar con BKB", "Zip with BKB",
                        "R Ball Lightning, item1 Black King Bar, W Electric Vortex, Q Static Remnant, attack {Ataque|Attack}",
                        "Contra muchos stuns: BKB se pulsa durante el viaje, no al llegar.",
                        "Against many stuns: press BKB during the zip, not after landing."),
                    new HeroCombo("storm_spirit_attack_weave", "Un ataque tras cada hechizo", "Attack after every spell",
                        "R Ball Lightning, attack {Ataque|Attack}, W Electric Vortex, attack {Ataque|Attack}, Q Static Remnant, attack {Ataque|Attack}",
                        "El combo principal: cada hechizo carga un ataque de Overload. No gastes ninguno.",
                        "The main combo: every spell charges an Overload attack. Do not waste any."),
                    new HeroCombo("storm_spirit_orchid_zip", "Entrar con Orchid", "Zip with Orchid",
                        "R Ball Lightning, item1 Orchid Malevolence, W Electric Vortex, attack {Ataque|Attack}, Q Static Remnant, attack {Ataque|Attack}",
                        "Contra los que escapan con hechizos: silencia durante el viaje.",
                        "Against heroes who escape with spells: silence during the zip."),
                    new HeroCombo("storm_spirit_second_zip", "Pelea larga, segundo viaje", "Long fight, second zip",
                        "R Ball Lightning, attack {Ataque|Attack}, W Electric Vortex, attack {Ataque|Attack}, Q Static Remnant, attack {Ataque|Attack}, R Ball Lightning, attack {Ataque|Attack}",
                        "Si aguanta el combo, un viaje corto encima de él vuelve a cargar Overload.",
                        "If he survives, a short zip on top of him charges Overload again.")),

                new HeroDrill("void_spirit",
                    new HeroCombo("void_spirit_step_pulse_step", "Entrar, pulso y salir", "Step in, pulse, step out",
                        "R Astral Step, E Resonant Pulse, R Astral Step",
                        "Para castigar sin riesgo: una carga para entrar y otra para salir.",
                        "Safe poke: one charge in, one charge out."),
                    new HeroCombo("void_spirit_step_remnant_dissimilate", "Paso, Remnant y desvanecer", "Step, Remnant, vanish",
                        "R Astral Step, Q Aether Remnant, W Dissimilate",
                        "El paso lo ralentiza y así el Remnant acierta. Dissimilate, para pegar o para salir.",
                        "The step slows him so the Remnant lands. Dissimilate to hit him or to leave."),
                    new HeroCombo("void_spirit_euls_remnant", "Eul's y Remnant seguro", "Eul's into sure Remnant",
                        "item1 Eul's Scepter, Q Aether Remnant, W Dissimilate",
                        "Con Eul's no puede esquivar: el Remnant lo agarra al caer.",
                        "With Eul's he cannot dodge: the Remnant grabs him as he lands."),
                    new HeroCombo("void_spirit_remnant_double_step", "Remnant y doble paso", "Remnant first, double step",
                        "Q Aether Remnant, R Astral Step, E Resonant Pulse, attack {Ataque|Attack}, R Astral Step",
                        "Más daño contra uno. Gasta los dos pasos: solo te queda Dissimilate para salir.",
                        "More damage on one target. It uses both steps: only Dissimilate is left to escape."),
                    new HeroCombo("void_spirit_full_combo", "Combo con doble paso", "Full double step combo",
                        "R Astral Step, E Resonant Pulse, attack {Ataque|Attack}, Q Aether Remnant, attack {Ataque|Attack}, R Astral Step",
                        "El combo principal para matar desde el nivel 6.",
                        "The main kill combo from level 6.")),

                new HeroDrill("brewmaster",
                    new HeroCombo("brewmaster_brew_clap_split", "Barril, golpe y división", "Brew, clap and split",
                        "W Cinder Brew, Q Thunder Clap, R Primal Split",
                        "El daño de Thunder Clap prende la cerveza: por eso va después del barril.",
                        "Thunder Clap ignites the brew: that is why it comes after it."),
                    new HeroCombo("brewmaster_blink_initiation", "Entrar con Blink", "Blink initiation",
                        "item1 Blink Dagger, W Cinder Brew, Q Thunder Clap, R Primal Split",
                        "Para empezar una pelea de equipo.",
                        "To start a teamfight."),
                    new HeroCombo("brewmaster_brew_urn_blink", "Barril, Urn, Blink y división", "Brew, Urn, Blink, split",
                        "W Cinder Brew, item1 Urn of Shadows, item2 Blink Dagger, Q Thunder Clap, R Primal Split",
                        "Empezando desde lejos. Si te pegan antes, Blink se bloquea 3 segundos.",
                        "Starting from range. If they hit you first, Blink is locked for 3 seconds."),
                    new HeroCombo("brewmaster_boulder_cyclone", "Boulder, siguiente y Cyclone", "Boulder, next, Cyclone",
                        "R Primal Split, Q Hurl Boulder {(tierra)|(Earth)}, next {Panda siguiente|Next brewling}, W Cyclone {(tormenta)|(Storm)}",
                        "Controla a dos a la vez: el de tierra aturde a uno y el de tormenta levanta a otro.",
                        "Control two at once: Earth stuns one and Storm lifts another."),
                    new HeroCombo("brewmaster_split_focus", "División y todos al carry", "Split and focus the carry",
                        "W Cinder Brew, Q Thunder Clap, R Primal Split, Q Hurl Boulder {(tierra)|(Earth)}, next {Panda siguiente|Next brewling}, W Cyclone {(tormenta)|(Storm)}, all {Elegir a los tres|Select all three}, attack {Ataque|Attack}",
                        "Tierra aturde al carry, tormenta levanta al support y los tres pegan al carry.",
                        "Earth stuns the carry, Storm lifts the support and all three hit the carry.")),

                new HeroDrill("nevermore",
                    new HeroCombo("nevermore_triple_raze", "Tres Shadowraze", "Triple raze",
                        "Q Shadowraze {(cerca)|(near)}, W Shadowraze {(medio)|(medium)}, E Shadowraze {(lejos)|(far)}",
                        "Cada raze que acierta sube el daño del siguiente. Así, para el que huye; al revés, para el que viene.",
                        "Each raze that hits makes the next one stronger. This order for a fleeing enemy; reverse it if he comes."),
                    new HeroCombo("nevermore_razes_requiem", "Tres razes y Requiem", "Triple raze and Requiem",
                        "Q Shadowraze {(cerca)|(near)}, W Shadowraze {(medio)|(medium)}, E Shadowraze {(lejos)|(far)}, R Requiem of Souls",
                        "Para matar desde el nivel 6 con muchas almas.",
                        "To kill from level 6 with many souls."),
                    new HeroCombo("nevermore_feast_razes_attack", "Feast, razes y ataque", "Feast, razes and attack",
                        "D Feast of Souls, Q Shadowraze {(cerca)|(near)}, W Shadowraze {(medio)|(medium)}, E Shadowraze {(lejos)|(far)}, attack {Ataque|Attack}",
                        "Feast primero: las almas que da suben el daño de cada raze.",
                        "Feast first: the souls it gives add damage to every raze."),
                    new HeroCombo("nevermore_euls_blink_requiem", "Eul's, Blink y Requiem", "Eul's, Blink and Requiem",
                        "item1 Eul's Scepter, item2 Blink Dagger, R Requiem of Souls",
                        "En el juego, empieza Requiem unos 0,8 s después de levantarlo: explota justo cuando cae.",
                        "In the game, start Requiem about 0.8 s after lifting him: it goes off as he lands."),
                    new HeroCombo("nevermore_bkb_blink_requiem", "BKB, Blink, Requiem y Feast", "BKB, Blink, Requiem, Feast",
                        "item1 Black King Bar, item2 Blink Dagger, R Requiem of Souls, D Feast of Souls, attack {Ataque|Attack}",
                        "La entrada normal a una pelea: BKB antes de saltar, para que nadie corte el Requiem.",
                        "The usual teamfight entry: BKB before the jump so nobody stops Requiem.")),

                new HeroDrill("puck",
                    new HeroCombo("puck_orb_escape", "Escapar con el orbe", "Orb escape",
                        "Q Illusory Orb, E Phase Shift, D Ethereal Jaunt",
                        "Lanza el orbe hacia un sitio seguro, escóndete y salta a él mientras vuela.",
                        "Throw the orb somewhere safe, hide and jump to it while it flies."),
                    new HeroCombo("puck_blink_rift_coil", "Blink, Rift y Coil", "Blink, Rift and Coil",
                        "item1 Blink Dagger, W Waning Rift, R Dream Coil",
                        "Waning Rift primero, para que no puedan responder con hechizos.",
                        "Waning Rift first, so they cannot answer with spells."),
                    new HeroCombo("puck_orb_first_engage", "Orbe primero y entrar", "Orb first, then jump in",
                        "Q Illusory Orb, item1 Blink Dagger, R Dream Coil, W Waning Rift, D Ethereal Jaunt",
                        "Entrar y salir: el orbe ya va por el camino de vuelta. Tienes unos 2,6 segundos.",
                        "Hit and run: the orb is already on the way out. You have about 2.6 seconds."),
                    new HeroCombo("puck_full_initiation", "Entrada completa", "Full initiation",
                        "item1 Blink Dagger, W Waning Rift, R Dream Coil, Q Illusory Orb, E Phase Shift, D Ethereal Jaunt",
                        "Silencias, atas a todos y sales con el orbe.",
                        "Silence them, leash everyone and leave with the orb.")),

                new HeroDrill("morphling",
                    new HeroCombo("morphling_ethereal_shotgun", "Shotgun clásico", "Shotgun",
                        "item1 Ethereal Blade, W Adaptive Strike, Q Waveform",
                        "Con mucha agilidad. No ataques en medio: en forma etérea no recibe daño físico.",
                        "With high agility. Do not attack in between: an ethereal target takes no physical damage."),
                    new HeroCombo("morphling_waveform_strike", "Waveform y Adaptive Strike", "Waveform and Strike",
                        "Q Waveform, W Adaptive Strike, attack {Ataque|Attack}",
                        "Sin objetos, contra un support débil.",
                        "No items needed, against a fragile support."),
                    new HeroCombo("morphling_waveform_shotgun", "Shotgun con Waveform", "Waveform shotgun",
                        "Q Waveform, item1 Ethereal Blade, W Adaptive Strike",
                        "Si está lejos: puedes usar Ethereal Blade durante el Waveform.",
                        "When he is far: you can use Ethereal Blade during Waveform."),
                    new HeroCombo("morphling_full_shotgun_shift", "Shotgun con Attribute Shift", "Shotgun with shifts",
                        "D {Pasar a agilidad|Shift to agility}, item1 Ethereal Blade, W Adaptive Strike, Q Waveform, F {Pasar a fuerza|Shift to strength}",
                        "Agilidad unos segundos antes de la pelea, y fuerza enseguida para aguantar la respuesta.",
                        "Agility a few seconds before the fight, and strength right after to survive the reply.")),

                new HeroDrill("kez",
                    new HeroCombo("kez_claw_echo_impale", "Claw, Echo y empalar", "Claw, Echo and impale",
                        "W Grappling Claw, Q Echo Slash, attack {Ataque|Attack}, E Kazurai Katana",
                        "Empiezas con la katana: acumula sangrado y empálalo al final.",
                        "Start with the katana: stack the bleed and impale at the end."),
                    new HeroCombo("kez_sai_into_katana", "De sai a katana", "Sai into katana",
                        "W Talon Toss, Q Falcon Rush, D Switch Discipline, attack {Ataque|Attack}",
                        "Empiezas con los sai: silencias, activas Falcon Rush y pegas con la katana.",
                        "Start with the sai: silence, turn on Falcon Rush and hit with the katana."),
                    new HeroCombo("kez_ravens_veil_ambush", "Emboscada con Raven's Veil", "Raven's Veil ambush",
                        "R Raven's Veil, D Switch Discipline, W Grappling Claw, Q Echo Slash, attack {Ataque|Attack}",
                        "Empiezas con los sai: te haces invisible, cambias a katana y caes sobre el de atrás.",
                        "Start with the sai: go invisible, switch to the katana and jump on the backline."),
                    new HeroCombo("kez_scepter_raptor_chain", "Scepter con Raptor Dance", "Scepter with Raptor Dance",
                        "D Switch Discipline, Q Falcon Rush, W Talon Toss, D Switch Discipline, Q Echo Slash, R Raptor Dance",
                        "Con Aghanim's Scepter, empezando con la katana: cada habilidad recarga el cambio de arma.",
                        "With Aghanim's Scepter, starting with the katana: every ability refreshes the switch."),
                    new HeroCombo("kez_scepter_veil_chain", "Scepter con Raven's Veil", "Scepter with Raven's Veil",
                        "D Switch Discipline, Q Falcon Rush, R Raven's Veil, attack {Ataque|Attack}, D Switch Discipline, W Grappling Claw, Q Echo Slash",
                        "Con Aghanim's Scepter, empezando con la katana: Raven's Veil marca, y el ataque aturde.",
                        "With Aghanim's Scepter, starting with the katana: Raven's Veil marks them and the attack stuns.")),

                new HeroDrill("tiny",
                    new HeroCombo("tiny_avalanche_toss_attack", "Avalanche, Toss y ataque", "Avalanche, Toss, attack",
                        "Q Avalanche, W Toss, attack {Ataque|Attack}",
                        "Avalanche primero: el stun lo sujeta para lanzarlo.",
                        "Avalanche first: the stun holds him for the Toss."),
                    new HeroCombo("tiny_blink_avalanche_toss", "Blink, Avalanche y Toss", "Blink, Avalanche and Toss",
                        "item1 Blink Dagger, Q Avalanche, W Toss, attack {Ataque|Attack}",
                        "Cae pegado al objetivo: Toss agarra al que esté más cerca.",
                        "Land right next to the target: Toss grabs the nearest unit."),
                    new HeroCombo("tiny_blink_tree_throw", "Blink y Tree Throw", "Blink and Tree Throw",
                        "E Tree Grab, item1 Blink Dagger, Q Avalanche, W Toss, E Tree Throw",
                        "Coge el árbol antes de saltar. Lánzalo solo si lo mata; si no, quédatelo y pega.",
                        "Grab the tree before jumping. Throw it only if it kills; otherwise keep it and hit."),
                    new HeroCombo("tiny_full_bkb_combo", "Combo completo con BKB", "Full combo with BKB",
                        "E Tree Grab, item1 Black King Bar, item2 Blink Dagger, Q Avalanche, W Toss, attack {Ataque|Attack}",
                        "Pelea de equipo contra muchos stuns: BKB justo antes de saltar.",
                        "Teamfight against many stuns: BKB right before the jump."))
            };
        }
    }
}
