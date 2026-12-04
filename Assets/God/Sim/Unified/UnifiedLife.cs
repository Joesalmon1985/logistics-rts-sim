using God.Sim.Population;
using God.Sim.Population.Households;

namespace God.Sim.Unified
{
    /// <summary>
    /// S3 (D15.3, D16.2 stage 3): the physics and biology of families in a unified world. No script decides who pairs, who cares or
    /// how many children a group has: brains choose where to be and what to use; this file only says what the bodies then do.
    /// <list type="bullet">
    /// <item>Conception (the mother's daily check, replacing the legacy "both try for a child" gate in unified mode): a fertile woman,
    /// a man she spent at least <c>UN5.PairCloseTicks</c> within touch reach of the day before, both asleep in places of the same
    /// building the night before (a dwelling or shelter, not the open), both fed, healthy and rested; then the legacy daily chance.</item>
    /// <item>An infant (<c>UN5.InfantMilli</c>) is helpless (the motor refuses everything but WAIT, SLEEP and GESTURE). It is held by
    /// its mother at birth and afterwards by whoever last fed it (USE of a food on it), and moves with that person. When its holder
    /// takes a place in a building, the infant takes a free place there too, if one is left: housing caps how many infants sleep
    /// warm. An infant left alone lies where it is.</item>
    /// <item>R94 (2): the elder stage and the end of the fertile window scale with the longer unified life.</item>
    /// </list>
    /// Integers only; deterministic (the spatial index, ascending ids, keyed draws).
    /// </summary>
    public static class UnifiedLife
    {
        public static bool Helpless(GodState s, Npc npc)
        {
            if (s.Unification == null || npc == null || npc.Stage != LifeStage.Child || npc.Life == null) return false;
            int inf = s.Tuning.Unification.UN5.InfantMilli;
            return inf > 0 && Bodies.AgeMilli(SimCalendar.Of(s), npc, s.Tick) < inf;
        }

        /// <summary>The scale (permille) of the stage boundaries: unified base maximum age over the legacy one (1000 = legacy).</summary>
        public static int StageScale(GodState s)
        {
            var t = s.Tuning.Unification.UN5;
            int legacy = s.Tuning.Households.Life.MaxAgeBaseMilli;
            if (t.StagesFollowLife == 0 || t.MaxAgeBaseMilli <= 0 || legacy <= 0) return 1000;
            return (int)((long)t.MaxAgeBaseMilli * 1000 / legacy);
        }

        /// <summary>The life stage at an age: child before 1.0 as in legacy; elder from the legacy elder age times the scale.</summary>
        public static LifeStage StageOf(GodState s, long ageMilli)
        {
            long elder = (long)SimCalendar.ElderFromMilli * StageScale(s) / 1000;
            return ageMilli < SimCalendar.AdultFromMilli ? LifeStage.Child : ageMilli < elder ? LifeStage.Adult : LifeStage.Elder;
        }

        public static int FertileEnd(GodState s, LifeTuning lt, int fertility) => (int)((long)Reproduction.FertileEnd(lt, fertility) * StageScale(s) / 1000);

        // ---------------------------------------------------------------- the person tick (before the decision)

        public static void PersonTick(GodState s, EventBuffer ev, Npc npc)
        {
            var u = s.Unification.PersonOf(npc.Id);
            if (u == null || npc.Life == null) return;
            if (npc.Action.Asleep && u.Occupying != 0) { u.NightBuilding = u.Occupying; u.NightTick = s.Tick; }
            if (npc.Stage == LifeStage.Child)
            {
                if (u.CarriedBy != 0 && Helpless(s, npc)) Held(s, ev, npc, u);
                else if (u.CarriedBy != 0) u.CarriedBy = 0; // it walks now
                int ne = s.Tuning.Unification.UN5.NurseEvery;
                if (ne > 0 && (s.Tick + npc.Id) % ne == 0 && Helpless(s, npc)) Nurse(s, npc, u);
                return;
            }
            if (Reproduction.CanCarry(npc) && npc.Life.PregFather == 0 && (s.Tick + npc.Id) % CloseEvery == 0) Tally(s, npc, u);
        }

