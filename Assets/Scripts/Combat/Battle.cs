using System;
using System.Collections.Generic;

namespace ClubClash
{
    public enum BattleMode { Cpu, Local, Practice }
    public enum CpuDifficulty { Level1 = 1, Level2 = 2, Level3 = 3, Level4 = 4, Level5 = 5,
        Easy = Level1, Normal = Level3, Hard = Level4 }
    public enum CpuPersonality { Random, Rushdown, KeepDistance, Ranged }
    public enum BattlePhase { Countdown, Fight, RoundOver, MatchOver }

    [Serializable]
    public sealed class BattleOptions
    {
        public string P1 = "kendo", P2 = "soccer";
        public StageId Stage = StageId.Ground;
        // Optional per-match loadout snapshots. These can later replace a ball or
        // move without changing the shared catalog or the opposing player.
        public ClubDefinition P1Definition, P2Definition;
        public BattleMode Mode = BattleMode.Cpu;
        public CpuDifficulty Difficulty = CpuDifficulty.Normal;
        // Retained for serialized callers from older versions. Strategy is now
        // selected by the CPU at match start rather than supplied by the player.
        public CpuPersonality Personality = CpuPersonality.Random;
        public School.CpuProfile StoryCpu;
        public bool LeagueMatch, Boss, IntroTour, BossStatBonus;
        public string LeftName, RightName;
        public bool LeftCaptain, RightCaptain;
        public int Lesson = -1;
        public int LeftLevel = 1, RightLevel = 1;
        public CardLoadout LeftCards, RightCards;
        public uint Seed = 74291;
    }

    public struct InputFrame
    {
        public bool Left, Right, Jump, Guard, A, B, Down;
        public static readonly InputFrame Empty = new InputFrame();
    }

    public struct HitBox
    {
        public float X, Y, Width, Height;
        public int Owner;
        public string Type;
        public bool Overlaps(HitBox other)
        {
            return X < other.X + other.Width && X + Width > other.X
                && Y < other.Y + other.Height && Y + Height > other.Y;
        }
    }

    public sealed class AttackState
    {
        public MoveDefinition Move;
        public string Button;
        public float Elapsed, Total;
        public float ChargeTravel, ChargeOriginX;
        public bool BikeEnded;
        public int Combo;
        public bool Air, Connected, Hit, Queued, Spawned, Signature;
    }

    public sealed class Fighter
    {
        public readonly ClubDefinition Club;
        public readonly int Index;
        public string ClubId { get { return Club.Id; } }
        public float X, Y, Vx, Vy, Facing;
        public float Hp, MaxHp = 120, Stamina, MaxStamina = 100;
        public float GuardBroken, Hitstun, Flash, Invulnerable, BCooldown;
        public bool HomeAdvantage;
        public float StatMultiplier;
        public string AthleteName;
        public bool Captain;
        public int Level { get; private set; } = 1;
        public float BodySize { get; private set; } = 1;
        internal float DamageReceived = 1;
        public ClubAbility Ability { get; private set; }
        public CardLoadout Cards { get; private set; }
        public float TraitCooldown;
        public float CardSlowRemaining { get; private set; }
        public float ShockRemaining { get; internal set; }
        internal float CharmCooldown;
        internal float CardCooldown, PaintSlow;
        internal void SlowWithCard(float duration) => CardSlowRemaining = Math.Max(CardSlowRemaining, duration);
        internal void TickCardEffects(float dt)
        {
            CardSlowRemaining = Math.Max(0, CardSlowRemaining - dt);
            CardCooldown = Math.Max(0, CardCooldown - dt);
            CharmCooldown = Math.Max(0, CharmCooldown - dt);
            ShockRemaining = Math.Max(0, ShockRemaining - dt);
        }
        internal float TalentTime, PenaltyTime;
        internal ClubTrait Talent, Penalty;
        internal bool QuickStrong;
        internal bool HasTalent(ClubTrait trait) => Talent==trait && TalentTime>0;
        internal bool HasPenalty(ClubTrait trait) => Penalty==trait && PenaltyTime>0;
        internal int BurnTicks, BurnOwner;
        internal float BurnTimer, BurnDamage;
        internal bool BurnSignature;
        internal bool PoisonSignature;
        internal void ApplyTraining(int level, bool boss, CardLoadout cards = default)
        {
            BodySize = boss ? 1.2f : 1;
            Level = ClubTraining.ClampLevel(level);
            Cards = cards;
            if (Level >= ClubTraining.AbilityLevel) Ability = ClubAbility.For(ClubId);
            float reachScale = 1;
            if (Ability?.Trait == ClubTrait.Wide) reachScale += .30f;
            if (Cards.attack == AttributeCard.Wide) reachScale += .20f;
            if (reachScale > 1)
            {
                var strong = Club.StrongMove;
                strong.Reach *= reachScale;
                if (strong.Projectile != null)
                {
                    strong.Projectile.Speed *= reachScale;
                    strong.Projectile.Range *= reachScale;
                    strong.Projectile.Life *= reachScale;
                    strong.Projectile.Radius *= reachScale;
                }
            }
            if (Level == 1) return;
            MaxHp *= ClubTraining.HealthScale(Level, ClubId);
            DamageReceived = ClubTraining.DamageScale(Level, ClubId);
            MaxStamina *= ClubTraining.GuardStaminaScale(Level, ClubId);
            Club.Stats.GuardCost *= ClubTraining.GuardDrainScale(Level, ClubId);
            Club.Stats.GuardScale *= ClubTraining.GuardDrainScale(Level, ClubId);
            float scale = ClubTraining.AttackScale(Level, ClubId);
            foreach (var move in Club.LightMoves) ImproveMove(move, scale);
            ImproveMove(Club.StrongMove, scale);
        }
        internal void BoostBossStatBonus()
        {
            const float scale=1.2f;
            MaxHp*=scale;
            MaxStamina*=scale;
            DamageReceived/=scale;
            Club.Stats.GuardCost/=scale;
            Club.Stats.GuardScale/=scale;
            Club.Stats.Speed*=scale;
            Club.Stats.Jump*=scale;
            foreach (var move in Club.LightMoves) ImproveMove(move,scale);
            ImproveMove(Club.StrongMove,scale);
        }

        static void ImproveMove(MoveDefinition move, float scale)
        {
            move.Damage *= scale; move.PoisonTickDamage *= scale; move.GuardDamage *= scale;
        }
        public int PoisonTicksRemaining;
        public float PoisonTickTimer;
        public bool IsPoisoned { get { return PoisonTicksRemaining > 0; } }
        public float PoisonRemaining { get { return IsPoisoned ? PoisonTicksRemaining - 1 + Math.Max(0, PoisonTickTimer) : 0; } }
        internal float PoisonDamage;
        internal int PoisonOwner;
        public bool Guard, Grounded;
        public string State, Animation;
        public AttackState Attack;
        public bool IsBicycling { get { return Attack != null && Attack.Move.Kind == "bike" && !Attack.BikeEnded
            && Attack.Elapsed >= Attack.Move.Startup && Attack.Elapsed < Attack.Move.Startup + Attack.Move.Active && Grounded; } }
        internal int ComboStage;
        internal float ComboWindow, LastHitAge;
        public const float ChainDuration = .78f;
        public int HitCount { get; internal set; }
        public float ChainRemaining { get; internal set; }
        public string LastMoveName { get; internal set; }

        public const float FinisherDuration = 2.1f;
        public bool FinisherReady { get { return FinisherRemaining > 0; } }
        public float FinisherRemaining { get; internal set; }
        internal int ConfirmedLights;
        internal bool FinisherQueued;
        internal float JustGuardWindow, JustGuardLock;

        internal void ClearFinisher()
        {
            ConfirmedLights = 0; FinisherRemaining = 0; FinisherQueued = false;
        }

