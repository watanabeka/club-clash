using System;
using System.Collections.Generic;

namespace ClubClash
{
    internal sealed class CpuBrain
    {
        // A decision uses the visible situation at observation time. Its buttons and
        // direction become effective together after the reaction delay, even on Lv5.
        struct Pace
        {
            public readonly float Reaction, Think, MoveHold, Light, Strong, Defend, FollowUp, Rest;
            public readonly int Burst;
            public Pace(float reaction, float think, float moveHold, float light, float strong,
                float defend, float followUp, int burst, float rest)
            {
                Reaction = reaction; Think = think; MoveHold = moveHold; Light = light; Strong = strong;
                Defend = defend; FollowUp = followUp; Burst = burst; Rest = rest;
            }
        }

        static readonly Pace[] levels = {
            new Pace(.50f, .18f, .26f, .49f, .30f, .22f, 0,    1, .95f),
            new Pace(.39f, .14f, .31f, .61f, .43f, .36f, 0,    1, .69f),
            new Pace(.29f, .10f, .40f, .72f, .59f, .54f, .39f, 2, .52f),
            new Pace(.23f, .08f, .42f, .80f, .72f, .68f, .56f, 2, .43f),
            new Pace(.19f, .07f, .42f, .87f, .82f, .80f, .72f, 3, .36f),
            new Pace(.155f,.06f,.43f,.90f,.85f,.84f,.79f,3,.32f),
            new Pace(.13f,.055f,.44f,.93f,.89f,.88f,.85f,3,.29f)
        };

        readonly int level, reading;
        readonly Pace pace;
        readonly CpuPersonality personality;
        readonly uint seed;
        uint rng;
        float clock, observeAt, applyAt, heldUntil, guardUntil, recentShotUntil, resumeAttackAt, lastContact;
        int contacts;
        InputFrame pending, held;
        bool pendingFollowUp;
        public float TargetDistance { get; private set; }
        public bool Yielding { get { return clock < resumeAttackAt; } }

        public CpuBrain(int difficulty, CpuPersonality style, uint matchSeed)
        {
            level = difficulty; pace = levels[level - 1]; personality = style;
            seed = matchSeed == 0 ? 74291u : matchSeed; Reset();
        }

        public CpuBrain(School.CpuProfile profile, CpuPersonality style, uint matchSeed)
            : this(profile.Strategy, style, matchSeed)
        {
            reading = profile.Judgment;
            float decision = (profile.Judgment - 1) / 9f;
            float input = (profile.Control - 1) / 29f;
            float attacks = (profile.Attack - 1) / 29f;
            pace = new Pace(.50f - .36f * input, .18f - .12f * input, .26f + .18f * input,
                .49f + .44f * decision, .30f + .59f * decision, .22f + .66f * decision,
                .85f * decision, 1 + (profile.Judgment - 1) / 4, .95f - .64f * attacks);
        }

        public void Reset()
        {
            rng = seed ^ 0x9e3779b9u;
            if (rng == 0) rng = 74291u;
            clock = observeAt = heldUntil = guardUntil = recentShotUntil = resumeAttackAt = 0;
            applyAt = float.PositiveInfinity; lastContact = -10; contacts = 0;
            pending = held = InputFrame.Empty; pendingFollowUp = false; TargetDistance = 0;
        }

        float Random()
        { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return rng / 4294967296f; }

        public void OnConnected(bool blocked, float targetStun)
        {
            if (clock - lastContact > 1.15f) contacts = 0;
            lastContact = clock;
            contacts++;
            if (!Yielding && contacts < pace.Burst && !blocked) return;

            // A blocked string ends immediately. Count the opening after stun ends,
            // including the longer guard break, so the defender has an actual turn.
            contacts = 0;
            // An already airborne projectile can still land during the opening.
            // Give the defender the full response time from that contact as well.
            resumeAttackAt = Math.Max(resumeAttackAt, clock + targetStun + pace.Rest + Random() * .10f);
            pending.A = pending.B = pending.Left = pending.Right = false; pendingFollowUp = false;
            held.Left = held.Right = false;
        }

        public InputFrame Update(float dt, Fighter f, Fighter op, List<Projectile> projectiles)
        {
            clock += dt;
            var output = InputFrame.Empty;
            if (clock >= applyAt)
            {
                bool available = f.Attack == null && f.Hitstun <= 0 && f.GuardBroken <= 0;
                bool recoveryInput = reading >= 5 && f.Attack == null && f.Hitstun > 0 &&
                    f.Hitstun < .12f && f.GuardBroken <= 0;
                bool earlyCommand = (level >= 6 || reading >= 5) && f.Grounded && f.Hitstun <= 0 && f.GuardBroken <= 0
                    && f.Attack != null && f.Attack.Total - f.Attack.Elapsed <= (level == 7 ? .10f : .06f);
                bool canFollow = pendingFollowUp && f.Hitstun <= 0 && f.GuardBroken <= 0 &&
                    (f.Attack == null ? f.ComboWindow > 0 : f.Attack.Button == "a" && f.Attack.Connected && f.Attack.Combo < 2);
                output.A = pending.A && !Yielding && (pendingFollowUp ? canFollow : available || earlyCommand || recoveryInput);
                output.B = pending.B && !Yielding && (available || earlyCommand || recoveryInput) && f.BCooldown <= 0;
                output.Jump = pending.Jump && available && f.Grounded;
                held = pending;
                heldUntil = clock + pace.MoveHold;
                if (held.Guard) guardUntil = clock + .54f;
                applyAt = float.PositiveInfinity;
            }
            if (clock >= observeAt)
            {
                float reaction = pace.Reaction * (.90f + Random() * .20f);
                pending = Observe(f, op, projectiles, reaction);
                applyAt = clock + reaction;
                observeAt = applyAt + pace.Think * (.75f + Random() * .50f);
            }
            output.Guard = held.Guard && clock < guardUntil && f.Stamina > 8 && !output.Jump;
            output.Left = held.Left && clock < heldUntil;
            output.Right = held.Right && clock < heldUntil;
            return output;
        }