        public const int CloseEvery = 10;

        /// <summary>An infant moves with its holder and shares the holder's building, taking a free place there when one is left.</summary>
        private static void Held(GodState s, EventBuffer ev, Npc npc, UnifiedNpc u)
        {
            var c = s.Population.Find(u.CarriedBy);
            if (c == null || !c.Alive) { u.CarriedBy = 0; return; }
            if (npc.Node != c.Node)
            {
                npc.Node = c.Node; // one edge at most per tick: it is carried along the holder's step
                s.Population.BodyMoved(); // D28 batch 3 (the body buckets' key)
                s.Population.IndexDirty = true;
                s.Unification.Index.MarkDirty();
            }
            var cu = s.Unification.PersonOf(c.Id);
            int want = cu != null ? cu.Occupying : 0;
            if (want == u.Occupying) return;
            if (u.Occupying != 0) Occupancy.Leave(s, ev, npc.Id, ControlOrigin.Policy);
            if (want == 0) return;
            var b = s.Unification.BuildingById(want);
            if (b == null) return;
            var row = OccupyRow(b.Cat);
            int places = Occupancy.PlacesOf(s, b, 0, row != null && row.Effects.Count > 0 ? row.Effects[0].A : 0);
            Occupancy.Taken(s.Unification, b.Id, 0, out int free, places);
            if (free >= 0) Occupancy.Enter(s, ev, npc, b, 0, free, row, ControlOrigin.Policy);
        }

        private static InteractionDef OccupyRow(ushort cat)
        {
            var d = Catalogue.Building(cat);
            if (d == null) return null;
            foreach (var r in d.Interactions) if (r.TargetKind == TargetKind.Building && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Occupy) return r;
            return null;
        }

        /// <summary>
        /// D19.5: an infant drinks through its carer. The carer is whoever holds it, else its mother within touch reach (her node or the
        /// six around it). A thirsty infant (at least <c>NurseFrom</c>) is relieved by up to <c>NurseStep</c> points (not below <c>NurseTo</c>)
        /// when the carer's own thirst is below <c>NurseCarerMax</c>; the same points (x <c>NurseThirstCostPermille</c>) go onto the carer's
        /// thirst, and a nursing mother also pays hunger. No water is created: the carer's body pays and later drinks real water.
        /// </summary>
        public static void Nurse(GodState s, Npc infant, UnifiedNpc u)
        {
            if (!Unified.NeedActive(s, NeedChannel.Thirst) || infant.Life == null) return;
            var t = s.Tuning.Unification.UN5;
            int thirst = Needs.Pressure(s, infant.Id, NeedChannel.Thirst);
            if (thirst < t.NurseFrom) return;
            Npc carer = u.CarriedBy != 0 ? s.Population.Find(u.CarriedBy) : null;
            if (carer == null || !carer.Alive)
            {
                carer = infant.Life.Mother != 0 ? s.Population.Find(infant.Life.Mother) : null;
                if (carer == null || !carer.Alive || !WithinTouch(s, carer.Node, infant.Node)) return;
            }
            if (carer.Id == infant.Id || carer.Stage == LifeStage.Child) return;
            int own = Needs.Pressure(s, carer.Id, NeedChannel.Thirst);
            if (own >= t.NurseCarerMax) return;
            int a = System.Math.Min(t.NurseStep, thirst - t.NurseTo);
            if (a <= 0) return;
            int cost = (int)((long)a * t.NurseThirstCostPermille / 1000);
            Needs.Apply(s, infant, NeedChannel.Thirst, -a);
            Needs.Apply(s, carer, NeedChannel.Thirst, cost);
            var us = s.Unification;
            us.NurseGiven += a; us.NurseChargedThirst += cost; us.NurseEvents++;
            if (carer.Id == infant.Life.Mother && t.NurseHungerPermille > 0 && Unified.NeedActive(s, NeedChannel.Hunger))
            {
                int hc = (int)((long)a * t.NurseHungerPermille / 1000);
                if (hc > 0) { Needs.Apply(s, carer, NeedChannel.Hunger, hc); us.NurseChargedHunger += hc; }
            }
        }