        internal void ClearChain()
        {
            HitCount = 0;
            ChainRemaining = 0;
            LastMoveName = null;
        }

        public Fighter(string clubId, int index) : this(Catalog.Get(clubId), index, StageId.Ground) { }
        public Fighter(ClubDefinition definition, int index) : this(definition, index, StageId.Ground) { }
        public Fighter(ClubDefinition definition, int index, StageId stage)
        {
            Club = (definition ?? Catalog.Clubs[0]).Copy(); Index = index;
            HomeAdvantage = Club.HomeStage == stage; StatMultiplier = HomeAdvantage ? 1.3f : 1;
            if (HomeAdvantage)
            {
                Club.Stats.Speed *= StatMultiplier; Club.Stats.Jump *= StatMultiplier;
                Club.Stats.GuardScale /= StatMultiplier; Club.Stats.GuardCost /= StatMultiplier;
                foreach (var move in Club.LightMoves) ScaleMove(move, StatMultiplier);
                ScaleMove(Club.StrongMove, StatMultiplier);
            }
            MaxHp = 120 * StatMultiplier; MaxStamina = 100 * StatMultiplier; Reset();
        }

        static void ScaleMove(MoveDefinition move, float multiplier)
        {
            move.Damage *= multiplier; move.GuardDamage *= multiplier; move.PoisonTickDamage *= multiplier;
            move.Startup /= multiplier; move.Active /= multiplier; move.Total /= multiplier; move.Cooldown /= multiplier;
            move.Lunge *= multiplier;
            if (move.Projectile != null)
            {
                // Preserve the spatial arc and finite range while making flight faster.
                move.Projectile.Speed *= multiplier; move.Projectile.Vy *= multiplier;
                move.Projectile.Gravity *= multiplier * multiplier; move.Projectile.Life /= multiplier;
            }
        }
        public void Reset()
        {
            X = Index == 0 ? 350 : 870; Y = Vx = Vy = 0; Facing = Index == 0 ? 1 : -1;
            Hp = MaxHp; Stamina = MaxStamina; Guard = false; Grounded = true;
            GuardBroken = Hitstun = Flash = Invulnerable = BCooldown = 0;
            Attack = null; State = Animation = "idle"; ComboStage = 0; ComboWindow = 0; LastHitAge = 999;
            Talent=Penalty=ClubTrait.None;TalentTime=PenaltyTime=0;QuickStrong=false;
            TraitCooldown=BurnTimer=BurnDamage=0; BurnTicks=0;
            CardCooldown = CardSlowRemaining = PaintSlow = CharmCooldown = ShockRemaining = 0;
            ClearPoison(); ClearChain(); ClearFinisher(); JustGuardWindow = JustGuardLock = 0;
        }

        internal void ClearPoison() { PoisonTicksRemaining = 0; PoisonTickTimer = PoisonDamage = 0; PoisonOwner = -1; }

        public HitBox Hurtbox()
        {
            return new HitBox { X = X - World.FighterWidth * BodySize / 2, Y = Y + 5,
                Width = World.FighterWidth * BodySize, Height = World.BodyHeight * BodySize - 5, Owner = Index, Type = "hurt" };
        }
    }

    public sealed class Projectile
    {
        public long Id;
        public int Owner;
        public string Kind, Color, MoveName;
        public bool Air, Signature;
        public float X, Y, Vx, Vy, Radius, Gravity, Life, Age;
        public float MaxRange, Distance;
        public float Damage, Knockback, GuardDamage, Stun;
        public int PoisonTicks;
        public float PoisonTickDamage;
    }

    public sealed class BattleEvent
    {
        public long Id;
        public string Type, Kind, Button, MoveName;
        public int Owner = -1, Target = -1, Combo, HitCount, Winner = -1;
        public float X, Y, Damage;
        public bool Air, Projectile, Signature;
        internal bool BrokeGuard;
    }

    // Pure C# simulation, independent of rendering, frame rate, and Unity scene lifetime.
    public sealed class Battle
    {
        const float StepSize = 1f / 120f;
        readonly BattleOptions options;
        readonly InputFrame[] previous = new InputFrame[2];
        readonly float[,] buffers = new float[2, 3];
        readonly List<PendingStrike> pendingStrikes = new List<PendingStrike>(2);
        uint rng;
        long eventId, projectileId;
        CpuBrain cpu;
        public Fighter[] Fighters { get; private set; }
        public readonly List<Projectile> Projectiles = new List<Projectile>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public float Time { get; private set; }
        public float Countdown { get; private set; }
        public float Hitstop { get; private set; }
        public BattlePhase Phase { get; private set; }
        public BattleMode Mode { get { return options.Mode; } }
        public StageId Stage { get { return options.Stage; } }
        public CpuDifficulty Difficulty { get { return options.Difficulty; } }
        public CpuPersonality Personality { get; private set; }
        public CpuPersonality EffectiveCpuPersonality { get { return Personality; } }
        public float CpuTargetDistance { get { return cpu == null ? 0 : cpu.TargetDistance; } }
        public float PracticeDamage { get; private set; }
        public int PracticeHits { get; private set; }
        public bool Paused { get; private set; }
        public int Winner { get; private set; }
        public int Lesson => options.Lesson;
        public bool IsLesson => options.LeagueMatch && Lesson >= 0;
        public bool SignatureKO { get; private set; }
        int lethalSignature = -1;
        float lessonGuard;
        public int RoundWinner { get; private set; }
        public int Round { get; private set; }
        public int[] Wins { get; private set; }
        public InputFrame CpuInput { get; private set; }

        struct PendingStrike
        {
            public Fighter Target;
            public int Owner;
            public AttackState Attack;
            public float SourceX, ContactY;
        }

        public Battle(BattleOptions settings = null)
        {
            settings = settings ?? new BattleOptions();
            options = new BattleOptions { P1 = settings.P1, P2 = settings.P2, Mode = settings.Mode,
                StoryCpu = settings.StoryCpu,
                Difficulty = settings.StoryCpu.Judgment > 0 ? (CpuDifficulty)settings.StoryCpu.Strategy : (CpuDifficulty)Math.Max(1, Math.Min(settings.LeagueMatch && settings.Boss ? 7 : 5, (int)settings.Difficulty)),
                Personality = CpuPersonality.Random, Seed = settings.Seed, Stage = settings.Stage,
                LeftCaptain=settings.LeftCaptain,RightCaptain=settings.RightCaptain,LeftName=settings.LeftName,RightName=settings.RightName,IntroTour=settings.LeagueMatch && settings.IntroTour,
                LeagueMatch = settings.LeagueMatch, Lesson = settings.LeagueMatch ? settings.Lesson : -1, Boss = settings.LeagueMatch && settings.Boss,
                BossStatBonus=settings.LeagueMatch && settings.Boss && settings.BossStatBonus,
                LeftLevel = settings.LeftLevel, RightLevel = settings.RightLevel,
                LeftCards = settings.LeftCards, RightCards = settings.RightCards,
                P1Definition = settings.P1Definition == null ? null : settings.P1Definition.Copy(),
                P2Definition = settings.P2Definition == null ? null : settings.P2Definition.Copy() };
            Restart();
        }