        InputFrame Observe(Fighter f, Fighter op, List<Projectile> projectiles, float reaction)
        {
            var input = InputFrame.Empty;
            pendingFollowUp = false;
            float distance = Math.Abs(op.X - f.X);
            int toward = op.X > f.X ? 1 : -1;
            bool bow = level >= 4 && f.Club.StrongMove.Projectile?.Kind == "arrow";
            bool windup = op.Attack != null && op.Attack.Move.Projectile != null
                && op.Attack.Elapsed < op.Attack.Move.Startup;
            if (windup) recentShotUntil = clock + 1;
            bool unsafeBowCommit = false;
            Projectile threat = null;
            float imminent = float.PositiveInfinity, clearance = 0;
            foreach (var shot in projectiles)
            {
                if (shot.Owner == f.Index || Math.Abs(shot.Vx) < .001f) continue;
                if (bow && Battle.ProjectileThreat(shot, f, f.Club.StrongMove.Total + reaction)) unsafeBowCommit = true;
                float speed = shot.Vx - f.Vx;
                if (Math.Abs(speed) < .001f) continue;
                float time = (f.X - shot.X) / speed;
                if (time < 0 || time >= imminent || time > reaction + .40f || time > shot.Life
                    || shot.Distance + Math.Abs(shot.Vx) * time > shot.MaxRange) continue;
                float height = shot.Y + shot.Vy * time - .5f * shot.Gravity * time * time;
                if (height + shot.Radius < f.Y + 5 || height - shot.Radius > f.Y + World.BodyHeight) continue;
                threat = shot; imminent = time; clearance = height + shot.Radius - 5;
                recentShotUntil = clock + 1;
            }

            float desired = DesiredDistance(f, op);
            if (level >= 4 && clock < recentShotUntil && !bow) desired = f.Club.LightMoves[0].Reach + 12;
            TargetDistance = desired;
            float reach = f.Club.LightMoves[0].Reach;
            int move = distance > desired + 22 ? toward : distance < desired - 26 ? -toward : 0;
            if (level >= 4 && distance <= reach + 42) move = 0;
            if (Yielding && distance < reach + 65) move = -toward;
            if (move == -toward && !RetreatRoom(f, toward)) move = 0;
            input.Left = move < 0; input.Right = move > 0;

            bool meleeThreat = op.Attack != null && op.Attack.Move.Projectile == null && !op.Attack.Hit
                && op.Attack.Elapsed < op.Attack.Move.Startup + op.Attack.Move.Active
                && (f.X - op.X) * op.Facing >= 0 && distance < op.Attack.Move.Reach + 48;
            bool available = f.Attack == null && f.Hitstun <= 0 && f.GuardBroken <= 0;
            // Read the visible approach or a recently landed hit. Commit to the
            // response after the usual input delay, including during recovery.
            if (reading >= 3 && f.Attack == null && f.GuardBroken <= 0 && !Yielding)
            {
                float closing = Math.Max(0, -op.Vx * toward);
                float projected = distance - closing * reaction;
                bool approaching = closing > 40 && projected <= reach + 35 && distance <= reach + 135;
                if (approaching && f.Grounded && Random() < pace.Light)
                {
                    input.A = true;
                    return input;
                }
                bool underPressure = f.LastHitAge < .75f && distance < op.Club.LightMoves[0].Reach + 55;
                if (underPressure && f.Stamina > 20 && !f.Guard && Random() < .30f + .065f * reading)
                {
                    input.Guard = true; input.Left = input.Right = false;
                    return input;
                }
            }
            if (available && (meleeThreat || threat != null) && Random() < pace.Defend)
            {
                float remaining = Math.Max(0, imminent - reaction);
                bool clears = threat != null && remaining < .55f &&
                    f.Club.Stats.Jump * remaining - .5f * World.Gravity * remaining * remaining > clearance;
                input.Jump = level >= 3 && f.Grounded && clears && (threat.PoisonTicks > 0 || (!bow && clearance < 125));
                input.Guard = !input.Jump;
                input.Left = input.Right = false;
                return input;
            }
            bool canBufferRecovery = reading >= 5 && f.Hitstun < reaction + .12f;
            if (Yielding || (f.Hitstun > 0 && !canBufferRecovery) || f.GuardBroken > 0) return input;
            bool finishingRecovery = (level >= 6 || reading >= 5) && f.Attack != null &&
                f.Attack.Total - f.Attack.Elapsed < reaction + (level == 7 ? .10f : .06f);
            if((level>=6 || reading>=5) && f.FinisherReady && f.BCooldown<=0 && f.Grounded && Battle.CanStrongReach(f,op))
            { input.B=true; input.Left=input.Right=false; return input; }
            if (f.Attack != null && !finishingRecovery)
            {
                if (f.Attack.Button == "a" && !f.Attack.Air && f.Attack.Combo < 2 && f.Attack.Connected
                    && !f.Attack.Queued && distance <= f.Club.LightMoves[f.Attack.Combo + 1].Reach + 46
                    && Math.Abs(op.Y - f.Y) < 105 && Random() < pace.FollowUp)
                { input.A = true; pendingFollowUp = true; }
                return input;
            }

            float retreat = Math.Max(0, op.Vx * toward);
            float margin = level >= 4 ? Math.Max(0, retreat * f.Club.LightMoves[0].Startup - 10) : 0;
            if (distance + margin <= reach + 43 && Math.Abs(op.Y - f.Y) < 105 && Random() < pace.Light)
            {
                bool punish = op.Attack != null && op.Attack.Elapsed > op.Attack.Move.Startup + op.Attack.Move.Active;
                input.B = level >= 4 && f.Club.StrongMove.Projectile == null && f.BCooldown <= 0 && punish && distance > reach - 8;
                input.A = !input.B;
            }
            else if (f.BCooldown <= 0 && (f.Club.StrongMove.Projectile == null || f.Grounded)
                && !(bow && (unsafeBowCommit || windup)) && Battle.CanStrongReach(f, op)
                && StrongWorthUsing(f, op, distance) && Random() < pace.Strong)
                input.B = true;
            if (input.A || input.B) input.Left = input.Right = false;
            return input;
        }