        /// <summary>True when node <paramref name="b"/> is <paramref name="a"/> or one of its six neighbours (touch reach).</summary>
        public static bool WithinTouch(GodState s, int a, int b)
        {
            if (a == b) return true;
            if (a < 0 || b < 0) return false;
            var g = s.Territory.Grid;
            for (int dir = 0; dir < 6; dir++) if (g.Neighbour(a, dir) == b) return true;
            return false;
        }

        /// <summary>A woman's tally: adult men within touch reach now (her node and the six around it), CloseEvery ticks each; the day rolls over.
        /// With UN5.Paternity 1 the same company also builds her bonds (shared sleeping counts more), which decay day by day, and at night
        /// the man of highest bond asleep in her building (at least the threshold) is her encounter partner.</summary>
        public static void Tally(GodState s, Npc npc, UnifiedNpc u)
        {
            int day = (int)SimCalendar.Of(s).Day(s.Tick);
            var t5 = s.Tuning.Unification.UN5;
            bool bonds = t5.Paternity != 0;
            if (bonds) DecayBonds(u, day, t5);
            if (u.CloseId == null) { u.CloseId = new int[4]; u.CloseTicks = new int[4]; }
            if (u.CloseDay != day)
            {
                int best = -1;
                for (int i = 0; i < 4; i++) if (u.CloseId[i] != 0 && (best < 0 || u.CloseTicks[i] > u.CloseTicks[best] || u.CloseTicks[i] == u.CloseTicks[best] && u.CloseId[i] < u.CloseId[best])) best = i;
                if (u.CloseDay == day - 1 && best >= 0) { u.PrevMate = u.CloseId[best]; u.PrevMateTicks = u.CloseTicks[best]; }
                else { u.PrevMate = 0; u.PrevMateTicks = 0; }
                for (int i = 0; i < 4; i++) { u.CloseId[i] = 0; u.CloseTicks[i] = 0; }
                u.CloseDay = day;
            }
            // asleep in a building's place: every man asleep in a place of the same building shares the dwelling with her
            if (npc.Action.Asleep && u.Occupying != 0)
            {
                var b = s.Unification.BuildingById(u.Occupying);
                bool night = bonds && (t5.EncounterNightOnly == 0 || PopulationSystem.TimeOf(SimCalendar.Of(s), s.Tick) == Learning.TimeOfDay.Night);
                int pick = 0, pickBond = 0;
                if (b != null)
                    foreach (int o in b.Occupants)
                    {
                        var mm = s.Population.Find(o);
                        if (mm == null || mm.Id == npc.Id || !mm.Alive || !mm.Action.Asleep || !Reproduction.MayConceiveWith(npc, mm)) continue;
                        Credit(u, mm.Id);
                        if (!bonds) continue;
                        int bond = Bond(u, mm.Id, (int)((long)CloseEvery * t5.BondSleepPermille / 1000), t5.BondCap);
                        if (night && bond >= t5.EncounterBondTicks && (bond > pickBond || bond == pickBond && mm.Id < pick)) { pick = mm.Id; pickBond = bond; }
                    }
                if (pick != 0)
                {
                    if (u.EncounterMate != pick || s.Tick - u.EncounterTick > SimCalendar.Of(s).TicksPerDay / 2) s.Unification.Encounters++;
                    u.EncounterMate = pick; u.EncounterTick = s.Tick;
                }
                return;
            }
            var g = s.Territory.Grid; var ix = s.Unification.Index; var scratch = s.Unification.Scratch;
            for (int dir = -1; dir < 6; dir++)
            {
                int node = dir < 0 ? npc.Node : g.Neighbour(npc.Node, dir);
                if (node < 0) continue;
                int n = ix.At(s, node, SpatialKind.Npc, scratch);
                for (int k = 0; k < n; k++)
                {
                    var m = s.Population.Find(scratch[k].Id);
                    if (m == null || m.Id == npc.Id || !m.Alive || m.Node != node || !Reproduction.MayConceiveWith(npc, m)) continue;
                    Credit(u, m.Id);
                    if (bonds) Bond(u, m.Id, CloseEvery, t5.BondCap);
                }
            }
        }