        public void Restart()
        {
            // Mix nearby match seeds before choosing a style so repeated matches
            // with small sequential seeds can produce all three personalities.
            rng = unchecked(((options.Seed == 0 ? 74291 : options.Seed) ^ 0x9e3779b9u) * 0x85ebca6bu);
            Fighters = new[] { new Fighter(options.P1Definition ?? Catalog.Get(options.P1), 0, options.Stage),
                new Fighter(Mode == BattleMode.Practice || IsLesson ? Catalog.Teacher : options.P2Definition ?? Catalog.Get(options.P2), 1, options.Stage) };
            bool trainingTarget = IsLesson || Mode == BattleMode.Practice;
            Fighters[0].ApplyTraining(IsLesson ? 1 : options.LeftLevel, false, IsLesson ? default : options.LeftCards);
            Fighters[1].ApplyTraining(trainingTarget ? 1 : options.RightLevel, options.Boss, trainingTarget ? default : options.RightCards);
            if (options.StoryCpu.Attack > 1)
            {
                float speed = 1f + .20f * (options.StoryCpu.Attack - 1) / 29f;
                foreach (var move in Fighters[1].Club.LightMoves) Accelerate(move, speed);
                Accelerate(Fighters[1].Club.StrongMove, speed);
            }
            if (options.BossStatBonus && !trainingTarget) Fighters[1].BoostBossStatBonus();
            Fighters[0].AthleteName=options.LeftName;Fighters[1].AthleteName=options.RightName;
            Fighters[0].Captain=options.LeftCaptain;Fighters[1].Captain=options.RightCaptain;
            foreach(var athlete in Fighters)if(athlete.Captain)athlete.MaxStamina*=1.10f;
            if(options.IntroTour && !IsLesson)
            {
                Fighters[1].MaxHp *= .68f;
                Fighters[0].DamageReceived *= .62f;
                Fighters[0].MaxHp += 35;
            }
            Personality = (int)Difficulty <= 3
                ? (CpuPersonality)(1 + Math.Min(2, (int)(Random() * 3)))
                : Fighters[1].Club.StrongMove.Projectile == null ? CpuPersonality.Rushdown : CpuPersonality.Ranged;
            cpu = options.StoryCpu.Judgment > 0 ? new CpuBrain(options.StoryCpu, Personality, options.Seed) : new CpuBrain((int)Difficulty, Personality, options.Seed);
            PracticeDamage = 0; PracticeHits = 0;
            Round = 1; Wins = new int[2]; Paused = false; ResetRound();
        }

        static void Accelerate(MoveDefinition move, float speed)
        {
            move.Startup /= speed;
            move.Active /= speed;
            move.Total /= speed;
            move.Cooldown /= speed;
        }

        void ResetRound()
        {
            foreach (var f in Fighters) f.Reset();
            lethalSignature = -1; SignatureKO = false; lessonGuard = 0;
            if (IsLesson) { Fighters[0].X=Lesson<2?600:790; Fighters[1].MaxHp=Fighters[1].Hp=80; }
            Projectiles.Clear(); Events.Clear(); Time = 60; Phase = BattlePhase.Countdown;
            Countdown = Mode == BattleMode.Practice || IsLesson ? 0 : 3;
            if (Mode == BattleMode.Practice || IsLesson) Phase = BattlePhase.Fight;
            Hitstop = 0; Winner = RoundWinner = -1; cpu.Reset(); CpuInput = InputFrame.Empty;
            ClearInputs();
        }

        void ClearInputs()
        {
            previous[0] = previous[1] = InputFrame.Empty;
            Array.Clear(buffers, 0, buffers.Length);
        }

        public bool NextRound()
        {
            if (Phase != BattlePhase.RoundOver) return false;
            Round++; ResetRound(); return true;
        }

        public void SetPaused(bool value)
        {
            Paused = value;
            Array.Clear(buffers, 0, buffers.Length);
        }

        public bool SetPracticeClub(string clubId, int level = 1, CardLoadout cards = default)
        {
            if (Mode != BattleMode.Practice) return false;
            ClubDefinition definition = null;
            foreach (var club in Catalog.Clubs) if (club.Id == clubId) { definition = club; break; }
            if (definition == null) return false;
            float x = Fighters[0].X;
            options.P1 = clubId; options.P1Definition = null; options.LeftLevel = level;
            options.LeftCards = cards;
            var fighter = new Fighter(definition, 0, Stage);
            fighter.ApplyTraining(level, false, cards);
            fighter.Reset();
            fighter.X = Math.Min(808, x);
            Fighters[0] = fighter;
            Fighters[1].Reset(); Projectiles.Clear(); Events.Clear(); Hitstop = 0;
            ClearInputs(); CpuInput = InputFrame.Empty;
            Emit(new BattleEvent { Type = "practiceclub", Owner = 0, X = Fighters[0].X, Y = 100 });
            return true;
        }

        float Random()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return rng / 4294967296f;
        }

        void Emit(BattleEvent e) { e.Id = ++eventId; Events.Add(e); }