        float DesiredDistance(Fighter f, Fighter opponent)
        {
            if (level <= 3)
            {
                // Personality is chosen before the match, not derived from the club.
                // Melee-only ranged personalities occasionally commit to an approach.
                bool meleeExcursion = f.Club.StrongMove.Projectile == null && clock % 4.8f > 2.8f;
                if (personality == CpuPersonality.Rushdown || meleeExcursion) return 78;
                return personality == CpuPersonality.KeepDistance ? 300 : 455;
            }
            if (f.Club.StrongMove.Projectile == null) return f.Club.LightMoves[0].Reach + 15;
            var projectile = f.Club.StrongMove.Projectile;
            float projectileSpeed = projectile.Speed;
            // A slow flask wants space to throw, a fast serve can threaten from farther.
            float ideal = Math.Min(500, Math.Max(320, projectileSpeed * .60f));
            bool bow = projectile.Kind == "arrow";
            if (bow) ideal = Math.Min(620, Math.Min(projectile.Range, projectile.Speed * projectile.Life) * .70f);
            if (opponent.Club.Stats.Speed > f.Club.Stats.Speed * 1.4f) ideal += 70;
            if (f.BCooldown > .25f && !bow) return f.Club.LightMoves[0].Reach + 18;
            // Curved shots have height-dependent safe ranges. In particular a flask
            // can pass above a grounded fighter at its otherwise ideal distance.
            // Use the same finite trajectory predicate as the combat simulation.
            float best = f.Club.LightMoves[0].Reach + 18, score = float.MaxValue;
            for (float candidate = 220; candidate <= World.Width - 150; candidate += 12)
            {
                if (!Battle.CanStrongReachAtDistance(f, candidate, 0)) continue;
                float error = Math.Abs(candidate - ideal);
                if (error < score) { best = candidate; score = error; }
            }
            return best;
        }

        static bool RetreatRoom(Fighter f, int toward)
        { return toward > 0 ? f.X > 86 : f.X < World.Width - 86; }

        bool StrongWorthUsing(Fighter f, Fighter op, float distance)
        {
            if (f.Club.StrongMove.Projectile == null) return distance > f.Club.LightMoves[0].Reach + 18;
            if (level <= 3)
            {
                if (personality == CpuPersonality.Rushdown) return distance < f.Club.LightMoves[0].Reach + 170;
                return distance > f.Club.LightMoves[0].Reach + 70;
            }
            bool enemyRecovering = op.Attack != null && op.Attack.Elapsed > op.Attack.Move.Startup;
            float enemyApproach = op.Vx * (f.X > op.X ? 1 : -1);
            float safeDistance = f.Club.LightMoves[0].Reach + 95 + Math.Max(0, enemyApproach) * f.Club.StrongMove.Startup;
            if (f.Club.StrongMove.Projectile.Kind == "arrow") return distance > safeDistance && op.Y < 130;
            return distance > safeDistance && (clock >= recentShotUntil || enemyRecovering)
                && op.Y < 130;
        }
    }
}