        private static void Credit(UnifiedNpc u, int man)
        {
            int at = -1, low = 0;
            for (int i = 0; i < 4; i++) { if (u.CloseId[i] == man) { at = i; break; } if (u.CloseTicks[i] < u.CloseTicks[low]) low = i; }
            if (at < 0) { at = low; u.CloseId[at] = man; u.CloseTicks[at] = 0; }
            u.CloseTicks[at] += CloseEvery;
        }

        /// <summary>D19.4: adds <paramref name="add"/> to the woman's bond with <paramref name="man"/> (a new man replaces her weakest bond,
        /// highest id on ties); returns the bond.</summary>
        public static int Bond(UnifiedNpc u, int man, int add, int cap)
        {
            if (u.BondId == null) { u.BondId = new int[4]; u.BondTicks = new int[4]; }
            int at = -1, low = 0;
            for (int i = 0; i < 4; i++)
            {
                if (u.BondId[i] == man) { at = i; break; }
                if (u.BondTicks[i] < u.BondTicks[low] || u.BondTicks[i] == u.BondTicks[low] && u.BondId[i] > u.BondId[low]) low = i;
            }
            if (at < 0) { at = low; u.BondId[at] = man; u.BondTicks[at] = 0; }
            int v = u.BondTicks[at] + add;
            u.BondTicks[at] = v > cap ? cap : v;
            return u.BondTicks[at];
        }

        /// <summary>D19.4: bonds keep <c>BondDecayPermille</c> of themselves per day passed (company rebuilds them, apart they fade); a bond
        /// that falls to 0 frees its slot.</summary>
        public static void DecayBonds(UnifiedNpc u, int day, UN5Tuning t)
        {
            if (u.BondId == null || u.BondDay < 0) { u.BondDay = day; return; }
            int days = day - u.BondDay;
            if (days <= 0) return;
            for (int i = 0; i < 4; i++)
            {
                if (u.BondId[i] == 0) continue;
                long v = u.BondTicks[i];
                for (int k = 0; k < days && v > 0; k++) v = v * t.BondDecayPermille / 1000;
                u.BondTicks[i] = (int)v;
                if (v == 0) u.BondId[i] = 0;
            }
            u.BondDay = day;
        }

        /// <summary>D19.4: the woman's bond with a man (0 none).</summary>
        public static int BondOf(UnifiedNpc u, int man)
        {
            if (u?.BondId == null || man == 0) return 0;
            for (int i = 0; i < 4; i++) if (u.BondId[i] == man) return u.BondTicks[i];
            return 0;
        }

        // ---------------------------------------------------------------- conception and birth