        public void Update(float dt, InputFrame player1, InputFrame player2)
        {
            Events.Clear();
            if (Paused || float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0) return;
            dt = Math.Min(dt, 5);
            if (Mode == BattleMode.Cpu && !IsLesson) player2 = CpuControls(dt);
            if (Mode == BattleMode.Practice) player2 = InputFrame.Empty;
            var input = new[] { player1, player2 };
            if (Phase == BattlePhase.Fight)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (input[i].A && !previous[i].A) buffers[i, 0] = .15f;
                    Fighter f = Fighters[i];
                    if (input[i].B && !previous[i].B)
                    {
                        if (f.FinisherReady && f.Grounded && !input[i].Jump) f.FinisherQueued = true;
                        else buffers[i, 1] = .15f;
                    }
                    if (input[i].Guard && !previous[i].Guard && (HumanControlled(i) || options.StoryCpu.Judgment >= 7))
                    {
                        bool canTime = f.JustGuardLock <= 0 && f.Attack == null && f.Grounded &&
                            f.Hitstun <= 0 && f.GuardBroken <= 0 && HasVisibleAttack(1 - i);
                        f.JustGuardWindow = canTime ? .12f : 0;
                        f.JustGuardLock = .48f;
                    }
                    if (!input[i].Guard) f.JustGuardWindow = 0;
                    if (input[i].Jump && !previous[i].Jump) buffers[i, 2] = .15f;
                }
            }
            previous[0] = input[0]; previous[1] = input[1];
            while (dt > .000001f)
            {
                float step = Math.Min(StepSize, dt);
                Tick(step, input); dt -= step;
            }
        }

        public void Update(float dt, InputFrame player1) { Update(dt, player1, InputFrame.Empty); }

        bool HumanControlled(int index) { return index == 0 || Mode == BattleMode.Local; }

        bool HasVisibleAttack(int opponent)
        {
            if (Fighters[opponent].Attack != null) return true;
            foreach (var p in Projectiles)
                if (p.Owner == opponent && p.Age > 0) return true;
            return false;
        }

        InputFrame CpuControls(float dt)
        {
            CpuInput = Phase == BattlePhase.Fight && Fighters[1].Hp > 0
                ? cpu.Update(dt, Fighters[1], Fighters[0], Projectiles) : InputFrame.Empty;
            return CpuInput;
        }

        internal static bool ProjectileThreat(Projectile p, Fighter target, float horizon)
        {
            if (Math.Abs(p.Vx) < .001f) return false;
            float time = (target.X - p.X) / p.Vx;
            if (time < 0 || time > horizon || time > p.Life || p.Distance + Math.Abs(p.Vx) * time > p.MaxRange) return false;
            float height = p.Y + p.Vy * time - .5f * p.Gravity * time * time;
            return height + p.Radius >= target.Y + 5 && height - p.Radius <= target.Y + World.BodyHeight;
        }

        internal static bool CanStrongReach(Fighter f, Fighter opponent)
        {
            return CanStrongReachAtDistance(f, Math.Abs(opponent.X - f.X), opponent.Y);
        }

        // Public so editor validation can query finite attack reach across Unity's assembly boundary.
        public static bool CanStrongReachAtDistance(Fighter f, float distance, float opponentY)
        {
            var move = f.Club.StrongMove; var p = move.Projectile;
            if (move.ChargeDistance > 0) return f.Grounded && opponentY < move.High
                && distance <= move.ChargeDistance + move.Reach + 48;
            if (p == null) return distance <= move.Reach + 48;
            float travel = Math.Max(0, distance - 46 - World.FighterWidth / 2 - p.Radius);
            float time = travel / p.Speed;
            if (travel > p.Range || time > p.Life) return false;
            float height = f.Y + p.Height + p.Vy * time - .5f * p.Gravity * time * time;
            return height + p.Radius >= opponentY + 5 && height - p.Radius <= opponentY + World.BodyHeight;
        }

        void Tick(float dt, InputFrame[] inputs)
        {
            if (Phase == BattlePhase.Countdown)
            {
                Countdown = Math.Max(0, Countdown - dt);
                if (Countdown < .00005f)
                { Countdown = 0; Phase = BattlePhase.Fight; Emit(new BattleEvent { Type = "fight" }); }
                return;
            }
            if (Phase == BattlePhase.RoundOver || Phase == BattlePhase.MatchOver)
            {
                foreach (var f in Fighters) { Settle(f, dt); SetAnimation(f); }
                return;
            }
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 3; j++) buffers[i, j] = Math.Max(0, buffers[i, j] - dt);
            // Strong attack cooldown is separate from recovery: during the remaining
            // cooldown players can move, defend, jump, and use their light attack.
            foreach (var f in Fighters) f.BCooldown = Math.Max(0, f.BCooldown - dt);
            foreach (var f in Fighters)
            {
                f.TalentTime=Math.Max(0,f.TalentTime-dt);f.PenaltyTime=Math.Max(0,f.PenaltyTime-dt);
                f.TraitCooldown=Math.Max(0,f.TraitCooldown-dt);
                f.TickCardEffects(dt);
                if(f.BurnTicks>0 && f.Hp>0 && (f.BurnTimer-=dt)<=0)
                {
                    f.BurnTicks--;f.BurnTimer+=1;
                    if(Mode==BattleMode.Practice && f.Index==1)PracticeDamage+=f.BurnDamage;
                    else if(!(IsLesson && Lesson<4))
                    {
                        f.Hp=Math.Max(0,f.Hp-f.BurnDamage);
                        if(f.Hp<=0 && f.BurnSignature)lethalSignature=f.BurnOwner;
                    }
                    Emit(new BattleEvent{Type="ember",Owner=f.BurnOwner,Target=f.Index,X=f.X,Y=f.Y+85,Damage=f.BurnDamage});
                }
                TickPoison(f,dt);
            }
            if (Mode != BattleMode.Practice && (Fighters[0].Hp <= 0 || Fighters[1].Hp <= 0)) { EndRound(); return; }
            if (Hitstop > 0) { Hitstop = Math.Max(0, Hitstop - dt); return; }
            if (Mode != BattleMode.Practice && !IsLesson) Time = Math.Max(0, Time - dt);
            FighterStep(Fighters[0], Fighters[1], dt, inputs[0]);
            if (Mode == BattleMode.Practice || IsLesson) TeacherStep(Fighters[1], dt);
            else FighterStep(Fighters[1], Fighters[0], dt, inputs[1]);
            PushFighters();
            pendingStrikes.Clear();
            foreach (var f in Fighters)
            {
                var attack = f.Attack;
                if (attack == null || attack.Elapsed < attack.Move.Startup
                    || attack.Elapsed >= attack.Move.Startup + attack.Move.Active) continue;
                if (attack.Move.Projectile != null && !attack.Spawned)
                { SpawnProjectile(f, attack); attack.Spawned = true; }
                if (attack.Move.Projectile == null && !attack.Hit && !attack.BikeEnded)
                {
                    var target = Fighters[1 - f.Index];
                    HitBox strikeBox = AttackBox(f), hurt = target.Hurtbox();
                    if (target.Hp > 0 && target.Invulnerable <= 0 && strikeBox.Overlaps(hurt))
                    {
                        attack.Hit = attack.Connected = true;
                        if (attack.Move.Kind == "bike") EndBike(f, attack);
                        float contactY = (Math.Max(strikeBox.Y, hurt.Y) + Math.Min(strikeBox.Y + strikeBox.Height, hurt.Y + hurt.Height)) * .5f;
                        pendingStrikes.Add(new PendingStrike { Target = target, Owner = f.Index, Attack = attack, SourceX = f.X, ContactY = contactY });
                    }
                }
            }
            // Detect both strikes before resolving damage so equal-frame attacks trade
            // fairly instead of granting an implicit advantage to player one.
            int contactsStart = Events.Count;
            foreach (var strike in pendingStrikes)
                Damage(strike.Target, strike.Owner, strike.Attack.Move, strike.SourceX, false, strike.ContactY, strike.Attack.Combo, strike.Attack.Air, strike.Attack.Signature);
            ProjectileStep(dt);
            ScoreContacts(contactsStart);
            if (IsLesson && Lesson < 4)
            {
                lessonGuard = Fighters[0].Guard ? lessonGuard + dt : 0;
                bool passed = Lesson == 0 && (inputs[0].Left || inputs[0].Right) && Math.Abs(Fighters[0].X - 600) >= 50 || Lesson == 1 && lessonGuard >= .25f;
                for (int i = contactsStart; i < Events.Count; i++)
                {
                    var e = Events[i];
                    if (e.Type == "hit" && e.Owner == 0 && ((Lesson == 2 && e.Button == "a") || (Lesson == 3 && e.Button == "b"))) passed = true;
                }
                if (passed) { Winner = RoundWinner = 0; Wins[0] = 1; Phase = BattlePhase.MatchOver; }
            }
            else if (Mode != BattleMode.Practice && (Fighters[0].Hp <= 0 || Fighters[1].Hp <= 0 || Time <= 0)) EndRound();
            foreach (var f in Fighters) SetAnimation(f);
        }

        void TickPoison(Fighter f, float dt)
        {
            if (!f.IsPoisoned || f.Hp <= 0) return;
            f.PoisonTickTimer -= dt;
            while (f.PoisonTickTimer <= .00005f && f.PoisonTicksRemaining > 0)
            {
                f.PoisonTicksRemaining--; f.PoisonTickTimer += 1;
                if (Mode == BattleMode.Practice && f.Index == 1) PracticeDamage += f.PoisonDamage;
                else if (!(IsLesson && Lesson < 4)) { f.Hp = Math.Max(0, f.Hp - f.PoisonDamage); if (f.Hp <= 0 && f.PoisonSignature) lethalSignature = f.PoisonOwner; }
                f.LastHitAge = 0; f.Flash = .12f;
                Emit(new BattleEvent { Type = "poisontick", Kind = "flask", Owner = f.PoisonOwner,
                    Target = f.Index, X = f.X, Y = f.Y + 100, Damage = f.PoisonDamage });
            }
            if (!f.IsPoisoned) f.PoisonTickTimer = 0;
        }

        void TeacherStep(Fighter f, float dt)
        {
            SettleTimers(f, dt);
            f.X = 870; f.Y = f.Vx = f.Vy = 0; f.Grounded = true; f.Facing = -1;
            f.Guard = false; f.Attack = null; if (!IsLesson || Lesson < 4) f.Hp = f.MaxHp; f.Stamina = f.MaxStamina;
        }

        void Settle(Fighter f, float dt)
        {
            f.Flash = Math.Max(0, f.Flash - dt); f.Hitstun = Math.Max(0, f.Hitstun - dt);
            f.GuardBroken = Math.Max(0, f.GuardBroken - dt);
            if (!f.Grounded || f.Y > 0)
            {
                f.Vy -= World.Gravity * dt; f.Y += f.Vy * dt;
                if (f.Y <= 0) { f.Y = f.Vy = 0; f.Grounded = true; }
            }
        }

        void FighterStep(Fighter f, Fighter opponent, float dt, InputFrame input)
        {
            SettleTimers(f, dt);
            if (f.Attack == null && !input.Guard && f.Hitstun <= 0 && Math.Abs(opponent.X - f.X) > 2)
                f.Facing = opponent.X > f.X ? 1 : -1;
            // Holding guard preserves the committed direction; crossing behind beats it.
            f.Guard = input.Guard && f.Grounded && f.Hitstun <= 0 && f.GuardBroken <= 0 && f.Attack == null && f.Hp > 0;
            if(!f.HasPenalty(ClubTrait.Ink))f.Stamina = Clamp(f.Stamina + dt * (f.Guard ? 4 : f.GuardBroken > 0 ? 6 : 25) * f.StatMultiplier, 0, f.MaxStamina);
            if (f.Hp > 0 && f.Hitstun <= 0 && f.GuardBroken <= 0)
            {
                if (buffers[f.Index, 2] > 0 && !f.HasPenalty(ClubTrait.Spike) && f.ShockRemaining<=0 && f.Grounded && f.Attack == null)
                {
                    f.FinisherQueued = false; f.JustGuardWindow = 0;
                    buffers[f.Index, 2] = 0; f.Vy = f.Club.Stats.Jump;
                    if(f.HasTalent(ClubTrait.Rebound)){f.Vy*=1.3f;f.TalentTime=0;} f.Grounded = false; f.Guard = false;
                    Emit(new BattleEvent { Type = "jump", Owner = f.Index, X = f.X, Y = f.Y });
                }
                if (f.FinisherQueued && f.FinisherReady && f.Grounded && f.Attack == null && f.BCooldown <= 0)
                {
                    buffers[f.Index, 0] = buffers[f.Index, 1] = 0;
                    StartAttack(f, "b", 0, true);
                }
                else if (buffers[f.Index, 0] > 0)
                {
                    if (f.Attack != null && f.Attack.Button == "a" && !f.Attack.Air && f.Attack.Combo < 2 && f.Attack.Elapsed >= .055f)
                    { f.Attack.Queued = true; buffers[f.Index, 0] = 0; }
                    else if (f.Attack == null)
                    { StartAttack(f, "a", f.ComboWindow > 0 ? Math.Min(2, f.ComboStage) : 0); buffers[f.Index, 0] = 0; }
                }
                else if (buffers[f.Index, 1] > 0 && f.Attack == null && f.BCooldown <= 0)
                { StartAttack(f, "b", 0); buffers[f.Index, 1] = 0; }
            }
            bool locked = f.Attack != null || f.Hitstun > 0 || f.GuardBroken > 0 || f.Hp <= 0;
            if (!locked)
            {
                int direction = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
                float speed = f.Club.Stats.Speed * (f.Guard ? f.Club.Stats.GuardMove : input.Down ? .5f : 1);
                float slow = Math.Max(f.HasPenalty(ClubTrait.Paint) ? f.PaintSlow : 0, f.CardSlowRemaining > 0 ? .30f : 0);
                if (f.ShockRemaining>0) slow=Math.Max(slow,.35f);
                f.Vx = Approach(f.Vx, direction * speed * (1 - slow) * (f.HasTalent(ClubTrait.Dash)?1.35f:1f), dt * (f.Grounded ? 3000 : 2000));
            }
            else if (f.Attack != null && f.Attack.Move.Kind == "bike")
                f.Vx = f.IsBicycling ? f.Facing * f.Attack.Move.Lunge : 0;
            else if (f.Attack != null && f.Attack.Move.Lunge > 0
                && f.Attack.Elapsed >= f.Attack.Move.Startup - .06f
                && f.Attack.Elapsed < f.Attack.Move.Startup + f.Attack.Move.Active)
                f.Vx = f.Facing * f.Attack.Move.Lunge;
            else f.Vx = Approach(f.Vx, 0, dt * (f.Grounded ? 1800 : 500));
            float previousX = f.X;
            float travel = f.Vx * dt;
            if (f.IsBicycling)
                travel = f.Facing * Math.Min(Math.Abs(travel), Math.Max(0, f.Attack.Move.ChargeDistance - f.Attack.ChargeTravel));
            f.X = Clamp(f.X + travel, 36, World.Width - 36);
            if (f.IsBicycling)
            {
                var bike = f.Attack;
                bike.ChargeTravel += Math.Abs(f.X - previousX);
                if (bike.ChargeTravel >= bike.Move.ChargeDistance - .001f || Math.Abs(f.X - previousX - travel) > .001f)
                    EndBike(f, bike);
            }
            if (!f.Grounded)
            {
                f.Vy -= World.Gravity * dt; f.Y += f.Vy * dt;
                if (f.Y <= 0) { f.Y = f.Vy = 0; f.Grounded = true; }
            }
            if (f.Attack != null)
            {
                var attack = f.Attack; attack.Elapsed += dt;
                if (attack.Move.Kind == "bike" && !attack.BikeEnded
                    && attack.Elapsed >= attack.Move.Startup + attack.Move.Active) EndBike(f, attack);
                if (attack.Elapsed >= attack.Total)
                {
                    f.Attack = null;
                    if (attack.Button == "a" && !attack.Air)
                    {
                        f.ComboStage = attack.Combo < 2 ? attack.Combo + 1 : 0;
                        f.ComboWindow = attack.Combo < 2 ? .28f : 0;
                        if (attack.Queued && attack.Combo < 2 && f.Hp > 0 && f.Hitstun <= 0)
                            StartAttack(f, "a", attack.Combo + 1);
                    }
                    else { f.ComboStage = 0; f.ComboWindow = 0; }
                }
            }
        }

        static void SettleTimers(Fighter f, float dt)
        {
            f.Flash = Math.Max(0, f.Flash - dt); f.Hitstun = Math.Max(0, f.Hitstun - dt);
            f.GuardBroken = Math.Max(0, f.GuardBroken - dt); f.Invulnerable = Math.Max(0, f.Invulnerable - dt);
            f.JustGuardWindow = Math.Max(0, f.JustGuardWindow - dt);
            f.JustGuardLock = Math.Max(0, f.JustGuardLock - dt);
            if (f.FinisherReady)
            {
                f.FinisherRemaining -= dt;
                if (f.FinisherRemaining <= 0) f.ClearFinisher();
            }
            f.LastHitAge += dt; f.ComboWindow = Math.Max(0, f.ComboWindow - dt);
            if (f.HitCount > 0)
            {
                f.ChainRemaining -= dt;
                if (f.ChainRemaining <= 0) f.ClearChain();
            }
        }

        void EndBike(Fighter f, AttackState attack)
        {
            if (attack.BikeEnded) return;
            attack.BikeEnded = true; f.Vx = 0;
            Emit(new BattleEvent { Type = "bikeend", Kind = "bike", Owner = f.Index, Target = 1 - f.Index,
                Signature = attack.Signature, MoveName = attack.Move.Name, X = f.X, Y = f.Y + 40 });
        }

        void StartAttack(Fighter f, string button, int combo, bool signature = false)
        {
            bool air = !f.Grounded;
            var move = button == "a" ? f.Club.LightMoves[combo] : f.Club.StrongMove;
            if((button=="a" && f.HasTalent(ClubTrait.Tempo)) || (button=="b" && f.QuickStrong))
            {
                move=move.Copy();
                move.Startup*=button=="a"?.70f:.65f;
                if(button=="b")f.QuickStrong=false;
            }
            if (button != "a" || air || combo != f.ConfirmedLights || f.FinisherReady) f.ClearFinisher();
            f.JustGuardWindow = 0;
            if (signature)
            {
                move = move.Copy();
                move.Name = ClubSignature.For(f.ClubId).Name;
                move.Damage *= 1.5f; move.GuardDamage *= 1.15f; move.Knockback *= 1.3f;
                move.Startup *= .70f;
                if (move.Projectile == null) move.Reach += 18;
                else move.Projectile.Height = Math.Min(move.Projectile.Height, World.BodyHeight - move.Projectile.Radius);
                Emit(new BattleEvent { Type = "signature", Signature = true, Owner = f.Index, Target = 1 - f.Index,
                    Button = button, Kind = move.Kind, MoveName = move.Name, X = f.X, Y = f.Y + 100 });
            }
            if (air)
            {
                move = move.Copy(); move.Low = 10; move.High = 130;
                if (button == "a") ClubMotion.ApplyAirLight(f.Club.Id, move);
                // Air strong remains usable as a kick; bicycles stay on the floor.
                if (move.Kind == "bike") { move.Kind = "kick"; move.Name = "空中キック"; move.ChargeDistance = move.Lunge = 0; move.Active = .12f; }
                move.Startup *= .8f; move.Total *= .86f; move.Damage = (float)Math.Round(move.Damage * .92f);
                if (move.Projectile != null) { move.Projectile.Vy = -160; if (move.Projectile.Gravity == 0) move.Projectile.Gravity = 160; }
            }
            f.Guard = false;
            f.Attack = new AttackState { Move = move, Button = button, Elapsed = 0, Total = move.Total, Combo = combo,
                Air = air, Signature = signature, ChargeOriginX = f.X };
            if (button == "b") f.BCooldown = move.Cooldown;
            if (f.Grounded) f.Vx *= .25f;
            if (move.Kind == "bike") f.Vx = 0;
            Emit(new BattleEvent { Type = "attack", Owner = f.Index, Button = button, Combo = combo,
                Air = air, Signature = signature, MoveName = move.Name, Kind = move.Kind, X = f.X, Y = f.Y + 100 });
        }

        HitBox AttackBox(Fighter f)
        {
            var move = f.Attack.Move; const float near = 15;
            return new HitBox { X = f.Facing == 1 ? f.X + near : f.X - near - move.Reach,
                Y = f.Y + move.Low, Width = move.Reach, Height = move.High - move.Low, Owner = f.Index, Type = "attack" };
        }

        void PushFighters()
        {
            var a = Fighters[0]; var b = Fighters[1];
            if (Mode == BattleMode.Practice || IsLesson)
            {
                if (Math.Abs(a.Y) <= 125 && Math.Abs(a.X - b.X) < 62)
                    a.X = a.X <= b.X ? b.X - 62 : b.X + 62;
                return;
            }
            if (Math.Abs(a.Y - b.Y) > 125) return;
            float delta = b.X - a.X; float distance = Math.Abs(delta); const float required = 62;
            if (distance >= required) return;
            float sign = delta >= 0 ? 1 : -1, amount = (required - distance) / 2;
            a.X = Clamp(a.X - sign * amount, 36, World.Width - 36); b.X = Clamp(b.X + sign * amount, 36, World.Width - 36);
            float remaining = required - Math.Abs(b.X - a.X);
            if (remaining > 0)
            {
                if (a.X <= 36 || a.X >= World.Width - 36) b.X = Clamp(b.X + sign * remaining, 36, World.Width - 36);
                else a.X = Clamp(a.X - sign * remaining, 36, World.Width - 36);
            }
        }

        void SpawnProjectile(Fighter f, AttackState attack)
        {
            var definition = attack.Move.Projectile;
            var projectile = new Projectile { Id = ++projectileId, Owner = f.Index,
                X = f.X + f.Facing * 46, Y = f.Y + definition.Height,
                Vx = definition.Speed * f.Facing, Vy = definition.Vy, Gravity = definition.Gravity,
                Radius = definition.Radius, Kind = definition.Kind, Color = f.Club.Color, Life = definition.Life,
                MoveName = attack.Move.Name, Air = attack.Air, Signature = attack.Signature,
                MaxRange = definition.Range, PoisonTicks = attack.Move.PoisonTicks, PoisonTickDamage = attack.Move.PoisonTickDamage,
                Damage = attack.Move.Damage, Knockback = attack.Move.Knockback,
                GuardDamage = attack.Move.GuardDamage, Stun = attack.Move.Stun };
            Projectiles.Add(projectile);
            Emit(new BattleEvent { Type = "projectile", Owner = f.Index, Target = 1 - f.Index, X = projectile.X, Y = projectile.Y,
                Kind = projectile.Kind, Signature = attack.Signature, MoveName = attack.Move.Name, Button = "b", Projectile = true });
        }

        void ProjectileStep(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                var p = Projectiles[i];
                float oldX = p.X, oldY = p.Y;
                float step = Math.Min(dt, Math.Max(0, p.Life));
                if (Math.Abs(p.Vx) > .001f) step = Math.Min(step, Math.Max(0, p.MaxRange - p.Distance) / Math.Abs(p.Vx));
                p.Life -= dt; p.Age += step; p.Vy -= p.Gravity * step;
                p.X += p.Vx * step; p.Y += p.Vy * step; p.Distance += Math.Abs(p.X - oldX);
                var target = Fighters[1 - p.Owner];
                if (target.Hp > 0 && target.Invulnerable <= 0 && SweptHit(oldX, oldY, p.X, p.Y, p.Radius, target.Hurtbox()))
                {
                    Damage(target, p.Owner, new MoveDefinition { Damage = p.Damage, Knockback = p.Knockback,
                        GuardDamage = p.GuardDamage, Stun = p.Stun, Color = p.Color, Kind = p.Kind, Name = p.MoveName, Button = "b",
                        PoisonTicks = p.PoisonTicks, PoisonTickDamage = p.PoisonTickDamage }, oldX, true, p.Y, 0, p.Air, p.Signature);
                    Projectiles.RemoveAt(i);
                }
                else if (p.Life <= 0 || p.Distance >= p.MaxRange - .001f || p.X < -50 || p.X > World.Width + 50 || p.Y < -p.Radius)
                    Projectiles.RemoveAt(i);
            }
        }

        static bool SweptHit(float x0, float y0, float x1, float y1, float radius, HitBox box)
        {
            float enter = 0, exit = 1;
            return SegmentAxis(x0, x1 - x0, box.X - radius, box.X + box.Width + radius, ref enter, ref exit)
                && SegmentAxis(y0, y1 - y0, box.Y - radius, box.Y + box.Height + radius, ref enter, ref exit);
        }

        static bool SegmentAxis(float origin, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Math.Abs(delta) < .000001f) return origin >= min && origin <= max;
            float a = (min - origin) / delta, b = (max - origin) / delta;
            if (a > b) { float swap = a; a = b; b = swap; }
            enter = Math.Max(enter, a); exit = Math.Min(exit, b);
            return enter <= exit;
        }

        void Damage(Fighter target, int owner, MoveDefinition move, float sourceX, bool projectile, float hitY, int combo, bool air, bool signature)
        {
            bool inFront = (sourceX - target.X) * target.Facing >= 0;
            bool blocked = target.Guard && inFront && target.GuardBroken <= 0;
            if (blocked && target.JustGuardWindow > 0)
            {
                ResolveJustGuard(target, owner, move, projectile, hitY, signature);
                return;
            }
            var attacker = Fighters[owner];
            float fireScale = move.Button=="b" ? 1+attacker.Cards.charm.Get(CharmSkill.Fire)*.012f : 1;
            bool broken = false; float damage = move.Damage * fireScale * target.DamageReceived * (!blocked && target.HasPenalty(ClubTrait.Catalyst)?1.2f:1);
            if (move.PoisonTicks > 0)
            {
                target.PoisonTicksRemaining = move.PoisonTicks; target.PoisonTickTimer = 1;
                target.PoisonSignature = signature; target.PoisonDamage = move.PoisonTickDamage * target.DamageReceived; target.PoisonOwner = owner;
                Emit(new BattleEvent { Type = "poison", Kind = move.Kind, Owner = owner, Target = target.Index,
                    Signature = signature, MoveName = move.Name, X = target.X, Y = target.Y + 100 });
            }
            if (blocked)
            {
                target.Stamina = Math.Max(0, target.Stamina - move.GuardDamage * target.Club.Stats.GuardCost);
                if (target.Stamina <= 0)
                {
                    broken = true; target.Guard = false; target.GuardBroken = ClubTraining.GuardRecovery(target.Level, target.ClubId); target.Hitstun = .55f;
                    Emit(new BattleEvent { Type = "guardbreak", Owner = owner, Target = target.Index,
                        Signature = signature, MoveName = move.Name, Kind = move.Kind, X = target.X, Y = target.Y + 100 });
                }
                else
                {
                    damage = move.PoisonTicks > 0 ? 0 : Math.Max(1, (float)Math.Round(damage * target.Club.Stats.GuardScale)); target.Hitstun = .075f;
                    Emit(new BattleEvent { Type = "block", Owner = owner, Target = target.Index, X = target.X, Y = hitY,
                        Damage = damage, Projectile = projectile, Kind = move.Kind, Signature = signature, MoveName = move.Name });
                }
            }
            bool practiceTeacher = Mode == BattleMode.Practice && target.Index == 1;
            if (practiceTeacher) { PracticeDamage += damage; PracticeHits++; }
            else if (!(IsLesson && Lesson < 4))
            {
                bool alive = target.Hp > 0;
                target.Hp = Math.Max(0, target.Hp - damage);
                if (alive && target.Hp <= 0 && signature) lethalSignature = owner;
            }
            target.LastHitAge = 0; target.Flash = blocked && !broken ? .08f : .16f;
            if (!blocked || broken)
            {
                target.Attack = null; target.ComboWindow = 0; target.ComboStage = 0;
                target.Hitstun = Math.Max(target.Hitstun, move.Stun);
                Emit(new BattleEvent { Type = "hit", Owner = owner, Target = target.Index, X = target.X, Y = hitY,
                    Damage = damage, Projectile = projectile, Kind = move.Kind, Combo = combo, Button = move.Button, Air = air, MoveName = move.Name,
                    Signature = signature, BrokeGuard = broken });
            }
            if (Mode == BattleMode.Cpu && owner == 1)
            {
                cpu.OnConnected(blocked, Math.Max(target.GuardBroken, target.Hitstun));
                if (cpu.Yielding)
                {
                    buffers[1, 0] = buffers[1, 1] = 0;
                    if (Fighters[1].Attack != null) Fighters[1].Attack.Queued = false;
                }
            }
            float direction = sourceX <= target.X ? 1 : -1;
            target.Vx = practiceTeacher || IsLesson ? 0 : direction * move.Knockback * (blocked && !broken ? .25f : 1);
            if (!practiceTeacher && !IsLesson && !blocked && move.Damage >= 26 && target.Grounded) { target.Vy = 110; target.Grounded = false; }
            if (!blocked && move.Button == "b")
            {
                float ordinaryHitstun = target.Hitstun;
                ApplyClubAbility(attacker, target, hitY, signature);
                if (target.Hp > 0)
                {
                    ApplyAttackCard(attacker, target, hitY, ordinaryHitstun);
                    ApplyCharm(attacker, target, hitY, ordinaryHitstun, signature);
                }
            }
            Hitstop = Math.Max(Hitstop, blocked && !broken ? .028f : .042f);
        }

        float StatusStrength(StatusEffect effect, Fighter attacker, Fighter target, float hitY)
        {
            float strength = 1 - AttributeCards.Resistance(effect, attacker, target);
            if (strength <= 0)
            {
                string name = effect == StatusEffect.Stun ? "衝撃" : effect == StatusEffect.Slow ? "鈍足" :
                    effect == StatusEffect.Shock ? "痺れ" : "火傷";
                Emit(new BattleEvent { Type = "resist", Owner = target.Index, Target = target.Index,
                    Kind = effect.ToString(), X = target.X, Y = hitY, MoveName = name + "を防いだ" });
            }
            return strength;
        }

        void ApplyAttackCard(Fighter attacker, Fighter target, float hitY, float ordinaryHitstun)
        {
            var card = attacker.Cards.attack;
            if (!AttributeCards.IsAttack(card) || target.CardCooldown > 0) return;
            target.CardCooldown = 4;
            if (card != AttributeCard.Wide)
            {
                float strength = StatusStrength(card == AttributeCard.Stun ? StatusEffect.Stun : StatusEffect.Slow, attacker, target, hitY);
                if (strength <= 0) return;
                if (card == AttributeCard.Stun) target.Hitstun = Math.Max(target.Hitstun, ordinaryHitstun + .28f * strength);
                else target.SlowWithCard(1.6f * strength);
            }
            Emit(new BattleEvent { Type = "attackcard", Owner = attacker.Index, Target = target.Index,
                Kind = card.ToString(), X = target.X, Y = hitY, MoveName = AttributeCards.Name(card) });
        }

        void ApplyCharm(Fighter attacker, Fighter target, float y, float ordinaryHitstun, bool signature)
        {
            var roll=attacker.Cards.charm;
            if (!roll.first.Valid || target.CharmCooldown>0) return;
            target.CharmCooldown=4;
            CharmSkill effect=roll.Get(CharmSkill.Fire)>0 ? CharmSkill.Fire : CharmSkill.None;
            int stun=roll.Get(CharmSkill.Stun), shock=roll.Get(CharmSkill.Shock), burn=roll.Get(CharmSkill.Burn);
            if (stun>0)
            {
                float duration=stun*.025f*StatusStrength(StatusEffect.Stun,attacker,target,y);
                if (duration>0)
                {
                    target.Hitstun=Math.Max(target.Hitstun,ordinaryHitstun+duration);
                    effect=CharmSkill.Stun;
                }
            }
            if (shock>0)
            {
                float duration=shock*.12f*StatusStrength(StatusEffect.Shock,attacker,target,y);
                if (duration>0)
                {
                    target.ShockRemaining=Math.Max(target.ShockRemaining,duration);
                    effect=CharmSkill.Shock;
                }
            }
            if (burn>0)
            {
                float damage=burn*.4f*StatusStrength(StatusEffect.Burn,attacker,target,y);
                if (damage>0)
                {
                    ApplyBurn(attacker,target,damage,signature);
                    effect=CharmSkill.Burn;
                }
            }
            if (effect!=CharmSkill.None)
                Emit(new BattleEvent { Type="charm", Owner=attacker.Index, Target=target.Index,
                    X=target.X, Y=y, Kind=effect.ToString(), MoveName="護石カード発動" });
        }

        static void ApplyBurn(Fighter attacker, Fighter target, float damage, bool signature)
        {
            if (target.BurnTicks>0 && target.BurnDamage>damage) return;
            target.BurnTicks=2;
            target.BurnTimer=1;
            target.BurnDamage=damage;
            target.BurnOwner=attacker.Index;
            target.BurnSignature=signature;
        }

        void ApplyClubAbility(Fighter attacker,Fighter target,float hitY,bool signature)
        {
            var ability = attacker.Ability;
            if(ability == null || (ability.Trait != ClubTrait.Wide && target.TraitCooldown > 0))return;
            bool movable=Mode!=BattleMode.Practice && !IsLesson;
            float direction=target.X>=attacker.X?1:-1;
            switch(ability.Trait)
            {
                case ClubTrait.Dash: attacker.Talent=ability.Trait;attacker.TalentTime=1.8f;break;
                case ClubTrait.Thunder:
                    float stun = StatusStrength(StatusEffect.Stun, attacker, target, hitY);
                    if (stun <= 0) return;
                    target.Hitstun += .32f * stun;
                    break;
                case ClubTrait.Drive: if(movable)target.X=Clamp(target.X+direction*70,36,World.Width-36);break;
                case ClubTrait.Spike: target.Penalty=ability.Trait;target.PenaltyTime=.9f;break;
                case ClubTrait.Rally: attacker.BCooldown=Math.Max(0,attacker.BCooldown-.8f);break;
                case ClubTrait.Backspin:
                    if(movable)target.X-=direction*Math.Min(65,Math.Max(0,Math.Abs(target.X-attacker.X)-62));
                    break;
                case ClubTrait.Weave: attacker.Invulnerable=Math.Max(attacker.Invulnerable,.28f);break;
                case ClubTrait.Ember:
                    float burn = StatusStrength(StatusEffect.Burn, attacker, target, hitY);
                    if (burn <= 0) return;
                    ApplyBurn(attacker,target,4*burn,signature);
                    break;
                case ClubTrait.Tempo: case ClubTrait.Rebound: attacker.Talent=ability.Trait;attacker.TalentTime=2;break;
                case ClubTrait.Paint:
                    float slow = StatusStrength(StatusEffect.Slow, attacker, target, hitY);
                    if (slow <= 0) return;
                    target.PaintSlow = .40f;
                    target.Penalty = ability.Trait;
                    target.PenaltyTime = 1.6f * slow;
                    break;
                case ClubTrait.Catalyst: case ClubTrait.Ink: target.Penalty=ability.Trait;target.PenaltyTime=2;break;
                case ClubTrait.Check: target.BCooldown=Math.Max(target.BCooldown,1.2f);break;
                case ClubTrait.Steal:
                    float stolen=Math.Min(24,target.Stamina);target.Stamina-=stolen;attacker.Stamina=Math.Min(attacker.MaxStamina,attacker.Stamina+stolen);
                    break;
                case ClubTrait.Breath: attacker.Hp=Math.Min(attacker.MaxHp,attacker.Hp+attacker.MaxHp*.06f);break;
                case ClubTrait.Feather: attacker.QuickStrong=true;break;
                case ClubTrait.Throw: if(movable){target.Grounded=false;target.Vy=350;}break;
            }
            if(ability.Trait!=ClubTrait.Wide)target.TraitCooldown=3;
            Emit(new BattleEvent{Type="clubtrait",Owner=attacker.Index,Target=target.Index,Kind=attacker.ClubId,
                X=target.X,Y=hitY,MoveName=ability.Name});
        }

        void ResolveJustGuard(Fighter defender, int owner, MoveDefinition move, bool projectile, float hitY, bool signature)
        {
            Fighter attacker = Fighters[owner];
            defender.JustGuardWindow = 0;
            defender.Invulnerable = Math.Max(defender.Invulnerable, .18f);
            if (!projectile || Math.Abs(attacker.X - defender.X) < defender.Club.LightMoves[0].Reach + 58)
            {
                if (attacker.IsBicycling) EndBike(attacker, attacker.Attack);
                attacker.Attack = null; attacker.ComboWindow = 0; attacker.ComboStage = 0;
                attacker.Hitstun = Math.Max(attacker.Hitstun, .36f);
                attacker.Vx = 0;
            }
            if (Mode == BattleMode.Cpu && owner == 1) cpu.OnConnected(true, 0);
            buffers[owner, 0] = buffers[owner, 1] = 0;
            Hitstop = Math.Max(Hitstop, .055f);
            Emit(new BattleEvent { Type = "justguard", Owner = defender.Index, Target = owner, Kind = move.Kind,
                MoveName = move.Name, Button = move.Button, Projectile = projectile, Signature = signature,
                X = defender.X, Y = hitY });
        }

        // A guard or a counter ends the string. Resolve interruptions first so a
        // simultaneous trade starts a fresh count for both players, on either side.
        void ScoreContacts(int start)
        {
            for (int i = start; i < Events.Count; i++)
            {
                BattleEvent e = Events[i];
                int interrupted = e.Type == "hit" || e.Type == "justguard" ? e.Target
                    : e.Type == "block" || e.Type == "guardbreak" ? e.Owner : -1;
                if (interrupted >= 0)
                {
                    Fighters[interrupted].ClearChain();
                    Fighters[interrupted].ClearFinisher();
                }
            }
            for (int i = start; i < Events.Count; i++)
            {
                BattleEvent e = Events[i];
                if (e.Type != "hit") continue;
                Fighter attacker = Fighters[e.Owner];
                e.HitCount = ++attacker.HitCount;
                attacker.LastMoveName = e.MoveName;
                attacker.ChainRemaining = Fighter.ChainDuration;
                bool canConfirm = HumanControlled(e.Owner) || (options.Boss && ((int)Difficulty >= 6 || options.StoryCpu.Judgment >= 5) || options.StoryCpu.Judgment >= 8);
                if (!e.BrokeGuard && canConfirm && e.Button == "a" && !e.Air && e.Combo == attacker.ConfirmedLights)
                {
                    attacker.ConfirmedLights++;
                    if (attacker.ConfirmedLights == 3 && attacker.Hp > 0 && Fighters[e.Target].Hp > 0 && Time > 0)
                    {
                        attacker.FinisherRemaining = Fighter.FinisherDuration;
                        Emit(new BattleEvent { Type = "finisherready", Owner = e.Owner, Target = e.Target,
                            MoveName = ClubSignature.For(attacker.ClubId).Name, X = attacker.X, Y = attacker.Y + 100 });
                    }
                }
            }
        }

        void EndRound()
        {
            float a = Fighters[0].Hp, b = Fighters[1].Hp;
            int result = a == b ? -1 : a > b ? 0 : 1;
            Winner = RoundWinner = result;
            SignatureKO = result >= 0 && lethalSignature == result && Fighters[1-result].Hp <= 0;
            if (result >= 0) Wins[result]++;
            Phase = result >= 0 && Wins[result] >= (options.LeagueMatch ? 1 : 2) ? BattlePhase.MatchOver : BattlePhase.RoundOver;
            foreach (var f in Fighters) { f.Guard = false; f.Attack = null; f.Vx = 0; f.ClearFinisher(); SetAnimation(f); }
            Projectiles.Clear(); Emit(new BattleEvent { Type = "roundend", Winner = result });
            if (Phase == BattlePhase.MatchOver) Emit(new BattleEvent { Type = "matchend", Winner = result });
        }

        static void SetAnimation(Fighter f)
        {
            f.State = f.Hp <= 0 ? "down" : f.Hitstun > 0 || f.GuardBroken > 0 ? "hurt" : f.Attack != null ? "attack"
                : f.Guard ? "guard" : !f.Grounded ? "jump" : Math.Abs(f.Vx) > 20 ? "run" : "idle";
            f.Animation = f.State != "attack" ? f.State : f.Attack.Air ? (f.Attack.Button == "a" ? "airA" : "airB")
                : f.Attack.Button == "a" ? "attackA" + (f.Attack.Combo + 1) : "attackB";
        }

        public List<HitBox> GetHitboxes()
        {
            var result = new List<HitBox> { Fighters[0].Hurtbox(), Fighters[1].Hurtbox() };
            foreach (var f in Fighters)
                if (f.Attack != null && f.Attack.Move.Projectile == null && f.Attack.Elapsed >= f.Attack.Move.Startup
                    && f.Attack.Elapsed < f.Attack.Move.Startup + f.Attack.Move.Active && !f.Attack.BikeEnded) result.Add(AttackBox(f));
            foreach (var p in Projectiles) result.Add(new HitBox { X = p.X - p.Radius, Y = p.Y - p.Radius,
                Width = p.Radius * 2, Height = p.Radius * 2, Type = "projectile", Owner = p.Owner });
            return result;
        }

        static float Clamp(float value, float min, float max) { return Math.Max(min, Math.Min(max, value)); }
        static float Approach(float value, float target, float amount)
        { return value < target ? Math.Min(target, value + amount) : Math.Max(target, value - amount); }
    }
}
