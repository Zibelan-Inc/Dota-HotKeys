using System;
using System.Collections.Generic;
using System.Linq;
using Dota_HotKeys.Class;
using Dota_HotKeys.Timers;

namespace Dota_HotKeys.Items
{
    /// <summary>El plan de un heroe en un rol contra unos rivales.</summary>
    public sealed class ItemGuide
    {
        /// <summary>Lo que cuesta lo bastante como para decirlo de viva voz.</summary>
        private const int WorthSaying = 1000;

        /// <summary>El unico de los de respuesta que no vale a distancia.</summary>
        private const string MeleeOnly = "bfury";

        private readonly ItemTable _table;
        private readonly HashSet<string> _said = new HashSet<string>();
        private string _mark = "";
        private ItemPlan _plan;
        private List<Answer> _answers = new List<Answer>();

        public ItemGuide(ItemTable table)
        {
            _table = table;
            Steps = new List<PlanStep>();
            Start = new List<GameItem>();
        }

        public HeroInfo Hero { get; private set; }
        public Position Role { get; private set; }
        public HeroBuild Build { get; private set; }
        /// <summary>Partidas de las que sale.</summary>
        public int Games { get; private set; }
        public List<GameItem> Start { get; private set; }
        /// <summary>Lo que toca, en orden; el primero es el siguiente.</summary>
        public List<PlanStep> Steps { get; private set; }
        public PlanStep Next { get { return Steps.FirstOrDefault(); } }
        /// <summary>Lo que queda por pagar del siguiente, sin contar el oro que se tiene.</summary>
        public int CostLeft { get; private set; }

        /// <summary>Lo que ayuda contra los rivales y aun no se tiene.</summary>
        public List<Answer> Against(ICollection<string> done, int most)
        {
            // Con bastantes partidas, lo que nadie compra con este heroe es que no le sirve.
            bool sure = Build != null && Build.FromMatches && Games >= HeroBuild.Enough;
            // Primero lo que ademas se compra con este heroe.
            return _answers.Where(a => sure ? _plan.Share(a.Item.Key) > 0 : a.Item.Key != MeleeOnly || Hero == null || Hero.Range != HeroRange.Ranged)
                .Where(a => !done.Contains(a.Item.Key) && !done.Any(d => _table.Contains(d, a.Item.Key)))
                .OrderByDescending(a => a.Weight * (0.4 + (_plan == null ? 0 : Math.Min(0.6, 2 * _plan.Share(a.Item.Key))))).Take(most).ToList();
        }

        /// <param name="watch">Lo que lleva; null para el plan desde cero.</param>
        public void Update(HeroInfo hero, HeroBuild build, Position role, IList<HeroInfo> rivals, ItemWatch watch)
        {
            string mark = (hero == null ? "" : hero.Key) + "|" + (build == null ? "" : build.TakenAt.Ticks.ToString()) + "|" + role + "|"
                + string.Join(",", rivals.Select(r => r.Key)) + "|" + (watch == null ? "" : watch.Mark + "|" + watch.Clock / 60);
            if (mark == _mark)
                return;
            if (hero != Hero)
                _said.Clear();
            _mark = mark;
            Hero = hero;
            Build = build;
            Steps = new List<PlanStep>();
            Start = new List<GameItem>();
            _plan = null;
            CostLeft = Games = 0;
            Role = build != null && build.FromMatches ? build.Best(role) : role;
            _answers = Answers.For(_table, rivals, (Role & Position.Core) == 0 && (Role & Position.Support) != 0);
            if (hero == null || build == null)
                return;
            _plan = new ItemPlan(build.Of(Role), _table, _answers);
            Games = _plan.Games;
            Start = _plan.Start(_table.StartingGold);
            Steps = _plan.Steps(watch == null ? new string[0] : (IEnumerable<string>)watch.Done, watch == null ? null : watch.Bag, watch == null ? (int?)null : watch.Clock);
            if (Next != null)
                CostLeft = watch == null ? Next.Item.Cost : watch.Bag.CostLeft(Next.Item, _table);
        }

        /// <summary>El objeto que ya se puede pagar, una sola vez; null si no hay que decir nada.</summary>
        /// <param name="keep">El oro que conviene guardar.</param>
        public GameItem TakeAffordable(int gold, int keep)
        {
            if (Next == null || Next.Item.Cost < WorthSaying || CostLeft <= 0 || gold - keep < CostLeft || !_said.Add(Next.Item.Key))
                return null;
            return Next.Item;
        }

        /// <summary>Otra partida con el mismo heroe.</summary>
        public void Forget()
        {
            _said.Clear();
        }
    }
}