        /// <summary>The unified conception rule (from <c>Reproduction.Daily</c>, the mother not pregnant). True when she conceived.</summary>
        public static bool Conceive(GodState s, EventBuffer ev, Npc mother, int day, long age)
        {
            var life = mother.Life;
            var lt = s.Tuning.Households.Life;
            var t = s.Tuning.Unification.UN5;
            if (s.Tuning.Households.Partner.NoConception != 0) return false;
            if (mother.Stage == LifeStage.Child || age < lt.FertileFromMilli) return false;
            int end = FertileEnd(s, lt, life.Pheno.Fertility);
            if (age > end) return false;
            var cal = SimCalendar.Of(s);
            if (life.LastBirthTick >= 0 && s.Tick - life.LastBirthTick < cal.TicksForAgeMilli(lt.AfterBirthMilli)) return false;
            var u = s.Unification.PersonOf(mother.Id);
            int tpd = cal.TicksPerDay;
            Npc father;
            if (t.Paternity != 0)
            {
                // D19.4: the father is her encounter partner of the night before (a bonded man asleep in the same building)
                if (u == null || u.EncounterMate == 0 || s.Tick - u.EncounterTick > tpd) return false;
                father = s.Population.Find(u.EncounterMate);
                if (father == null || !father.Alive || !Reproduction.MayConceiveWith(mother, father)) return false;
            }
            else
            {
                if (u == null || u.PrevMate == 0 || u.PrevMateTicks < t.PairCloseTicks) return false;
                father = s.Population.Find(u.PrevMate);
                if (father == null || !father.Alive || !Reproduction.MayConceiveWith(mother, father)) return false;
                var fu = s.Unification.PersonOf(father.Id);
                // the night before in the same building's places (a dwelling, not the open)
                if (u.NightBuilding == 0 || s.Tick - u.NightTick > tpd) return false;
                if (fu == null || fu.NightBuilding != u.NightBuilding || s.Tick - fu.NightTick > tpd) return false;
            }
            if (!FedAndRested(s, mother, t) || !FedAndRested(s, father, t)) return false;
            if (Nursing(s, mother)) return false; // she holds an infant (nursing): no conception meanwhile
            int chance = Reproduction.DailyPermille(lt, life.Pheno.Fertility, mother.NutritionPermille, (int)age, end);
            if (s.Rng.Fork("fertility", mother.Id, day).NextInt(1000) >= chance) return false;
            if (t.Paternity != 0) s.Unification.EncounterConceptions++;
            life.PregFather = father.Id;
            life.PregStart = s.Tick;
            life.PregDue = s.Tick + cal.TicksForAgeMilli(lt.PregnancyMilli);
            s.Households.Stats.Conceptions++;
            ev.Add(new PregnancyStarted
            {
                Mother = mother.Id, BioFather = father.Id, MotherAgeMilli = (int)age, FatherAgeMilli = (int)Bodies.AgeMilli(cal, father, s.Tick), DueTick = life.PregDue,
            });
            return true;
        }

        /// <summary>True while the woman holds a living infant (biology: nursing suppresses conception).</summary>
        public static bool Nursing(GodState s, Npc mother)
        {
            // D28 batch 3: over the living roster (every living body, ascending id) rather than every record ever made: the same
            // answer, since only a living infant counts
            foreach (var n in s.Population.Living)
            {
                if (!n.Alive) continue;
                var p = s.Unification.PersonOf(n.Id);
                if (p != null && p.CarriedBy == mother.Id && Helpless(s, n)) return true;
            }
            return false;
        }

        private static bool FedAndRested(GodState s, Npc n, UN5Tuning t) =>
            n.NutritionPermille >= t.ConceiveNutritionPermille && n.HealthPermille >= t.ConceiveHealthPermille && n.DriveOf(Learning.Drive.Fatigue) < t.ConceiveFatigueBelow;

        /// <summary>A birth in a unified world: the mother holds the newborn.</summary>
        public static void Born(GodState s, Npc mother, Npc child)
        {
            var u = s.Unification?.PersonOf(child.Id);
            if (u != null && mother.Alive) u.CarriedBy = mother.Id;
        }

        // ---------------------------------------------------------------- learning by watching (D9.11, R83)

        /// <summary>The knowledge index of a recipe: its place in <see cref="Catalogue.Recipes"/> (by id), -1 none.</summary>
        public static int RecipeIndex(RecipeDef r)
        {
            if (r == null) return -1;
            var t = RecipeIndexById; // D28 WP2: a table built once from the catalogue (equal to the linear scan for every id, see the D28 tests)
            return r.Id < t.Count ? t[r.Id] : RecipeIndexLinear(r);
        }

