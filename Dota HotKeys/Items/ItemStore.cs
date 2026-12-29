using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using Dota_HotKeys.Class;

namespace Dota_HotKeys.Items
{
    /// <summary>
    /// Las compras de cada heroe: las busca cuando hacen falta, las guarda una semana en el
    /// PC y, si no hay, usa la guia que trae Dota.
    /// </summary>
    public sealed class ItemStore : IDisposable
    {
        private const int FreshDays = 7;
        private const int FewMatches = 5;

        private readonly string _folder;
        private readonly ItemTable _table;
        private readonly SynchronizationContext _ui;
        private readonly Func<string> _dota;
        private readonly BuildSource _source;
        private readonly ManualResetEvent _closing = new ManualResetEvent(false);
        private readonly Dictionary<string, HeroBuild> _known = new Dictionary<string, HeroBuild>();
        private readonly HashSet<string> _asked = new HashSet<string>();
        private readonly Queue<HeroInfo> _queue = new Queue<HeroInfo>();
        private bool _working;

        /// <summary>Crear en el hilo de la ventana.</summary>
        /// <param name="dota">Carpeta de Dota, o null.</param>
        public ItemStore(string folder, ItemTable table, string service, SynchronizationContext ui, Func<string> dota, Func<string, WebReply> get)
        {
            _folder = folder;
            _table = table;
            _ui = ui;
            _dota = dota;
            _source = new BuildSource(service, get, seconds => !_closing.WaitOne(TimeSpan.FromSeconds(seconds)));
            Online = true;
        }

        /// <summary>Se puede preguntar a OpenDota.</summary>
        public bool Online { get; set; }
        /// <summary>Por que fallo la ultima busqueda, o null.</summary>
        public string Problem { get; private set; }
        /// <summary>Llego algo. En el hilo de la ventana.</summary>
        public event Action Changed;

        public bool Searching(HeroInfo hero)
        {
            return hero != null && _asked.Contains(hero.Key) && _working;
        }

        /// <summary>Lo que se sabe de un heroe, o null. Si falta o es viejo, lo busca.</summary>
        public HeroBuild Get(HeroInfo hero)
        {
            if (hero == null)
                return null;
            HeroBuild build;
            if (!_known.TryGetValue(hero.Key, out build))
                _known[hero.Key] = build = Load(hero) ?? Guide(hero);
            bool fresh = build != null && build.FromMatches && DateTime.UtcNow - build.TakenAt < TimeSpan.FromDays(FreshDays) && _table.PatchSince <= Seconds(build.TakenAt);
            if (Online && !fresh && _asked.Add(hero.Key))
            {
                _queue.Enqueue(hero);
                Work();
            }
            return build;
        }

        /// <summary>Vuelve a intentarlo tras un fallo.</summary>
        public void Retry()
        {
            _asked.Clear();
            Problem = null;
        }

        private static long Seconds(DateTime utc)
        {
            return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private void Work()
        {
            if (_working || _queue.Count == 0)
                return;
            _working = true;
            HeroInfo hero = _queue.Dequeue();
            ThreadPool.QueueUserWorkItem(state =>
            {
                HeroBuild build = null;
                string problem = null;
                try
                {
                    build = _source.Read(hero, _table.PatchSince, DateTime.UtcNow);
                    problem = _source.Problem;
                    if (build != null)
                    {
                        problem = null;
                        Trim(build);
                    }
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { problem = ex.Message; }
                if (!_closing.WaitOne(0))
                    _ui.Post(s => { if (!_closing.WaitOne(0)) Finish(hero, build, problem); }, null);
            });
        }

        private void Finish(HeroInfo hero, HeroBuild build, string problem)
        {
            _working = false;
            Problem = problem;
            if (problem != null)
                AppLog.Add(Txt.Get("Objetos de ", "Items for ") + hero.Name + ": " + problem);
            if (build != null)
            {
                AppLog.Add(Txt.Get("Objetos de " + hero.Name + ": " + build.Matches.Count + " partidas de profesionales", "Items for " + hero.Name + ": " + build.Matches.Count + " pro matches"));
                if (build.Matches.Count < FewMatches)
                {
                    // De tan pocas no se aprende; lo que se compara al acabar si vale.
                    HeroBuild guide = Guide(hero);
                    build.Matches = guide == null ? build.Matches : guide.Matches;
                    build.FromMatches = guide == null && build.Matches.Count > 0;
                }
                _known[hero.Key] = build.Matches.Count > 0 ? build : null;
                if (build.FromMatches)
                    Save(build);
            }
            Work();
            Action changed = Changed;
            if (changed != null)
                changed();
        }

        /// <summary>Solo se guarda lo que se usa.</summary>
        private void Trim(HeroBuild build)
        {
            foreach (BuildMatch match in build.Matches)
                match.Bought.RemoveAll(b => !ItemPlan.IsGoal(_table.Find(b.Key)));
        }

        private HeroBuild Guide(HeroInfo hero)
        {
            try
            {
                string dota = _dota();
                return dota == null ? null : BuildSource.FromGame(dota, hero);
            }
            catch (Exception ex)
            {
                AppLog.Add(hero.Name + ": " + ex.Message);
                return null;
            }
        }

        private string FileOf(string hero)
        {
            return Path.Combine(_folder, hero + ".json");
        }

        private static JavaScriptSerializer Json()
        {
            return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        }

        private HeroBuild Load(HeroInfo hero)
        {
            try
            {
                string file = FileOf(hero.Key);
                HeroBuild build = File.Exists(file) ? Json().Deserialize<HeroBuild>(File.ReadAllText(file)) : null;
                if (build == null || build.Matches == null || build.Matches.Count == 0 || build.Matches.Any(m => m == null || m.Bought == null))
                    return null;
                return build;
            }
            catch (Exception ex)
            {
                // Es una copia de lo que hay en internet: se vuelve a bajar.
                AppLog.Add(hero.Name + ": " + ex.Message);
                return null;
            }
        }

        private void Save(HeroBuild build)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                SafeFile.Write(FileOf(build.Hero), Json().Serialize(build));
            }
            catch (Exception ex) { AppLog.Error(Txt.Get("guardar los objetos", "saving items"), ex); }
        }

        public void Dispose()
        {
            _closing.Set();
        }
    }
}
