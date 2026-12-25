using System;
using System.Collections.Generic;
using System.Linq;

namespace Dota_HotKeys.Trainer
{
    /// <summary>Hechizo de Invoker y los tres orbes que lo forman, en cualquier orden.</summary>
    public sealed class InvokerSpell
    {
        public string Name { get; private set; }
        /// <summary>Q, W y E: Quas, Wex y Exort.</summary>
        public string Orbs { get; private set; }

        private InvokerSpell(string name, string orbs)
        {
            Name = name;
            Orbs = orbs;
        }

        // Los jugadores los llaman por su nombre en ingles tambien en espanol.
        public static readonly InvokerSpell ColdSnap = new InvokerSpell("Cold Snap", "QQQ");
        public static readonly InvokerSpell GhostWalk = new InvokerSpell("Ghost Walk", "QQW");
        public static readonly InvokerSpell IceWall = new InvokerSpell("Ice Wall", "QQE");
        public static readonly InvokerSpell Emp = new InvokerSpell("EMP", "WWW");
        public static readonly InvokerSpell Tornado = new InvokerSpell("Tornado", "QWW");
        public static readonly InvokerSpell Alacrity = new InvokerSpell("Alacrity", "WWE");
        public static readonly InvokerSpell SunStrike = new InvokerSpell("Sun Strike", "EEE");
        public static readonly InvokerSpell ForgeSpirit = new InvokerSpell("Forge Spirit", "QEE");
        public static readonly InvokerSpell ChaosMeteor = new InvokerSpell("Chaos Meteor", "WEE");
        public static readonly InvokerSpell DeafeningBlast = new InvokerSpell("Deafening Blast", "QWE");

        public static readonly IList<InvokerSpell> All = Array.AsReadOnly(new[]
        {
            ColdSnap, GhostWalk, IceWall, Emp, Tornado, Alacrity, SunStrike, ForgeSpirit, ChaosMeteor, DeafeningBlast
        });

        /// <summary>El hechizo de esos tres orbes.</summary>
        public static InvokerSpell From(IEnumerable<char> orbs)
        {
            string sorted = Sort(orbs);
            return All.First(s => Sort(s.Orbs) == sorted);
        }

        private static string Sort(IEnumerable<char> orbs)
        {
            return new string(orbs.OrderBy(o => "QWE".IndexOf(o)).ToArray());
        }
    }

    /// <summary>Una serie de hechizos que hay que lanzar en orden.</summary>
    public sealed class InvokerCombo
    {
        /// <summary>Con el que se guarda el mejor tiempo.</summary>
        public string Id { get; private set; }
        public string Es { get; private set; }
        public string En { get; private set; }
        public IList<InvokerSpell> Spells { get; private set; }

        private InvokerCombo(string id, string es, string en, params InvokerSpell[] spells)
        {
            Id = id;
            Es = es;
            En = en;
            Spells = Array.AsReadOnly(spells);
        }

        public static readonly IList<InvokerCombo> All = Array.AsReadOnly(new[]
        {
            new InvokerCombo("tornado-emp", "Tornado y EMP", "Tornado and EMP", InvokerSpell.Tornado, InvokerSpell.Emp),
            new InvokerCombo("snap-forge", "Cold Snap y espíritus", "Cold Snap and spirits", InvokerSpell.ColdSnap, InvokerSpell.ForgeSpirit),
            new InvokerCombo("meteor-blast", "Meteoro y Blast", "Meteor and Blast", InvokerSpell.ChaosMeteor, InvokerSpell.DeafeningBlast),
            new InvokerCombo("strike-meteor-blast", "Eul: Sun Strike, meteoro y Blast", "Eul's: Sun Strike, Meteor, Blast",
                InvokerSpell.SunStrike, InvokerSpell.ChaosMeteor, InvokerSpell.DeafeningBlast),
            new InvokerCombo("tornado-emp-meteor-blast", "Tornado, EMP, meteoro y Blast", "Tornado, EMP, Meteor, Blast",
                InvokerSpell.Tornado, InvokerSpell.Emp, InvokerSpell.ChaosMeteor, InvokerSpell.DeafeningBlast)
        });
    }
}