        /// <summary>D28 WP2: the original linear scan behind <see cref="RecipeIndex"/>.</summary>
        public static int RecipeIndexLinear(RecipeDef r)
        {
            if (r == null) return -1;
            var t = Catalogue.Recipes;
            for (int i = 0; i < t.Count; i++) if (t[i].Id == r.Id) return i;
            return -1;
        }

        /// <summary>D28 WP2: per recipe id (0 to the largest catalogue id), the first index of that id in <see cref="Catalogue.Recipes"/>, -1 none.</summary>
        private static readonly ReadOnlyArray<int> RecipeIndexById = BuildRecipeIndex();

        private static ReadOnlyArray<int> BuildRecipeIndex()
        {
            var t = Catalogue.Recipes; int max = -1;
            for (int i = 0; i < t.Count; i++) if (t[i].Id > max) max = t[i].Id;
            var a = new int[max + 1];
            for (int i = 0; i < a.Length; i++) a[i] = -1;
            for (int i = t.Count - 1; i >= 0; i--) a[t[i].Id] = i; // backwards: the first index wins
            return new ReadOnlyArray<int>(a);
        }

        /// <summary>A recipe ran at a station: the worker knows it from now on (own success), and people watching nearby may learn it.</summary>
        public static void RecipeDone(GodState s, EventBuffer ev, int actor, RecipeDef r)
        {
            int i = RecipeIndex(r);
            if (i < 0 || s.Unification?.PersonOf(actor) == null) return;
            var origin = s.Unification.PersonOf(actor).ActionOrigin;
            Brain.Learn(s, ev, actor, KnowledgeKind.Recipe, i, KnowledgeSource.Own, 0, origin);
            Brain.Demonstrated(s, ev, actor, KnowledgeKind.Recipe, i, 0, origin);
        }

        /// <summary>Placing a site, delivering material or labour to one: people watching nearby may learn the design.</summary>
        public static void Completed(GodState s, EventBuffer ev, in EffectCall c, MotorStatus result)
        {
            if (result != MotorStatus.Accepted || c.Row == null || c.Row.Effects.Count == 0) return;
            var k = c.Row.Effects[0].Kind;
            if (k != EffectKind.PlaceSite && k != EffectKind.Labour && k != EffectKind.Contribute) return;
            if (c.Row.TargetKind != TargetKind.Placement && c.Row.TargetKind != TargetKind.Site) return;
            ushort design = c.Row.TargetCat;
            if (!CatId.IsBuilding(design)) return;
            Brain.Demonstrated(s, ev, c.Actor, KnowledgeKind.Design, CatId.Row(design), 0, c.Origin);
        }

        /// <summary>The founders' start knowledge (as the runners apply UN5's rule to adults): every recipe of the catalogue. Children start with none.</summary>
        public static void KnowAllRecipes(BrainState b)
        {
            for (int i = 0; i < Catalogue.Recipes.Count; i++) Knowledge.Learn(b, KnowledgeKind.Recipe, i);
        }

        /// <summary>USE of a food on another person (the feed row) completed: a helpless infant is held by its feeder from now on.</summary>
        public static void Fed(GodState s, EventBuffer ev, Npc feeder, Npc eater, Ware w)
        {
            if (!Helpless(s, eater)) return;
            var u = s.Unification.PersonOf(eater.Id);
            if (u != null) u.CarriedBy = feeder.Id;
            // an infant's food is also its drink (it cannot reach water): the same points relieve its thirst
            var o = s.Unification.Book.OfWare(w);
            if (o != null && o.Nutrition > 0 && Unified.NeedActive(s, NeedChannel.Thirst)) Needs.Apply(s, eater, NeedChannel.Thirst, -o.Nutrition);
            if (eater.Life != null) LifeCycleSystem.FedBy(eater, feeder, (int)SimCalendar.Of(s).Day(s.Tick)); // the raising cue (legacy kin belief)
        }
    }
}
