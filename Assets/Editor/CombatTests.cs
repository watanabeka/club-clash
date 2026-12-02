#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using ClubClash;
using UnityEditor;
using UnityEngine;

public static class CombatTests
{
    public static string LastReport { get; private set; }
    static readonly List<string> results = new List<string>();
    static int failures;

    [MenuItem("Club Clash/Run combat checks")]
    static void MenuRun() { RunAll(); }

    public static bool RunAll()
    {
        results.Clear(); failures = 0;
        Check("mobile_layout_spacing_controls_names_and_sizes", MobileUiChecks.Run);
        Check("catalog_ratings_and_reach_timing", CatalogBalance);
        Check("boxing_closes_soccer_in_two_shots", BoxingApproach);
        Check("ranged_cooldown_preserves_other_actions", CooldownActions);
        Check("one_hit_per_attack_and_no_hit_outside_reach", MeleeGeometry);
        Check("club_abilities_unlock_at_level_20_and_reset",TrainingTraits);
        Check("guard_item_front_back_and_break", GuardRules);
        Check("buffered_combo_and_air_attack", ComboAndAir);
        Check("actual_combo_hits_names_guard_counter_and_reset", HitChains);
        Check("all_19_ground_strings_pay_out_one_real_signature", ClubFinishers);
        Check("finisher_whiffs_blocks_cooldown_air_expiry_and_reset", FinisherRules);
        Check("fresh_timed_guard_stagger_projectiles_and_mash_lock", JustGuards);
        Check("rounds_draw_and_stationary_practice_teacher", RoundRules);
        Check("pause_and_seed_determinism", Determinism);
        Check("home_stage_all_abilities_1_3_without_range_or_poison_extension", HomeStage);
        Check("ballistic_launch_arcs_initial_and_medium_hits_finite_range", Trajectories);
        Check("science_poison_seven_ticks_guard_refresh_round_reset", PoisonRules);
        Check("science_bottle_jump_and_movement_dodge", BottleDodge);
        Check("swept_projectile_cannot_tunnel_through_fighter", SweptProjectile);
        Check("practice_live_switch_preserves_session_and_clears_actions", PracticeSwitch);
        Check("practice_teacher_poison_seven_ticks_never_dies_or_moves", PracticePoison);
        Check("five_cpu_levels_fair_stats_and_automatic_seeded_strategies", CpuLevels);
        Check("beginner_cpu_hit_gaps_and_slow_approach", BeginnerCpu);
        Check("cpu_reaction_command_pace_and_corner_counterplay", CpuCounterplay);
        Check("cpu_late_projectile_renews_opening_after_guard_break", DelayedProjectileOpening);
        Check("automatic_personalities_change_plan_and_hard_cpu_uses_club_strengths", CpuStrategies);
        Check("hard_cpu_target_range_matches_finite_trajectory_all_clubs_stages", CpuRanges);
        Check("archery_cpu_retreats_during_cooldown_and_counters_from_bow_range", ArcheryCpu);
        Check("hard_cpu_counters_ranged_spam_and_kiting_across_roster", CpuAntiRanged);
        Check("home_club_first_slot_weak_baseline_and_no_stage_bonus", HomeClub);
        Check("bicycle_charge_distance_startup_whiff_reverse_and_boundary", BicycleTravel);
        Check("bicycle_one_hit_guard_and_stationary_teacher", BicycleContact);
        Check("bicycle_pause_interrupt_ko_and_air_kick", BicycleSafety);
        Check("all_clubs_lethal_signature_and_victory_pose",LeagueFinishers);
        Check("five_unlimited_teacher_lessons_and_21_opponents",LessonsAndLadder);
        Check("training_draw_and_match_progression",TrainingRewards);
        Check("stone_values_level_curve_fusion_and_cap",TourGrowth);
        Check("stone_and_card_v2_save_migration",StoneSaveMigration);
        Check("club_growth_and_existing_level_migration",ClubGrowthProfiles);
        Check("verified_consumable_credit_is_idempotent",StonePurchaseCredit);
        Check("attribute_cards_apply_on_hits_and_resistance_blocks",AttributeCombat);
        Check("legacy_tour_recruitment_and_lap_rewards",TourMigrationAndLaps);
        Check("chapter_unlocks_fixed_stage_and_loss_continue",ChapterAttempts);
        Check("four_tournaments_cpu_levels_and_drop_caps",FourTournaments);
        Check("national_captain_keeps_level_and_gains_twenty_percent_stats",BossStatBonusBonus);
        Check("charm_drop_inventory_multiple_affixes_and_resistance",CharmChecks);
        Check("opening_school_clearable_at_level_1_with_simple_inputs",BeginnerTour);
        LastReport = "{\"passed\":" + (results.Count - failures) + ",\"failed\":" + failures
            + ",\"checks\":[" + string.Join(",", results.ToArray()) + "]}";
        if (failures == 0) Debug.Log("CLUB_CLASH_COMBAT_TESTS " + LastReport);
        else Debug.LogError("CLUB_CLASH_COMBAT_TESTS " + LastReport);
        return failures == 0;
    }

    static void TourGrowth()
    {
        for (int lv=1; lv<99; lv++)
        {
            Assert(ClubTraining.Rating(lv + 1)>ClubTraining.Rating(lv),"Rating must increase");
            int next = ClubTraining.TotalXpForLevel(lv + 1);
            Assert(ClubTraining.Level(next-1)==lv && ClubTraining.Level(next)==lv+1 &&
                next-ClubTraining.TotalXpForLevel(lv)==ClubTraining.Cost(lv) &&
                (lv==1 || ClubTraining.Cost(lv)>ClubTraining.Cost(lv-1)),"Threshold for level "+lv);
        }
        Assert(ClubTraining.Rating(1)==0 && ClubTraining.Rating(99)==999,"Base and maximum ratings");
        for (int i=1; i<=4; i++)
            Assert(ClubStones.Experience((ClubStone)i)==15*(1<<(i-1)), "Stone XP tiers");
        Assert(ClubStones.Experience(ClubStone.Rainbow)==2400 &&
            ClubTraining.Level(ClubTraining.TotalXpForLevel(90)+ClubStones.Experience(ClubStone.Rainbow))==95,
            "Rainbow stones must give major late-game growth");
        Assert(ClubTraining.GuardRecovery(99)<ClubTraining.GuardRecovery(1) &&
            ClubTraining.GuardStaminaScale(99)>ClubTraining.GuardStaminaScale(1),"Guard growth");
        var save = new LeagueSave();
        save.Normalize();
        save.CreditStones(ClubStone.White, 6);
        Assert(save.Fuse("missing",ClubStone.White,1)==0 && save.Fuse("kendo",ClubStone.White,0)==0 &&
            save.StoneCount(ClubStone.White)==6,"Invalid fusion consumes stone");
        Assert(save.Fuse("soccer",ClubStone.White,3)==3 && save.LevelOf("soccer")==2 && save.LevelOf("baseball")==1,
            "Independent character fusion");
        Assert(save.Fuse("soccer",ClubStone.White,2)==2 && save.LevelOf("soccer")==2,"Second level costs more");
        Assert(save.Fuse("soccer",ClubStone.White,1)==1 && save.LevelOf("soccer")==3 && save.Experience("soccer")==90,
            "Excess XP should roll into the next level");
        save.CreditStones(ClubStone.Rainbow, int.MaxValue);
        Assert(save.CreditStones(ClubStone.Rainbow, 1)==0,"Inventory overflow");
        int maxUse = save.FusionLimit("kendo", ClubStone.Rainbow);
        Assert(save.Fuse("kendo",ClubStone.Rainbow,int.MaxValue)==maxUse && save.LevelOf("kendo")==99 &&
            save.StoneCount(ClubStone.Rainbow)==int.MaxValue-maxUse &&
            save.Fuse("kendo",ClubStone.Rainbow,1)==0,"Fusion cap and preserved inventory");
    }

    static void StoneSaveMigration()
    {
        const string legacy = "{\"lesson\":5,\"cleared\":6,\"tickets\":9,\"reserveXp\":251,\"club\":\"archery\",\"training\":[{\"club\":\"archery\",\"xp\":597}]}";
        var save = JsonUtility.FromJson<LeagueSave>(legacy);
        save.Normalize();
        Assert(save.LevelOf("archery")==20 && save.Experience("archery")==ClubTraining.TotalXpForLevel(20,"archery")+27*ClubTraining.Cost(20,"archery")/30 &&
            save.stones!=null && save.StoneCount(ClubStone.Gold)==2 && save.StoneCount(ClubStone.White)==1 && save.StoneCount(ClubStone.Rainbow)==0 &&
            save.reserveXp==0 && save.tickets==9 && save.recruits.Count==2,"Convert v2 level, partial XP, balance and progress");
        save.unlockedCards.Add(AttributeCard.Stun);
        save.unlockedCards.Add(AttributeCard.StunGuard);
        Assert(!save.SetCard("archery",false,AttributeCard.Slow) && !save.SetCard("archery",true,AttributeCard.Stun) &&
            save.SetCard("archery",false,AttributeCard.Stun) && save.SetCard("archery",true,AttributeCard.StunGuard) &&
            save.CardsFor("kendo").attack==AttributeCard.None,"Ownership, slot type and separate character builds");
        string snapshot = JsonUtility.ToJson(save);
        save = JsonUtility.FromJson<LeagueSave>(snapshot);
        save.Normalize();
        Assert(snapshot==JsonUtility.ToJson(save) && save.CardsFor("archery").defense==AttributeCard.StunGuard &&
            save.CardsFor("archery").attack==AttributeCard.Stun,"Save round trip duplicated or lost inventory");
        save.unlockedCards.Clear();
        save.Normalize();
        Assert(save.CardsFor("archery").defense==AttributeCard.None && save.CardsFor("archery").attack==AttributeCard.None,
            "Unowned cards survive normalization");
    }

    static void ClubGrowthProfiles()
    {
        int[] maxExperience={20000,21000,23000,25000};
        var curves=new HashSet<int>();
        foreach (var club in Catalog.Clubs)
        {
            int maximum=ClubTraining.MaxXp(club.Id);
            Assert(Array.IndexOf(maxExperience,maximum)>=0 && ClubTraining.TotalXpForLevel(99,club.Id)==maximum,
                "Missing growth profile "+club.Id);
            curves.Add(maximum);
            for (int level=1;level<99;level++)
            {
                int threshold=ClubTraining.TotalXpForLevel(level+1,club.Id);
                Assert(ClubTraining.Level(threshold-1,club.Id)==level &&
                    ClubTraining.Level(threshold,club.Id)==level+1,"Threshold gap "+club.Id);
                if (club.Id!="home")
                    Assert(ClubTraining.TotalXpForLevel(level+1,"home")<threshold,"Home must level earliest");
            }
            int homeTotal=ClubTraining.AttackRating(99,"home")+ClubTraining.DefenseRating(99,"home")+ClubTraining.HealthRating(99,"home");
            int total=ClubTraining.AttackRating(99,club.Id)+ClubTraining.DefenseRating(99,club.Id)+ClubTraining.HealthRating(99,club.Id);
            if (club.Id!="home") Assert(total>homeTotal,"Home combat growth must be lowest");
        }
        Assert(curves.Count==4 && ClubTraining.MaxXp("home")==20000 && ClubTraining.MaxXp("music")==21000 &&
            ClubTraining.MaxXp("soccer")==23000 && ClubTraining.MaxXp("kendo")==25000,"Four growth rates");
        foreach (var target in new[]{(Club:"home",Stones:9),(Club:"music",Stones:9),(Club:"soccer",Stones:10),(Club:"kendo",Stones:11)})
        {
            var save=new LeagueSave();
            save.Normalize();
            save.CreditStones(ClubStone.Rainbow,target.Stones);
            Assert(save.FusionLimit(target.Club,ClubStone.Rainbow)==target.Stones,"Stone total for "+target.Club);
            save.Fuse(target.Club,ClubStone.Rainbow,target.Stones-1);
            Assert(save.LevelOf(target.Club)<99,"Too few stones reached the cap");
            save.Fuse(target.Club,ClubStone.Rainbow,1);
            Assert(save.LevelOf(target.Club)==99 && save.StoneCount(ClubStone.Rainbow)==0,"Exact stone total reaches Lv.99");
        }
        var boxing=new Battle(new BattleOptions{P1="boxing",LeftLevel=99}).Fighters[0];
        var kendo=new Battle(new BattleOptions{P1="kendo",LeftLevel=99}).Fighters[0];
        var swimming=new Battle(new BattleOptions{P1="swimming",LeftLevel=99}).Fighters[0];
        Assert(boxing.Club.LightMoves[0].Damage>new Battle(new BattleOptions{P1="boxing"}).Fighters[0].Club.LightMoves[0].Damage &&
            kendo.Club.Stats.GuardScale<boxing.Club.Stats.GuardScale && swimming.MaxHp>kendo.MaxHp,"Specialization affects actual combat");

        const int previousXp=11613+120;
        var old=new LeagueSave {growthVersion=1};
        old.training.Add(new ClubProgress {club="home",xp=previousXp});
        old.training.Add(new ClubProgress {club="kendo",xp=17199});
        old.CreditStones(ClubStone.Rainbow,3);
        old.Normalize();
        Assert(old.LevelOf("home")==80 && old.LevelOf("kendo")==99 && old.StoneCount(ClubStone.Rainbow)==3,
            "Migration preserves existing levels and inventory");
        Assert(old.Experience("home")==ClubTraining.TotalXpForLevel(80,"home")+120*ClubTraining.Cost(80,"home")/267,
            "Migration preserves in-level progress");
        string snapshot=JsonUtility.ToJson(old);
        var reloaded=JsonUtility.FromJson<LeagueSave>(snapshot);
        reloaded.Normalize();
        Assert(JsonUtility.ToJson(reloaded)==snapshot,"Growth migration must be idempotent");

        var prior=new LeagueSave {growthVersion=2};
        prior.training.Add(new ClubProgress {club="home",xp=7548+87});
        prior.training.Add(new ClubProgress {club="music",xp=9871});
        prior.training.Add(new ClubProgress {club="soccer",xp=11613});
        prior.training.Add(new ClubProgress {club="kendo",xp=20638});
        prior.CreditStones(ClubStone.Silver,5);
        prior.Normalize();
        Assert(prior.growthVersion==3 && prior.LevelOf("home")==80 && prior.Experience("home")==13504+155 &&
            prior.LevelOf("music")==80 && prior.LevelOf("soccer")==80 && prior.LevelOf("kendo")==99 &&
            prior.StoneCount(ClubStone.Silver)==5,"Version 2 migration retains each club's previous level and stone balance");
        string priorSnapshot=JsonUtility.ToJson(prior);
        var priorReload=JsonUtility.FromJson<LeagueSave>(priorSnapshot);
        priorReload.Normalize();
        Assert(JsonUtility.ToJson(priorReload)==priorSnapshot,"Version 2 migration must be idempotent");
    }

    static void StonePurchaseCredit()
    {
        var save=JsonUtility.FromJson<LeagueSave>("{\"growthVersion\":1,\"stones\":[0,0,0,0,2]}");
        save.Normalize();
        Assert(!save.CreditStonePurchase("invalid",ClubStone.Rainbow,1,out _),"Reject malformed transaction");
        Assert(save.CreditStonePurchase("18446744073709551615",ClubStone.Rainbow,1,out int first) &&
            first==1 && save.StoneCount(ClubStone.Rainbow)==3,"Credit one verified stone");
        save=JsonUtility.FromJson<LeagueSave>(JsonUtility.ToJson(save));
        save.Normalize();
        Assert(save.CreditStonePurchase("18446744073709551615",ClubStone.Rainbow,1,out int repeat) &&
            repeat==0 && save.StoneCount(ClubStone.Rainbow)==3,"Do not re-credit a replayed purchase after reload");
        Assert(save.CreditStonePurchase("0",ClubStone.Rainbow,1,out int localTest) &&
            localTest==1 && save.StoneCount(ClubStone.Rainbow)==4,"StoreKit can verify transaction zero in Xcode");
        Assert(save.CreditStonePurchase("501",ClubStone.Rainbow,10,out int pack) &&
            pack==10 && save.StoneCount(ClubStone.Rainbow)==14 &&
            save.CreditStonePurchase("501",ClubStone.Rainbow,10,out int replayedPack) && replayedPack==0,
            "A verified ten-stone pack must only be delivered once");
        save.CreditStones(ClubStone.Rainbow,int.MaxValue);
        Assert(!save.CreditStonePurchase("123",ClubStone.Rainbow,1,out _) &&
            !save.stonePurchaseTransactions.Contains("123"),"Do not consume an undelivered purchase");
    }

    static void TourMigrationAndLaps()
    {
        const string legacyJson = "{\"lesson\":5,\"cleared\":6,\"tickets\":9,\"club\":\"baseball\",\"captain\":0,\"owned\":[\"gym.1\",\"shorts.1\",\"boxing-w.3\",\"junk.5\"],\"stacks\":[{\"id\":\"gym.3\",\"level\":6,\"extras\":3},{\"id\":\"baseball-w.5\",\"level\":99,\"extras\":1}]}";
        var old = LeagueSave.Migrate(JsonUtility.FromJson<LegacyLeagueSave>(legacyJson));
        string normalized=JsonUtility.ToJson(old);
        old = JsonUtility.FromJson<LeagueSave>(normalized);
        old.Normalize();
        Assert(JsonUtility.ToJson(old)==normalized && old.lap==1 && old.cleared==6 && old.recruits.Count==2 &&
            old.LevelOf("boxing")==13 && old.LevelOf("baseball")==99 && old.tickets==9 && old.captain==0 &&
            old.StoneCount(ClubStone.Gold)==6 && old.StoneCount(ClubStone.Rainbow)==0,"Legacy equipment, progression and character migration");
        Assert(!old.NextLap(),"Early lap restart");
        var rng = new System.Random(100);
        for(int i=6;i<School.Total;i++)
        {
            if (i%3==0) Assert(old.BeginChapter(i/3,"baseball"),"Old save cannot enter chapter");
            Assert(old.Win(i,rng).Count>0,"Legacy chapter win");
        }
        Assert(old.recruits.Count==7 && old.NextLap() && old.lap==2 && old.cleared==0 && old.lesson==5 && old.recruits.Count==7,
            "Ending carry-over");
        int before=old.tickets, stock=StoneStock(old);
        Assert(old.BeginChapter(0,"baseball"),"First chapter on next round");
        var reward=old.Win(0,rng);
        Assert(old.tickets==before+2 && (reward.Color==ClubStone.Bronze || reward.Color==ClubStone.Silver) &&
            reward.Count==3 && StoneStock(old)==stock+3,"Repeat lap rewards");
        Assert(School.CpuLevel(20,2)>School.CpuLevel(20,1) && School.OpponentLevel(20,2)>School.OpponentLevel(20,1) &&
            School.OpponentCards(2,2).attack==AttributeCard.Stun && School.OpponentLevel(20,int.MaxValue)<=99,"Lap challenge");
    }
    static void ChapterAttempts()
    {
        var save = JsonUtility.FromJson<LeagueSave>("{\"lesson\":5,\"cleared\":2,\"club\":\"soccer\",\"stones\":[7,0,0,0,0]}");
        save.Normalize();
        Assert(save.chapterSchool==0 && save.chapterNext==2 && save.chapterClub=="soccer" &&
            save.cleared==0 && save.IsUnlocked("soccer") && !save.IsUnlocked("baseball") &&
            save.StoneCount(ClubStone.White)==7,"Migrate unfinished school with unlocked opponents and reward stock");
        string migrated = JsonUtility.ToJson(save);
        save.Normalize();
        Assert(migrated==JsonUtility.ToJson(save),"Chapter migration is not idempotent");

        var rng = new System.Random(74);
        save = new LeagueSave { lesson=5 };
        save.Normalize();
        Assert(save.unlockedClubs.Count==1 && !save.BeginChapter(1,"home") && !save.BeginChapter(0,"soccer") &&
            save.BeginChapter(0,"home"),"First chapter must start with Home Club");
        Assert(save.Win(0,rng).Count==2 && save.Win(0,rng).Count==0 && save.ChapterMatch==1,"Win credit exactly once");
        Assert(save.Win(1,rng).Count==2 && save.IsUnlocked("soccer") && save.chapterClub=="home","Opponent unlock or selected fighter changed");
        Assert(save.Lose(2) && !save.CanFight(2) && !save.ContinueChapter(2,false) && !save.ContinueChapter(1,true),
            "Continue requires reward and the correct failed battle");
        Assert(save.ContinueChapter(2,true) && save.CanFight(2) && !save.ContinueChapter(2,true),"Continue must restore only the current match once");
        Assert(save.Lose(2) && save.BeginChapter(0,"soccer") && save.ChapterMatch==0 &&
            save.IsUnlocked("soccer") && StoneStock(save)==4,"Replay preserves rewards and restarts at match one");
        save.CreditStones(ClubStone.White,3);
        save.Fuse("soccer",ClubStone.White,3);
        for (int i=0;i<3;i++) save.Win(i,rng);
        Assert(save.cleared==3 && save.IsUnlocked("baseball") && save.BeginChapter(1,"soccer") &&
            save.LevelOf("soccer")==2 && save.ChapterMatch==3,"Clear, choose fighter again, retain level");
        Assert(School.Tour[3].Stage==StageId.Classroom && School.Tour[3].ChapterName=="茶道部の章" &&
            School.Tour[0].Stage==StageId.Ground && School.Tour[2].Stage==StageId.Ground,"Chapter backdrop selection");
        foreach (var school in School.Tour)
        for (int slot=0;slot<School.StudentsPerSchool;slot++)
        {
            var original=Catalog.Get(school.Team[slot]);
            var enemy=school.Enemy(slot);
            Assert(enemy.Id==original.Id && enemy!=original && enemy.HomeStage==school.Stage &&
                new Fighter(enemy,1,school.Stage).HomeAdvantage,"Every chapter opponent benefits from the fixed arena");
        }
    }
    static int StoneStock(LeagueSave save)
    {
        int count=0;
        foreach (int stones in save.stones) count+=stones;
        return count;
    }

    static void FourTournaments()
    {
        var save=new LeagueSave{lesson=5};
        save.Normalize();
        var dice=new System.Random(417);
        var highest=new[] {ClubStone.Bronze,ClubStone.Silver,ClubStone.Silver,ClubStone.Gold};
        for (int lap=1;lap<=4;lap++)
        {
            Assert(save.lap==lap,"Tournament order");
            int previous=0;
            for (int match=0;match<School.Total;match++)
            {
                if (match%3==0) Assert(save.BeginChapter(match/3,"home"),"Tournament chapter start");
                int level=School.OpponentLevel(match,lap);
                Assert(level>=previous && (lap==1?(match<3?School.Profile(match,lap).Judgment==1:School.Profile(match,lap).Judgment>1):
                    level>School.OpponentLevel(match,lap-1) && School.CpuLevel(match,lap)>=School.CpuLevel(match,lap-1)),
                    "Difficulty should grow by opponent and tier");
                var cpu=School.Profile(match,lap);
                Assert(cpu.Judgment>=1 && cpu.Judgment<=10 && cpu.Attack>=1 && cpu.Attack<=30 && cpu.Control>=1 && cpu.Control<=30,"CPU ranks outside tuning range");
                if(lap==4) Assert(cpu.Equals(School.Profile(match,3)),"National CPU must match regional CPU");
                if(match%3==2 && !(lap==1 && match==2))
                {
                    var member=School.Profile(match-1,lap);
                    Assert(cpu.Attack>member.Attack && cpu.Control>member.Control && cpu.Judgment>member.Judgment && School.HasBossBonus(match,lap),"Captain must step up from the second member");
                }
                previous=level;
                var drop=save.Win(match,dice);
                Assert(ClubStones.Valid(drop.Color) && drop.Color<=highest[lap-1] &&
                    (match%3!=2 || drop.Charm!=null),"Tiered stone rewards and captain charms");
                if (match==School.Total-1 && lap==4) Assert(drop.Color==ClubStone.Gold,"National final gold");
            }
            Assert(save.cleared==School.Total && save.NextLap()==(lap<4),"Exactly four tournament rounds");
        }
        Assert(save.lap==4 && save.ChapterOpen(6) && save.IsUnlocked("basketball"),"National replay and unlocked characters");
        var legacy=JsonUtility.FromJson<LeagueSave>("{\"lesson\":5,\"lap\":7,\"cleared\":3,\"stones\":[1,3,4,5,6]}");
        legacy.Normalize();
        string normalized=JsonUtility.ToJson(legacy);
        legacy.Normalize();
        Assert(legacy.lap==4 && legacy.cleared==School.Total && legacy.StoneCount(ClubStone.Rainbow)==6 &&
            normalized==JsonUtility.ToJson(legacy),"Advanced legacy saves keep items and national completion");
    }

    static void BossStatBonusBonus()
    {
        for (int i=14;i<School.Total;i++)
            Assert(School.OpponentLevel(i,4)>=80 && School.OpponentLevel(i,4)<=90,"Late national level must be 80–90");
        Assert(School.OpponentLevel(School.Total-1,4)==90,"National final base level");
        for (int lap=1;lap<=4;lap++)
            for (int match=0;match<School.Total;match++)
                Assert(School.HasBossBonus(match,lap)==(match%3==2 && (lap>1 || match>=3)),"Captain boost scope");
        var options=new BattleOptions { LeagueMatch=true,Boss=true,RightCaptain=true,RightLevel=90,
            P2Definition=School.Tour[6].Enemy(2),Stage=School.Tour[6].Stage };
        var baseline=new Battle(options).Fighters[1];
        options.BossStatBonus=true;
        var battle=new Battle(options);
        var boss=battle.Fighters[1];
        Assert(boss.Level==90 && boss.BodySize==1.2f,"Level and body scale are separate");
        Near(boss.MaxHp,baseline.MaxHp*1.2f,"Championship HP");
        Near(boss.MaxStamina,baseline.MaxStamina*1.2f,"Championship guard capacity");
        Near(boss.Club.StrongMove.Damage,baseline.Club.StrongMove.Damage*1.2f,"Championship attack");
        Near(boss.Club.Stats.Speed,baseline.Club.Stats.Speed*1.2f,"Championship speed");
        Near(boss.Club.Stats.GuardCost,baseline.Club.Stats.GuardCost/1.2f,"Championship guard efficiency");
        battle.Restart();
        Near(battle.Fighters[1].MaxHp,boss.MaxHp,"Restart must not compound championship bonus");
        options.LeagueMatch=false;
        var versus=new Battle(options).Fighters[1];
        Near(versus.MaxHp,baseline.MaxHp,"Championship bonus must not escape into versus");
    }

    static void CharmChecks()
    {
        var save=new LeagueSave{lesson=5,lap=4,cleared=School.Total};
        save.Normalize();
        save.BeginChapter(6,"home");
        var rng=new System.Random(4);
        TrainingCharm charm=null;
        for(int i=18;i<School.Total;i++)charm=save.Win(i,rng).Charm;
        Assert(charm!=null && charm.roll.first.Valid && charm.roll.second.Valid && charm.roll.third.Valid &&
            charm.roll.first.skill!=charm.roll.second.skill && charm.roll.second.skill!=charm.roll.third.skill &&
            !save.SetCharm("home",999999) && save.SetCharm("home",charm.id),"Loot affixes, unique skills, and valid ownership");
        string snapshot=JsonUtility.ToJson(save);
        save=JsonUtility.FromJson<LeagueSave>(snapshot);
        save.Normalize();
        Assert(snapshot==JsonUtility.ToJson(save) && save.CardsFor("home").charm.Summary==charm.roll.Summary,
            "Rolled stats and selection must survive reload");
        for (int i=0;i<100;i++)
        {
            var roll=TrainingCharms.Roll(rng,4,true);
            Assert(roll.first.points>=5 && roll.first.points<=10 && roll.second.points<=10 && roll.third.points<=10,
                "Affix bounds");
        }
        var attack=new CharmRoll { first=new CharmAffix{skill=CharmSkill.Shock,points=10},
            second=new CharmAffix{skill=CharmSkill.Stun,points=10},third=new CharmAffix{skill=CharmSkill.Burn,points=10} };
        var defense=new CharmRoll { first=new CharmAffix{skill=CharmSkill.ShockResist,points=10},
            second=new CharmAffix{skill=CharmSkill.StunResist,points=10},third=new CharmAffix{skill=CharmSkill.BurnResist,points=10} };
        var unguarded=CardMatch(AttributeCard.None,AttributeCard.None,1,attack);
        var guarded=CardMatch(AttributeCard.None,AttributeCard.None,1,attack,defense);
        Assert(StrikeCard(unguarded,"charm") && StrikeCard(guarded,"resist") && unguarded.Fighters[1].ShockRemaining>1 &&
            guarded.Fighters[1].ShockRemaining==0 && guarded.Fighters[1].Hp<guarded.Fighters[1].MaxHp &&
            unguarded.Fighters[1].Hitstun>guarded.Fighters[1].Hitstun+.2f,"Multiple actual modifiers and matched resistance");
        float burnDamage=0;
        for (int i=0;i<150;i++)
        {
            unguarded.Update(1f/60,InputFrame.Empty);
            foreach(var e in unguarded.Events) if(e.Type=="ember") burnDamage+=e.Damage;
        }
        Near(burnDamage,8,"Burn affix damage");
        var fire=new CharmRoll { first=new CharmAffix{skill=CharmSkill.Fire,points=10} };
        var standard=CardMatch(AttributeCard.None,AttributeCard.None,1);
        var elemental=CardMatch(AttributeCard.None,AttributeCard.None,1,fire);
        Assert(StrikeCard(standard,"hit") && StrikeCard(elemental,"charm"),"Fire affix strong hit");
        float standardDamage=standard.Fighters[1].MaxHp-standard.Fighters[1].Hp;
        Near(elemental.Fighters[1].MaxHp-elemental.Fighters[1].Hp,standardDamage*1.12f,"Fire attribute damage bonus");
        var repaired=new CharmRoll { first=new CharmAffix{skill=CharmSkill.Stun,points=99},
            second=new CharmAffix{skill=CharmSkill.Stun,points=5} }.Normalize();
        Assert(repaired.Get(CharmSkill.Stun)==10 && !repaired.second.Valid,"Bad save cap and duplicate affixes");
    }

    static void BeginnerTour()
    {
        for(int match=0;match<School.StudentsPerSchool;match++)
        {
            var school=School.Tour[match/3];
            var battle=new Battle(new BattleOptions{LeagueMatch=true,IntroTour=true,StoryCpu=School.Profile(match,1),P1="home",P2Definition=school.Enemy(match%3),
                RightLevel=School.OpponentLevel(match),Boss=match%3==2,RightCaptain=match%3==2,
                Stage=school.Stage,Difficulty=(CpuDifficulty)School.CpuLevel(match),Seed=(uint)(971+match)});
            for(int i=0;i<4500 && battle.Phase!=BattlePhase.MatchOver;i++)
            {
                var f=battle.Fighters[0];float dx=battle.Fighters[1].X-f.X;
                bool near=Math.Abs(dx)<110;
                battle.Update(1f/60,new InputFrame{Right=dx>72,Left=dx<-72,A=near && i%10==0,B=near && f.FinisherReady});
            }
            Assert(battle.Winner==0,"Starter with walk and light attacks could not clear match "+match);
        }
    }

    static void LeagueFinishers()
    {
        var poses=new HashSet<string>();
        foreach(var club in Catalog.Clubs)
        {
            var b=new Battle(new BattleOptions {P1=club.Id,LeagueMatch=true,Lesson=4});
            b.Fighters[0].X=808;
            for(int frame=0;frame<350 && !b.Fighters[0].FinisherReady;frame++)
                b.Update(1f/120,new InputFrame{A=frame%16==0});
            Assert(b.Fighters[0].FinisherReady,club.Id+" could not confirm three hits");
            b.Fighters[1].Hp=1;
            for(int frame=0;frame<680 && b.Phase==BattlePhase.Fight;frame++)
                b.Update(1f/120,new InputFrame{B=true});
            Assert(b.SignatureKO && b.Phase==BattlePhase.MatchOver && b.RoundWinner==0,club.Id+" signature did not receive a lethal finish");
            Assert(poses.Add(ClubFinale.For(club.Id).Pose),"Repeated victory pose");
            b.Restart();Assert(!b.SignatureKO,"KO marker survived restart");
        }
    }

    static void LessonsAndLadder()
    {
        var save=new LeagueSave();
        for(int step=0;step<5;step++)
        {
            var b=new Battle(new BattleOptions{P1="home",LeagueMatch=true,Lesson=step});
            for(int sec=0;sec<68;sec++)b.Update(1,InputFrame.Empty);
            Assert(b.Time==60 && b.Phase==BattlePhase.Fight && b.Fighters[1].X==870 && b.Fighters[1].ClubId=="teacher","Teacher or clock moved");
            for(int i=0;i<1400 && b.Phase==BattlePhase.Fight;i++)
                b.Update(1f/120,new InputFrame{Right=step==0,Guard=step==1,A=step==2 && i%20==0,B=step>=3 && i%30==0});
            Assert(b.Phase==BattlePhase.MatchOver && b.Winner==0,"Lesson "+step+" cannot be completed");
            Assert(!b.SignatureKO && b.Fighters[1].X==870 && (step<4 || b.Fighters[1].Hp==0),"Ordinary lesson finish");
            Assert(save.CompleteLesson(step) && !save.CompleteLesson(step),"Repeated lesson reward");
        }
        Assert(save.tickets==1 && save.StoneCount(ClubStone.White)==2,"Graduation rewards");
        var rng = new System.Random(74);
        for(int m=0;m<School.Total;m++)
        {
            if (m%3==0) Assert(save.BeginChapter(m/3,"home"),"Next school must open after the previous captain");
            Assert(save.Win(m+1,rng).Count==0,"Skipped an opponent");
            var reward=save.Win(m,rng);
            Assert(reward.Count==(m%3==2?3:2) && save.cleared==(m+1)/3*3 && save.LevelOf(save.club)==1 && save.IsUnlocked(School.Tour[m/3].Team[m%3]),"Invalid school reward");
            if (m%3==2) Assert(save.unlockedCards.Contains(School.CardDrop(m)),"Captain card missing");
            int enemy=School.OpponentLevel(m);
            var b=new Battle(new BattleOptions{P2=School.Tour[m/3].Team[m%3],LeagueMatch=true,Boss=m%3==2,RightLevel=enemy,Difficulty=(CpuDifficulty)School.CpuLevel(m)});
            Assert((int)b.Difficulty==School.CpuLevel(m) && b.Fighters[1].BodySize==(m%3==2?1.2f:1f),"Incorrect opponent");
            b.Update(3.1f,InputFrame.Empty);b.Update(.05f,InputFrame.Empty);
        }
        Assert(save.unlockedClubs.Count==Catalog.Clubs.Count,"The tour must unlock all nineteen clubs");
        Assert(save.BeginChapter(0,"baseball") && save.Win(0,rng).Count>0 && save.cleared==School.Total && save.unlockedCards.Count==6,"Replay must preserve champion progress");
        Assert((int)new Battle(new BattleOptions{Difficulty=(CpuDifficulty)7}).Difficulty==5,"Boss AI escaped into versus");
    }

    static void TrainingRewards()
    {
        var save=new LeagueSave();
        save.Normalize();
        var rng=new System.Random(1709);
        Assert(save.LevelOf("kendo")==1 && save.StoneCount(ClubStone.White)==0 &&
            save.Win(0,rng).Count==0 && save.Pull(rng)==ClubStone.None,"New game baseline");
        var colors=new HashSet<ClubStone>();
        save.tickets=2000;
        for(int i=0;i<2000;i++)
        {
            var color=save.Pull(rng);
            Assert(ClubStones.Valid(color),"Draw must credit a stone");
            colors.Add(color);
        }
        int count=0;
        foreach(int stones in save.stones)count+=stones;
        Assert(count==2000 && colors.Count==5 && save.tickets==0 && save.LevelOf("kendo")==1,"Draw odds or ticket transaction");
        Assert(ClubStones.DrawTier(98)==ClubStone.Gold && ClubStones.DrawTier(99)==ClubStone.Rainbow,"Top tier probability");
        var ordinary=new Battle(new BattleOptions{P2="basketball"});
        var options=new BattleOptions{P2="basketball",RightLevel=99};
        var trained=new Battle(options);
        options.RightLevel=1;
        trained.Restart();
        var a=ordinary.Fighters[1];var b=trained.Fighters[1];
        Assert(b.Level==99 && b.Hp>a.Hp && b.Club.StrongMove.Damage>a.Club.StrongMove.Damage &&
            b.Club.StrongMove.Damage<a.Club.StrongMove.Damage*1.6f,"Level snapshot, HP and attack");
        var lesson = new Battle(new BattleOptions{LeftLevel=99, RightLevel=99, LeagueMatch=true, Lesson=4});
        Assert(lesson.Fighters[0].Level==1 && lesson.Fighters[1].Level==1,"Training modified tutorial");
        var reduced=JsonUtility.FromJson<LeagueSave>("{\"lesson\":3,\"tickets\":7,\"reserveXp\":-1,\"training\":[{\"club\":\"bad\"},{\"club\":\"kendo\",\"xp\":-2},{\"club\":\"kendo\",\"xp\":600}]}");
        reduced.Normalize();string first=JsonUtility.ToJson(reduced);
        reduced=JsonUtility.FromJson<LeagueSave>(first);reduced.Normalize();
        Assert(first==JsonUtility.ToJson(reduced) && reduced.tickets==7 && reduced.lesson==3 &&
            reduced.StoneCount(ClubStone.White)==0 && reduced.training.Count==1 && reduced.LevelOf("kendo")==21,"Save repair was not idempotent");
    }

    static void Check(string name, Action test)
    {
        try { test(); results.Add("{\"name\":\"" + name + "\",\"passed\":true}"); }
        catch (Exception e)
        {
            failures++;
            results.Add("{\"name\":\"" + name + "\",\"passed\":false,\"error\":\""
                + e.Message.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\"}");
        }
    }

    static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
    static Battle Ready(string p1 = "boxing", string p2 = "soccer", BattleMode mode = BattleMode.Local,
        StageId stage = StageId.Classroom)
    {
        var battle = new Battle(new BattleOptions { P1 = p1, P2 = p2, Mode = mode, Seed = 42, Stage = stage });
        Advance(battle, 3.05f);
        Assert(battle.Phase == BattlePhase.Fight, "Countdown did not finish");
        return battle;
    }

    static void Advance(Battle b, float duration, InputFrame a = default(InputFrame), InputFrame c = default(InputFrame))
    {
        for (float elapsed = 0; elapsed < duration - .00001f;)
        {
            float dt = Math.Min(1f / 120, duration - elapsed); b.Update(dt, a, c); elapsed += dt;
        }
    }

    static void CatalogBalance()
    {
        Assert(Catalog.Clubs.Count == 19, "Expected 19 clubs");
        foreach (var club in Catalog.Clubs)
        {
            Assert(club.PowerRating >= 1 && club.PowerRating <= 10 && club.SpeedRating >= 1 && club.SpeedRating <= 10
                && club.GuardRating >= 1 && club.GuardRating <= 10, club.Id + " rating is outside 1..10");
            Assert(Math.Abs(club.Stats.Speed - (100 + club.SpeedRating * 32)) < .001f, "Speed rating is not reflected in gameplay");
            if (club.StrongMove.Projectile != null)
                Assert(club.StrongMove.Cooldown >= 1.65f && club.StrongMove.Startup >= .34f, club.Id + " fires too quickly");
            foreach (var other in Catalog.Clubs)
                if (club.LightMoves[0].Reach < other.LightMoves[0].Reach)
                    Assert(club.LightMoves[0].Total < other.LightMoves[0].Total
                        && club.LightMoves[0].Startup < other.LightMoves[0].Startup,
                        club.Id + " should act faster than longer reach " + other.Id);
        }
        Assert(Catalog.Get("boxing").Stats.Speed > Catalog.Get("soccer").Stats.Speed, "Boxer movement must be faster");
        Assert(Catalog.Get("kendo").Stats.GuardScale < Catalog.Get("boxing").Stats.GuardScale, "Item guard must resist more damage");
        var original = Catalog.Get("soccer");
        var loadout = original.Copy();
        loadout.Stats.Speed += 17;
        loadout.LightMoves[0].Damage += 3;
        loadout.StrongMove.Damage += 7;
        loadout.StrongMove.Projectile.Speed += 111;
        var battle = new Battle(new BattleOptions { P1 = "soccer", P2 = "soccer", P1Definition = loadout, Stage = StageId.Classroom });
        Assert(battle.Fighters[0].Club.StrongMove.Damage == original.StrongMove.Damage + 7
            && battle.Fighters[0].Club.StrongMove.Projectile.Speed == original.StrongMove.Projectile.Speed + 111
            && battle.Fighters[0].Club.Stats.Speed == original.Stats.Speed + 17,
            "Per-match loadout override was not applied to player one");
        Assert(battle.Fighters[1].Club.StrongMove.Damage == original.StrongMove.Damage
            && battle.Fighters[1].Club.StrongMove.Projectile.Speed == original.StrongMove.Projectile.Speed
            && battle.Fighters[1].Club.LightMoves[0].Damage == original.LightMoves[0].Damage,
            "Player one loadout leaked to the other fighter");
        float expected = battle.Fighters[0].Club.StrongMove.Damage;
        loadout.StrongMove.Damage += 99;
        Assert(battle.Fighters[0].Club.StrongMove.Damage == expected, "Input definition mutated an active fighter");
        battle.Fighters[0].Club.StrongMove.Projectile.Speed += 999;
        battle.Fighters[0].Club.LightMoves[0].Damage += 999;
        Assert(Catalog.Get("soccer").StrongMove.Projectile.Speed == 620
            && battle.Fighters[1].Club.StrongMove.Projectile.Speed == 620
            && battle.Fighters[1].Club.LightMoves[0].Damage == original.LightMoves[0].Damage,
            "Fighter changes mutated the shared catalog or opponent");
        battle.Restart();
        Assert(battle.Fighters[0].Club.StrongMove.Damage == expected
            && battle.Fighters[0].Club.StrongMove.Projectile.Speed == original.StrongMove.Projectile.Speed + 111,
            "Restart did not restore the isolated loadout snapshot");
        Assert(Catalog.Get("science").Stats.Speed < Catalog.Get("golf").Stats.Speed,
            "Science must be the slowest walking club");
        Assert(Catalog.Get("volleyball").LightMoves[0].Kind == "ball" && Catalog.Get("handball").LightMoves[0].Kind == "ball"
            && Catalog.Get("science").LightMoves[0].Kind == "flask", "Club light attacks must use their requested equipment");
    }

    static void BoxingApproach()
    {
        var b = Ready(); int shots = 0; float duration = 0;
        bool wasB = false;
        while (duration < 4 && b.Fighters[1].X - b.Fighters[0].X > 105)
        {
            bool fire = !wasB && b.Fighters[1].BCooldown <= 0 && b.Fighters[1].Attack == null;
            b.Update(1f / 120, new InputFrame { Right = true }, new InputFrame { B = fire });
            foreach (var e in b.Events) if (e.Type == "projectile") shots++;
            wasB = fire; duration += 1f / 120;
        }
        Assert(b.Fighters[1].X - b.Fighters[0].X <= 105, "Boxer failed to close the initial 520-pixel gap");
        Assert(shots >= 1 && shots <= 2, "Boxer needed " + shots + " soccer shots before closing");
        Assert(b.Fighters[0].Hp > 0, "Boxer was defeated before entering melee range");
        Debug.Log("BOXER_APPROACH seconds=" + duration.ToString("F3") + " shots=" + shots + " hp=" + b.Fighters[0].Hp);
    }

    static void CooldownActions()
    {
        var b = Ready("soccer", "boxing");
        b.Update(1f / 120, new InputFrame { B = true }); Advance(b, 1.02f);
        var f = b.Fighters[0];
        Assert(f.Attack == null && f.BCooldown > .5f, "Cooldown should outlast attack recovery");
        float x = f.X; Advance(b, .15f, new InputFrame { Right = true });
        Assert(f.X > x + 15, "Remaining B cooldown blocked movement");
        b.Update(1f / 120, new InputFrame { Guard = true });
        Assert(f.Guard, "Remaining B cooldown blocked guard");
        b.Update(1f / 120, new InputFrame { A = true });
        Assert(f.Attack != null && f.Attack.Button == "a", "Remaining B cooldown blocked light attack");
        Advance(b, .4f); b.Update(1f / 120, new InputFrame { B = true });
        Assert(f.Attack == null, "Strong move restarted before cooldown ended");
        Advance(b, .6f); b.Update(1f / 120, new InputFrame { B = true });
        Assert(f.Attack != null && f.Attack.Button == "b", "Strong move did not become available after cooldown");
    }

    static void MeleeGeometry()
    {
        var b = Ready(); b.Fighters[0].X = 400; b.Fighters[1].X = 470;
        float damage = Catalog.Get("boxing").LightMoves[0].Damage;
        Advance(b, .6f, new InputFrame { A = true });
        Assert(b.Fighters[1].Hp == 120 - damage, "Held light attack should deal exactly one hit");
        b = Ready(); b.Fighters[0].X = 400; b.Fighters[1].X = 560;
        Advance(b, .4f, new InputFrame { A = true });
        Assert(b.Fighters[1].Hp == 120, "Boxing jab hit outside its reach");
        b = Ready("kendo", "boxing"); b.Fighters[0].X = 400; b.Fighters[1].X = 560;
        Advance(b, .5f, new InputFrame { A = true });
        Assert(b.Fighters[1].Hp < 120, "Long kendo strike should reach the same distance");
        b = Ready("boxing", "boxing"); b.Fighters[0].X = 400; b.Fighters[1].X = 470;
        b.Fighters[0].Hp = b.Fighters[1].Hp = damage;
        Advance(b, .2f, new InputFrame { A = true }, new InputFrame { A = true });
        Assert(b.Fighters[0].Hp == 0 && b.Fighters[1].Hp == 0 && b.RoundWinner == -1,
            "Equal-frame attacks should trade and permit a double-KO draw");
    }

    static float GuardedDamage(string defender, bool backwards)
    {
        var b = Ready("boxing", defender); b.Fighters[0].X = 400; b.Fighters[1].X = 480;
        b.Fighters[1].Facing = backwards ? 1 : -1;
        Advance(b, .14f, new InputFrame { A = true }, new InputFrame { Guard = true });
        return 120 - b.Fighters[1].Hp;
    }

    static void TrainingTraits()
    {
        CheckClubRangeAndBurn();
        var talents=new HashSet<ClubTrait>();
        foreach(var club in Catalog.Clubs)
        {
            var begin=new Battle(new BattleOptions{P1=club.Id,LeftLevel=ClubTraining.AbilityLevel-1});
            var trained=new Battle(new BattleOptions{P1=club.Id,LeftLevel=ClubTraining.AbilityLevel});
            var ability=trained.Fighters[0].Ability;
            Assert(begin.Fighters[0].Ability==null && ability!=null && talents.Add(ability.Trait) &&
                !string.IsNullOrEmpty(ability.Description),"Unique ability and unlock "+club.Id);
        }
        Assert(talents.Count==19 && !talents.Contains(ClubTrait.None),"Nineteen club-specific abilities");
        var baseMatch=new Battle(new BattleOptions{P1="baseball"});
        var wide=new Battle(new BattleOptions{P1="baseball",LeftLevel=20});
        var normal=baseMatch.Fighters[0].Club.StrongMove;var improved=wide.Fighters[0].Club.StrongMove;
        Assert(Math.Abs(improved.Reach-normal.Reach*1.3f)<.01f,"Impact range");
        Assert(Math.Abs(improved.Projectile.Range-normal.Projectile.Range*1.3f)<.01f,"Ball range");
        foreach(int level in new[]{19,20,50})
        {
            var b=new Battle(new BattleOptions{Mode=BattleMode.Local,P1="kendo",LeftLevel=level});
            Advance(b,4);b.Fighters[0].X=400;b.Fighters[1].X=476;b.Fighters[1].Hp=5000;
            b.Update(1f/60,new InputFrame{B=true});
            bool effect=false;
            for(int i=0;i<75;i++)
            {
                b.Update(1f/60,InputFrame.Empty);
                foreach(var e in b.Events)if(e.Type=="clubtrait")
                {Assert(e.MoveName=="雷鳴" && e.Kind=="kendo","Wrong club ability event");effect=true;}
            }
            Assert(effect==(level>=20),"Contact feedback at level "+level);
            if(effect)Assert(b.Fighters[1].TraitCooldown>0,"Proc cooldown");
            b.Fighters[1].Reset();Assert(b.Fighters[1].TraitCooldown==0,"Reset");
        }
    }

    static Battle TrainedMatch(string club,int level,float gap,int targetLevel=99)
    {
        var battle=new Battle(new BattleOptions{Mode=BattleMode.Local,P1=club,P2="boxing",Stage=StageId.Classroom,
            LeftLevel=level,RightLevel=targetLevel});
        Advance(battle,4);battle.Fighters[0].X=110;battle.Fighters[1].X=110+gap;
        return battle;
    }

    static void CheckClubRangeAndBurn()
    {
        bool extended=false;
        for(int gap=640;gap<1120 && !extended;gap+=14)
        {
            var standard=TrainedMatch("baseball",19,gap);var trained=TrainedMatch("baseball",20,gap);
            Advance(standard,2.2f,new InputFrame{B=true});Advance(trained,2.2f,new InputFrame{B=true});
            extended=standard.Fighters[1].Hp==standard.Fighters[1].MaxHp && trained.Fighters[1].Hp<trained.Fighters[1].MaxHp;
        }
        Assert(extended,"A trained hit must connect beyond the ordinary playable range");
        foreach(bool guard in new[]{false,true})
        {
            var battle=TrainedMatch("archery",20,250,1);int burns=0;float damage=0;
            for(int tick=0;tick<260;tick++)
            {
                battle.Update(1f/60,new InputFrame{B=tick==30},new InputFrame{Guard=guard});
                foreach(var evt in battle.Events)if(evt.Type=="ember"){burns++;damage+=evt.Damage;}
            }
            Assert(burns==(guard?0:2) && damage==(guard?0:8),"Fire arrow duration, damage, guard");
        }
    }

    static void AttributeCombat()
    {
        var normal = CardMatch(AttributeCard.None, AttributeCard.None, 1);
        var stunned = CardMatch(AttributeCard.Stun, AttributeCard.None, 1);
        var resisted = CardMatch(AttributeCard.Stun, AttributeCard.StunGuard, 1);
        var outleveled = CardMatch(AttributeCard.Stun, AttributeCard.None, 31);
        var wrongGuard = CardMatch(AttributeCard.Stun, AttributeCard.BurnGuard, 1);
        Assert(StrikeCard(normal, "hit") && StrikeCard(stunned, "attackcard") &&
            StrikeCard(resisted, "resist") && StrikeCard(outleveled, "resist") && StrikeCard(wrongGuard, "attackcard"),
            "Proc, resistance-card matchup and natural resistance");
        Assert(stunned.Fighters[1].Hitstun > normal.Fighters[1].Hitstun+.25f &&
            Math.Abs(resisted.Fighters[1].Hitstun-normal.Fighters[1].Hitstun)<.01f &&
            resisted.Fighters[1].Hp<resisted.Fighters[1].MaxHp,"Resistance only prevents added stun and not ordinary damage");
        var slowed = CardMatch(AttributeCard.Slow, AttributeCard.None, 1);
        var slowGuard = CardMatch(AttributeCard.Slow, AttributeCard.SlowGuard, 1);
        Assert(StrikeCard(slowed,"attackcard") && StrikeCard(slowGuard,"resist"),"Slow proc and counter");
        Assert(slowed.Fighters[1].CardSlowRemaining>1f && slowGuard.Fighters[1].CardSlowRemaining==0,"Slow must have a timed effect");
        slowed.Restart();
        Assert(slowed.Fighters[0].Cards.attack==AttributeCard.Slow && slowed.Fighters[1].CardSlowRemaining==0,"Restart retained a status");
        Assert(!StrikeCard(CardMatch(AttributeCard.Stun, AttributeCard.None, 1),"attackcard",true),"Guarded strong procced a card");

        var attacker=Catalog.Get("archery").Copy();
        var defender=Catalog.Get("boxing").Copy();
        defender.GuardRating=attacker.PowerRating;
        var burnGuard=new Battle(new BattleOptions { P1Definition=attacker, P2Definition=defender,
            Mode=BattleMode.Local, Stage=StageId.Classroom, LeftLevel=20, RightLevel=20,
            RightCards=new CardLoadout { defense=AttributeCard.BurnGuard } });
        Advance(burnGuard,4);
        burnGuard.Fighters[0].X=400;
        burnGuard.Fighters[1].X=650;
        Assert(StrikeCard(burnGuard,"resist"),"Burn resistance does not block an otherwise effective fire arrow");
        Advance(burnGuard,2.3f);
        Assert(burnGuard.Fighters[1].Hp<burnGuard.Fighters[1].MaxHp,"Burn resistance incorrectly blocked the projectile");

        var plain = new Battle(new BattleOptions { P1="baseball" });
        var extended = new Battle(new BattleOptions { P1="baseball", LeftCards=new CardLoadout { attack=AttributeCard.Wide } });
        var both = new Battle(new BattleOptions { P1="baseball", LeftLevel=20, LeftCards=new CardLoadout { attack=AttributeCard.Wide } });
        float radius=plain.Fighters[0].Club.StrongMove.Projectile.Radius;
        Assert(Math.Abs(extended.Fighters[0].Club.StrongMove.Projectile.Radius-radius*1.2f)<.01f &&
            Math.Abs(both.Fighters[0].Club.StrongMove.Projectile.Radius-radius*1.5f)<.01f,"Range card and talent stacking");
    }

    static Battle CardMatch(AttributeCard attack, AttributeCard guard, int opponentLevel, CharmRoll offense=default, CharmRoll defense=default)
    {
        var left=Catalog.Get("kendo").Copy();
        var right=Catalog.Get("kendo").Copy();
        right.GuardRating=left.PowerRating;
        var game = new Battle(new BattleOptions { P1Definition=left, P2Definition=right, Mode=BattleMode.Local,
            Stage=StageId.Classroom, LeftCards=new CardLoadout { attack=attack,charm=offense },
            RightCards=new CardLoadout { defense=guard,charm=defense }, RightLevel=opponentLevel });
        Advance(game,4);
        game.Fighters[0].X=400;
        game.Fighters[1].X=480;
        return game;
    }

    static bool StrikeCard(Battle game,string wanted,bool guard=false)
    {
        for(int i=0;i<85;i++)
        {
            game.Update(1f/60,new InputFrame{B=i==0},new InputFrame{Guard=guard});
            foreach(var e in game.Events)if(e.Type==wanted)return true;
        }
        return false;
    }

    static void GuardRules()
    {
        float itemDamage = GuardedDamage("kendo", false), bodyDamage = GuardedDamage("boxing", false);
        Assert(itemDamage < bodyDamage, "Kendo item guard should take less chip damage than boxing guard");
        Assert(GuardedDamage("kendo", true) == Catalog.Get("boxing").LightMoves[0].Damage, "Guard blocked a strike from behind");
        var b = Ready("boxing", "soccer"); b.Fighters[0].X = 400; b.Fighters[1].X = 475; b.Fighters[1].Stamina = 1;
        Advance(b, .14f, new InputFrame { A = true }, new InputFrame { Guard = true });
        Assert(b.Fighters[1].GuardBroken > 0 && !b.Fighters[1].Guard, "Depleted guard did not break");
        Assert(b.Fighters[1].Hp < 120 - 2, "Guard break should expose full attack damage");
    }

    static void ComboAndAir()
    {
        var b = Ready();
        b.Update(1f / 120, new InputFrame { A = true }); Advance(b, .07f);
        b.Update(1f / 120, new InputFrame { A = true }); Advance(b, .14f);
        Assert(b.Fighters[0].Attack != null && b.Fighters[0].Attack.Combo == 1, "Buffered second combo strike did not start");
        b = Ready(); b.Fighters[0].X = 400; b.Fighters[1].X = 495;
        b.Update(1f / 120, new InputFrame { Jump = true }); Advance(b, .06f);
        b.Update(1f / 120, new InputFrame { B = true });
        Assert(b.Fighters[0].Attack != null && b.Fighters[0].Attack.Air, "Jumping strong attack did not select air move");
        Advance(b, .2f);
        Assert(b.Fighters[1].Hp < 120, "Air attack missed overlapping standing hurtbox");
    }

    static void HitChains()
    {
        const float step = 1f/120;
        foreach (var club in Catalog.Clubs)
        {
            var b = Ready(club.Id, "boxing", BattleMode.Practice);
            Fighter f = b.Fighters[0]; f.X = 808;
            int contacts = 0;
            for (int tick=0; tick<360 && contacts<3; tick++)
            {
                b.Update(step, new InputFrame { A = tick % 16 == 0 });
                foreach (var e in b.Events)
                {
                    if (e.Type != "hit") continue;
                    Assert(e.Owner==0 && e.HitCount==contacts+1 && e.Combo==contacts && e.Button=="a",
                        club.Id+" lost the confirmed hit or move stage");
                    Assert(e.MoveName==f.Club.LightMoves[contacts].Name && e.MoveName==f.LastMoveName, club.Id+" wrong move caption");
                    contacts++;
                }
            }
            Assert(contacts==3 && f.HitCount==3,club.Id+" could not complete the full light string");
            b.SetPaused(true); Advance(b,1); Assert(f.HitCount==3,"Pause lost the chain");
            b.SetPaused(false); Advance(b,1);
            Assert(f.HitCount==0 && f.LastMoveName==null,club.Id+" hit counter lingered");
        }
        var guarded = Ready("boxing","boxing");
        guarded.Fighters[0].X=500; guarded.Fighters[1].X=563;
        Advance(guarded,.27f,new InputFrame { A=true });
        Assert(guarded.Fighters[0].HitCount==1,"First clean hit was not counted");
        Advance(guarded,.04f,InputFrame.Empty,new InputFrame{Guard=true});
        Advance(guarded,.25f,new InputFrame { A=true },new InputFrame{Guard=true});
        Assert(guarded.Fighters[0].HitCount==0,"Block continued the incoming combo");

        var trade = Ready("boxing","boxing");
        trade.Fighters[0].X=500; trade.Fighters[1].X=563;
        Advance(trade,.2f,new InputFrame { A=true },new InputFrame { A=true });
        Assert(trade.Fighters[0].HitCount==1 && trade.Fighters[1].HitCount==1,"Trade favored a side");
        Advance(trade,.13f); Advance(trade,.2f,InputFrame.Empty,new InputFrame { A=true });
        Assert(trade.Fighters[0].HitCount==0 && trade.Fighters[1].HitCount==2,"Counter-hit did not interrupt the other side");
        trade.Fighters[0].Hp=0; Advance(trade,.02f); trade.NextRound();
        Assert(trade.Fighters[1].HitCount==0,"Round transition kept a combo");
    }

    static void EarnFinisher(Battle b)
    {
        var f = b.Fighters[0];
        if (b.Mode == BattleMode.Practice) f.X = 808;
        else { f.X = 100; b.Fighters[1].X = 36; }
        int hits = 0, ready = 0;
        for (int frame = 0; frame < 300 && !f.FinisherReady; frame++)
        {
            b.Update(1f / 120, new InputFrame { A = frame % 16 == 0 });
            foreach (var e in b.Events)
            {
                if (e.Type == "hit" && e.Owner == 0) Assert(e.Combo == hits++ && !e.Air, "Unexpected light sequence");
                if (e.Type == "finisherready") { ready++; Assert(e.MoveName == ClubSignature.For(f.ClubId).Name, "Wrong ready cue"); }
            }
        }
        Assert(hits == 3 && ready == 1 && f.FinisherReady && f.Attack != null && f.Attack.Combo == 2,
            f.ClubId + " could not earn its signature through actual grounded contacts");
    }

    static void ClubFinishers()
    {
        foreach (var club in Catalog.Clubs)
        {
            var b = Ready(club.Id, "boxing", BattleMode.Practice);
            var f = b.Fighters[0];
            EarnFinisher(b);
            b.Update(1f / 120, new InputFrame { B = true });
            b.SetPaused(true); float remaining = f.FinisherRemaining; Advance(b, 2);
            Near(f.FinisherRemaining, remaining, "Pause spent the finisher window");
            b.SetPaused(false);
            int activations = 0, strikes = 0, shots = 0;
            string name = ClubSignature.For(club.Id).Name;
            for (int frame = 0; frame < 490; frame++)
            {
                b.Update(1f / 120, new InputFrame { B = true });
                foreach (var e in b.Events)
                {
                    if (!e.Signature) continue;
                    Assert(e.Owner == 0 && e.MoveName == name, club.Id + " lost its signature identity");
                    if (e.Type == "signature")
                    {
                        activations++;
                        Assert(e.Target == 1 && !f.FinisherReady && f.Attack != null && f.Attack.Signature
                            && !f.Attack.Air && f.Attack.Move.Kind == f.Club.StrongMove.Kind, "Wrong signature action");
                        Near(f.BCooldown, f.Club.StrongMove.Cooldown, "Signature changed the strong cooldown");
                    }
                    if (e.Type == "projectile") shots++;
                    if (e.Type == "hit")
                    {
                        strikes++;
                        Assert(e.HitCount == 4, club.Id + " signature missed its full four-hit combo");
                        Near(e.Damage, f.Club.StrongMove.Damage * 1.5f, "Signature direct damage");
                        if (club.Id == "science") Assert(b.Fighters[1].PoisonTicksRemaining == 7, "Flask lost poison");
                        if (club.Id == "home") Assert(!f.IsBicycling, "Signature bicycle rode through its target");
                    }
                }
            }
            Assert(activations == 1 && strikes == 1 && shots == (f.Club.StrongMove.Projectile == null ? 0 : 1),
                club.Id + " did not turn one strong press into exactly one signature contact");
        }
    }

    static void FinisherRules()
    {
        for (int miss = 0; miss < 3; miss++)
        {
            var b = Ready("boxing", "boxing", BattleMode.Practice);
            var f = b.Fighters[0]; int hits = 0, starts = 0;
            for (int frame = 0; frame < 250; frame++)
            {
                int stage = f.Attack == null ? starts : f.Attack.Combo;
                f.X = stage == miss ? 350 : 808;
                b.Update(1f / 120, new InputFrame { A = starts < 3 && frame % 16 == 0 });
                foreach (var e in b.Events) { if (e.Type == "attack") starts++; if (e.Type == "hit") hits++; }
                Assert(!f.FinisherReady, "A whiff on light " + (miss + 1) + " still armed a signature");
                if (starts == 3 && f.Attack == null) break;
            }
            Assert(starts == 3 && hits == 2, "Incomplete whiff fixture");
        }
        foreach (bool breakGuard in new[] { false, true })
        {
            var b = Ready("boxing", "boxing");
            b.Fighters[0].X = 100; b.Fighters[1].X = 36;
            int hits = 0; bool guarded = false;
            for (int frame = 0; frame < 220 && !guarded; frame++)
            {
                b.Update(1f / 120, new InputFrame { A = frame % 16 == 0 }, new InputFrame { Guard = hits >= 2 });
                foreach (var e in b.Events)
                {
                    if (e.Type == "hit" && ++hits == 2 && breakGuard) b.Fighters[1].Stamina = 1;
                    if (e.Type == (breakGuard ? "guardbreak" : "block")) guarded = true;
                }
            }
            Assert(guarded && !b.Fighters[0].FinisherReady, "A guarded third light unlocked a signature");
        }

        var cooldown = Ready("kendo", "boxing", BattleMode.Practice);
        EarnFinisher(cooldown); var user = cooldown.Fighters[0];
        user.BCooldown = .9f;
        cooldown.Update(1f / 120, new InputFrame { B = true }); Advance(cooldown, .70f);
        Assert(user.Attack == null && user.FinisherReady && user.BCooldown > 0, "Signature bypassed strong cooldown");
        Advance(cooldown, .25f);
        Assert(user.Attack != null && user.Attack.Signature && !user.FinisherReady, "Early press was lost during cooldown");

        var expires = Ready("home", "boxing", BattleMode.Practice);
        EarnFinisher(expires); Advance(expires, Fighter.FinisherDuration + .15f);
        expires.Update(1f / 120, new InputFrame { B = true });
        Assert(!expires.Fighters[0].FinisherReady && expires.Fighters[0].Attack != null
            && !expires.Fighters[0].Attack.Signature, "Expired charge changed an ordinary strong");
        var air = Ready("home", "boxing", BattleMode.Practice); EarnFinisher(air);
        Advance(air, .6f); air.Update(1f / 120, new InputFrame { Jump = true, B = true });
        Assert(!air.Fighters[0].Grounded && air.Fighters[0].Attack != null && air.Fighters[0].Attack.Air && !air.Fighters[0].Attack.Signature && air.Fighters[0].Attack.Move.Kind == "kick",
            "An airborne strong did not preserve the normal bicycle kick");

        var interrupted = Ready("boxing", "boxing"); EarnFinisher(interrupted);
        Advance(interrupted, .57f);
        Advance(interrupted, .20f, InputFrame.Empty, new InputFrame { A = true });
        Assert(interrupted.Fighters[0].Hp < interrupted.Fighters[0].MaxHp && !interrupted.Fighters[0].FinisherReady,
            "A fighter kept its signature after a clean counter-hit");

        var versusCpu = new Battle(new BattleOptions { P1 = "judo", P2 = "kendo", Stage = StageId.Gym,
            Difficulty = CpuDifficulty.Level1, Seed = 11, Mode = BattleMode.Cpu });
        Advance(versusCpu, 3); EarnFinisher(versusCpu);
        bool activated = false, connected = false;
        for (int frame = 0; frame < 120; frame++)
        {
            versusCpu.Update(1f / 120, new InputFrame { B = frame == 0 });
            foreach (var e in versusCpu.Events)
            {
                if (e.Type == "signature" && e.Owner == 0) activated = true;
                if (e.Type == "hit" && e.Signature && e.Target == 1) connected = true;
            }
        }
        Assert(activated && connected && !versusCpu.Fighters[1].FinisherReady, "Player signature failed in a real CPU round");
        var round = Ready("boxing", "boxing"); EarnFinisher(round);
        round.Fighters[1].Hp = 0; Advance(round, .02f);
        Assert(!round.Fighters[0].FinisherReady && round.NextRound() && !round.Fighters[0].FinisherReady,
            "Signature carried across the round boundary");
        var missed = Ready("home", "boxing", BattleMode.Practice); EarnFinisher(missed); missed.Fighters[0].X = 36;
        missed.Update(1f / 120, new InputFrame { B = true }); Advance(missed, 1.8f);
        Assert(missed.PracticeHits == 3 && !missed.Fighters[0].FinisherReady, "A whiffed signature was refunded");
    }

    static void JustGuards()
    {
        const float dt = 1f / 120;
        var b = Ready("boxing", "boxing"); b.Fighters[0].X = 400; b.Fighters[1].X = 470;
        var attacker = b.Fighters[0]; var defender = b.Fighters[1]; defender.Stamina = 30;
        b.Update(dt, new InputFrame { B = true }); Advance(b, .105f);
        bool parried = false;
        for (int frame = 0; frame < 18; frame++)
        {
            b.Update(dt, InputFrame.Empty, new InputFrame { Guard = true });
            foreach (var e in b.Events) if (e.Type == "justguard")
            {
                parried = true;
                Assert(e.Owner == 1 && e.Target == 0 && defender.Hp == defender.MaxHp && defender.Stamina >= 30 &&
                    defender.Hitstun == 0 && attacker.Attack == null && attacker.Hitstun >= .35f,
                    "Timed guard did not save chip/stamina and create a counter opening");
            }
        }
        Assert(parried, "A fresh guard against visible startup missed");
        Advance(b, .13f, InputFrame.Empty, new InputFrame { A = true });
        Assert(attacker.Hp < attacker.MaxHp, "Defender could not land an actual counter after just guard");

        foreach (bool mash in new[] { false, true })
        {
            var test = Ready("boxing", "boxing"); test.Fighters[0].X = 400; test.Fighters[1].X = 470;
            int ordinary = 0;
            for (int frame = 0; frame < 90; frame++)
            {
                test.Update(dt, new InputFrame { B = frame == 16 },
                    new InputFrame { Guard = !mash || frame % 8 < 7 });
                foreach (var e in test.Events)
                {
                    Assert(e.Type != "justguard", "Holding or mashing re-armed timed guard");
                    if (e.Type == "block" || e.Type == "hit") ordinary++;
                }
            }
            Assert(ordinary == 1, "Early/mashed guard fixture did not connect");
        }
        var flask = Ready("boxing", "science");
        flask.Fighters[0].X = 500; flask.Fighters[1].X = 625;
        bool sawFlask = false, clean = false;
        for (int frame = 0; frame < 200; frame++)
        {
            if (flask.Projectiles.Count > 0 && flask.Projectiles[0].X - 500 < 68) sawFlask = true;
            flask.Update(dt, new InputFrame { Guard = sawFlask }, new InputFrame { B = frame == 0 });
            foreach (var e in flask.Events) if (e.Type == "justguard" && e.Projectile && e.Kind == "flask") clean = true;
        }
        Assert(sawFlask && clean && !flask.Fighters[0].IsPoisoned && flask.Fighters[0].Hp == flask.Fighters[0].MaxHp,
            "Timed flask guard left poison or chip on the defender");
    }

    static void RoundRules()
    {
        var b = Ready(); b.Fighters[1].Hp = 0; b.Update(1f / 120, InputFrame.Empty);
        Assert(b.Phase == BattlePhase.RoundOver && b.Wins[0] == 1 && b.NextRound(), "First win should advance to another round");
        Advance(b, 3.05f); b.Fighters[1].Hp = 0; b.Update(1f / 120, InputFrame.Empty);
        Assert(b.Phase == BattlePhase.MatchOver && b.Winner == 0 && b.Wins[0] == 2, "Two round wins should finish the match");
        b.Restart(); Assert(b.Round == 1 && b.Wins[0] == 0, "Restart should reset the score");
        b = Ready(); Advance(b, 60.1f);
        Assert(b.Phase == BattlePhase.RoundOver && b.RoundWinner == -1 && b.Wins[0] == 0 && b.Wins[1] == 0, "Equal-HP timeout should draw");
        b = Ready("boxing", "soccer", BattleMode.Practice);
        b.Fighters[0].X = 790; Advance(b, .4f, new InputFrame { A = true });
        Assert(b.Fighters[1].ClubId == "teacher" && b.PracticeDamage > 0 && b.PracticeHits == 1,
            "Practice must attack the hidden teacher and record actual damage");
        Advance(b, 64, default(InputFrame), new InputFrame { Left = true, Jump = true, A = true, B = true });
        Assert(b.Fighters[1].X == 870 && b.Fighters[1].Y == 0 && b.Fighters[1].Attack == null
            && b.Fighters[1].Hp == b.Fighters[1].MaxHp && b.Phase == BattlePhase.Fight && b.Time == 60,
            "Teacher must be stationary, ignore P2 input, and retain the untimed fight");
    }

    static void Near(float actual, float expected, string message)
    { Assert(Math.Abs(actual - expected) < .001f, message + " expected=" + expected + " actual=" + actual); }

    static void HomeClub()
    {
        Assert(Catalog.Clubs[0].Id == "home" && Catalog.Clubs[0].Name == "帰宅部", "Home club must be the first playable slot");
        var club = Catalog.Get("home");
        Assert(club.PowerRating == 3 && club.SpeedRating == 4 && club.GuardRating == 3
            && club.LightMoves[0].Kind == "punch" && club.LightMoves[1].Kind == "kick"
            && club.StrongMove.Kind == "bike" && club.StrongMove.Projectile == null,
            "Home club must remain a modest punch/kick fighter with a self-mounted bicycle");
        foreach (StageId stage in new[] { StageId.Ground, StageId.Classroom, StageId.Gym })
        {
            var fighter = new Fighter(club, 0, stage);
            Assert(!fighter.HomeAdvantage && fighter.StatMultiplier == 1 && fighter.MaxHp == 120 && fighter.MaxStamina == 100,
                "Home club gained an unintended stage bonus at " + stage);
            Near(fighter.Club.Stats.Speed, club.Stats.Speed, "Home club stage speed");
            Near(fighter.Club.Stats.Jump, club.Stats.Jump, "Home club stage jump");
            Near(fighter.Club.Stats.GuardScale, club.Stats.GuardScale, "Home club stage guard");
            Near(fighter.Club.StrongMove.Damage, club.StrongMove.Damage, "Home club stage damage");
            Near(fighter.Club.StrongMove.Cooldown, club.StrongMove.Cooldown, "Home club stage cooldown");
        }
    }

    static void BicycleTravel()
    {
        var b = Ready("home", "boxing"); b.Fighters[0].X = 100; b.Fighters[1].X = 1244;
        b.Fighters[0].Vx = 200;
        Advance(b, .28f, new InputFrame { B = true });
        var attack = b.Fighters[0].Attack;
        Assert(attack != null && !b.Fighters[0].IsBicycling && b.Fighters[0].X == 100, "Bicycle moved during mounting startup");
        Advance(b, .16f); Assert(b.Fighters[0].IsBicycling && b.Fighters[0].X > 190,
            "Bicycle must carry the fighter horizontally after startup");
        Advance(b, 1.4f);
        Near(b.Fighters[0].X, 740, "Whiff bicycle actor travel must stop at exactly half-screen distance");
        Assert(attack.ChargeTravel <= 640.001f && attack.BikeEnded && !b.Fighters[0].IsBicycling
            && b.Projectiles.Count == 0 && b.Fighters[1].Hp == 120, "Whiff bicycle failed to disappear or spawned a detached projectile");
        float x = b.Fighters[0].X; Advance(b, .6f); Near(b.Fighters[0].X, x, "Finished bicycle left residual velocity");
        b = Ready("home", "boxing"); b.Fighters[0].X = 1100; b.Fighters[1].X = 36;
        Advance(b, 1.8f, new InputFrame { B = true });
        Near(b.Fighters[0].X, 460, "Bicycle reverse travel");
        foreach (bool right in new[] { true, false })
        {
            b = Ready("home", "boxing"); b.Fighters[0].X = right ? 1150 : 100;
            b.Fighters[1].X = right ? 1244 : 36; b.Fighters[1].Y = 600; b.Fighters[1].Grounded = false;
            Advance(b, .5f, new InputFrame { B = true });
            Near(b.Fighters[0].X, right ? 1244 : 36, "Bicycle screen boundary");
            Assert(!b.Fighters[0].IsBicycling && b.Fighters[0].Vx == 0, "Wall did not stop and remove the bicycle");
        }
    }

    static void BicycleContact()
    {
        float damage = Catalog.Get("home").StrongMove.Damage;
        foreach (bool guard in new[] { false, true })
        {
            var b = Ready("home", "boxing"); int contacts = 0, bikeEnds = 0;
            float stoppedX = -1;
            for (int frame = 0; frame < 240; frame++)
            {
                b.Update(1f / 120, new InputFrame { B = frame == 0 }, new InputFrame { Guard = guard });
                foreach (var e in b.Events)
                {
                    if ((e.Type == "hit" || e.Type == "block") && e.Owner == 0)
                    { contacts++; stoppedX = b.Fighters[0].X; Assert(!b.Fighters[0].IsBicycling, "Contact did not remove bicycle immediately"); }
                    if (e.Type == "bikeend" && e.Owner == 0) bikeEnds++;
                }
            }
            float expected = guard ? Math.Max(1, (float)Math.Round(damage * b.Fighters[1].Club.Stats.GuardScale)) : damage;
            Near(b.Fighters[1].Hp, 120 - expected, "Bicycle contact must follow ordinary damage/guard rules");
            Assert(contacts == 1 && bikeEnds == 1 && stoppedX >= 350 && stoppedX < 990,
                "Bicycle should contact once and disappear before its maximum charge distance");
            Near(b.Fighters[0].X, stoppedX, "Bicycle kept pushing after contact");
        }
        var practice = new Battle(new BattleOptions { P1 = "home", Mode = BattleMode.Practice });
        Advance(practice, 2.5f, new InputFrame { B = true });
        Assert(practice.PracticeHits == 1 && practice.PracticeDamage == damage && practice.Fighters[1].X == 870
            && practice.Fighters[1].Y == 0 && practice.Fighters[1].Hp == 120 && !practice.Fighters[0].IsBicycling,
            "Bicycle must hit the teacher once without moving or defeating him");
    }

    static void BicycleSafety()
    {
        var b = Ready("home", "boxing");
        Advance(b, .38f, new InputFrame { B = true }); Assert(b.Fighters[0].IsBicycling, "Bicycle test setup did not enter charge");
        var attack = b.Fighters[0].Attack; float x = b.Fighters[0].X, time = b.Time, distance = attack.ChargeTravel, cooldown = b.Fighters[0].BCooldown;
        b.SetPaused(true); Advance(b, 2);
        Assert(b.Fighters[0].IsBicycling && b.Fighters[0].X == x && b.Time == time
            && attack.ChargeTravel == distance && b.Fighters[0].BCooldown == cooldown, "Pause did not freeze the mounted charge");
        b.SetPaused(false); Advance(b, .04f); Assert(b.Fighters[0].X > x, "Bicycle failed to resume after pause");
        foreach (bool lethal in new[] { false, true })
        {
            b = Ready("home", "boxing"); Advance(b, .36f, new InputFrame { B = true });
            b.Fighters[1].X = b.Fighters[0].X - 65; b.Fighters[1].Facing = 1;
            if (lethal) b.Fighters[0].Hp = 1;
            Advance(b, .09f, InputFrame.Empty, new InputFrame { A = true });
            Assert(!b.Fighters[0].IsBicycling && b.Fighters[0].Attack == null,
                "Normal enemy attack must interrupt the bicycle");
            Assert(lethal ? b.Fighters[0].Hp == 0 && b.Phase == BattlePhase.RoundOver : b.Fighters[0].Hp < 120,
                "Bicycle granted unintended armor against damage or KO");
        }
        b = Ready("home", "boxing"); b.Update(1f / 120, new InputFrame { Jump = true }); Advance(b, .10f);
        b.Update(1f / 120, new InputFrame { B = true });
        Assert(b.Fighters[0].Attack != null && b.Fighters[0].Attack.Air && b.Fighters[0].Attack.Move.Kind == "kick"
            && !b.Fighters[0].IsBicycling && b.Fighters[0].Attack.Move.ChargeDistance == 0, "Air strong must remain a kick without a flying bicycle");
    }

    static void PracticeSwitch()
    {
        var b = new Battle(new BattleOptions { P1 = "science", P2 = "boxing", Mode = BattleMode.Practice,
            Stage = StageId.Classroom });
        Assert(b.Phase == BattlePhase.Fight && b.Countdown == 0 && b.Fighters[1].ClubId == "teacher", "Practice startup");
        b.Fighters[0].X = 430;
        Advance(b, 2.4f, new InputFrame { B = true });
        Assert(b.PracticeDamage > 0 && b.Fighters[1].IsPoisoned, "Bottle must damage and poison practice target");
        float total = b.PracticeDamage;
        Assert(b.SetPracticeClub("swimming", 20), "Valid practice club switch rejected");
        Assert(b.Fighters[0].Level==20 && b.Fighters[0].Ability?.Trait==ClubTrait.Breath &&
            b.Fighters[0].Hp==b.Fighters[0].MaxHp,"Training lost on practice switch");
        Assert(b.Fighters[0].ClubId == "swimming" && b.Fighters[0].X == 430 && b.Fighters[0].BCooldown == 0
            && b.Fighters[0].Attack == null && !b.Fighters[1].IsPoisoned && b.Projectiles.Count == 0
            && b.PracticeDamage == total && b.Stage == StageId.Classroom && b.Phase == BattlePhase.Fight,
            "Practice switch must preserve session and clear in-flight and buffered combat state");
        foreach (var club in Catalog.Clubs)
        {
            Assert(b.SetPracticeClub(club.Id), "Switch missing " + club.Id);
            b.Fighters[0].X = 805;
            Advance(b, .40f, new InputFrame { A = true });
            Assert(b.Fighters[1].X == 870 && b.Fighters[1].Y == 0 && b.Fighters[1].Hp == 120,
                "Teacher moved or died under " + club.Id);
        }
        Assert(!b.SetPracticeClub("teacher") && !b.SetPracticeClub("missing") && b.PracticeHits >= 19,
            "Only actual clubs may be selected for practice");
        Assert(!Ready().SetPracticeClub("soccer"), "Competitive battle accepted practice-only switch");
    }

    static void CpuLevels()
    {
        for (int i = 1; i <= 5; i++)
        foreach (var club in Catalog.Clubs)
        foreach (StageId stage in new[] { StageId.Ground, StageId.Classroom, StageId.Gym })
        {
            var b = new Battle(new BattleOptions { P1 = "boxing", P2 = club.Id, Difficulty = (CpuDifficulty)i,
                Stage = stage, Personality = CpuPersonality.KeepDistance, Seed = 892 });
            var reference = new Fighter(club, 1, stage);
            Assert((int)b.Difficulty == i && b.EffectiveCpuPersonality != CpuPersonality.Random,
                "CPU failed to select an automatic strategy");
            Near(b.Fighters[1].MaxHp, reference.MaxHp, "CPU must not gain hidden health");
            Near(b.Fighters[1].Club.Stats.Speed, reference.Club.Stats.Speed, "CPU must not gain hidden speed");
            Near(b.Fighters[1].Club.Stats.GuardScale, reference.Club.Stats.GuardScale, "CPU guard cheat");
            Near(b.Fighters[1].Club.StrongMove.Damage, reference.Club.StrongMove.Damage, "CPU damage cheat");
            if (i >= 4)
                Assert(b.EffectiveCpuPersonality == (club.StrongMove.Projectile == null ? CpuPersonality.Rushdown : CpuPersonality.Ranged),
                    "Hard CPU ignored " + club.Id + " strength");
        }
        Assert((int)new Battle(new BattleOptions { Difficulty = (CpuDifficulty)900 }).Difficulty == 5,
            "Difficulty must clamp to five");
        for (int level = 1; level <= 3; level++)
        {
            var selected = new HashSet<CpuPersonality>();
            for (uint seed = 1; seed <= 32; seed++)
            {
                var reference = new Battle(new BattleOptions { P2 = "boxing", Difficulty = (CpuDifficulty)level, Seed = seed });
                selected.Add(reference.EffectiveCpuPersonality);
                foreach (var club in Catalog.Clubs)
                {
                    var b = new Battle(new BattleOptions { P2 = club.Id, Difficulty = (CpuDifficulty)level,
                        Personality = CpuPersonality.KeepDistance, Seed = seed });
                    Assert(b.EffectiveCpuPersonality == reference.EffectiveCpuPersonality && b.Personality == b.EffectiveCpuPersonality,
                        "Automatic low-level personality depended on club or legacy caller selection");
                    b.Restart(); Assert(b.EffectiveCpuPersonality == reference.EffectiveCpuPersonality,
                        "Restart changed the seeded automatic strategy");
                }
            }
            Assert(selected.Count == 3 && !selected.Contains(CpuPersonality.Random),
                "Automatic match seeds did not produce three distinct personalities");
        }
    }

    static void PracticePoison()
    {
        var b = new Battle(new BattleOptions { P1 = "science", Mode = BattleMode.Practice, Stage = StageId.Classroom });
        b.Fighters[0].X = 430; int ticks = 0;
        for (int frame = 0; frame < 1200; frame++)
        {
            b.Update(1f / 120, new InputFrame { B = frame == 0 });
            var teacher = b.Fighters[1];
            Assert(!float.IsNaN(teacher.Hp) && !float.IsInfinity(teacher.Hp) && teacher.Hp == 120
                && teacher.X == 870 && teacher.Y == 0 && teacher.Vx == 0 && teacher.Vy == 0
                && teacher.State != "down" && b.Phase == BattlePhase.Fight,
                "Practice teacher became nonfinite, moved or died during poison");
            foreach (var e in b.Events) if (e.Type == "poisontick" && e.Target == 1) ticks++;
        }
        Assert(ticks == 7 && !b.Fighters[1].IsPoisoned, "Teacher poison must end after the same seven ticks as combat");
        Near(b.PracticeDamage, (8 + 2 * 7) * 1.3f, "Practice must record direct plus poison damage without dropping HP");
    }

    static void BeginnerCpu()
    {
        var b = new Battle(new BattleOptions { P1 = "boxing", P2 = "boxing", Mode = BattleMode.Cpu,
            Difficulty = CpuDifficulty.Level1, Stage = StageId.Classroom, Seed = 1 });
        Advance(b, 3.05f); float start = b.Fighters[1].X;
        Advance(b, 1); Assert(start - b.Fighters[1].X < 230, "Level 1 must visibly approach more slowly");
        b.Fighters[0].X = 36; b.Fighters[1].X = 104;
        float clock = 0, previousHit = -100; int hits = 0;
        for (int i = 0; i < 1200; i++)
        {
            b.Update(1f / 120, InputFrame.Empty); clock += 1f / 120;
            foreach (var e in b.Events) if (e.Type == "hit" && e.Owner == 1)
            {
                Assert(clock - previousHit >= .75f, "Beginner corner hits must have a readable gap");
                previousHit = clock; hits++;
            }
        }
        Assert(hits > 0 && hits <= 9 && b.Fighters[0].Hp > 0, "Beginner should engage without an endless corner lock");
    }

    static void CpuCounterplay()
    {
        // The CPU and player start at jab range on the wall. Count real input edges
        // and the defender's actual actionable frames, including freeze on impact.
        float[] firstActionMinimum = { .44f, .34f, .25f, .20f, .16f };
        float[] inputIntervalMinimum = { .55f, .43f, .31f, .25f, .21f };
        int[] maxBurst = { 1, 1, 2, 2, 3 };
        int previousTotal = 0;
        for (int level = 1; level <= 5; level++)
        {
            var ambush = new Battle(new BattleOptions { P2 = "boxing", Difficulty = (CpuDifficulty)level });
            Advance(ambush, 3);
            var defender = ambush.Fighters[1];
            ambush.Projectiles.Add(new Projectile { Owner = 0, Kind = "tennis", X = defender.X - 46, Y = 80,
                Vx = 900, Radius = 10, Life = 1, MaxRange = 100, Damage = 12, GuardDamage = 10, Stun = .1f });
            Advance(ambush, .10f);
            Near(defender.Hp, defender.MaxHp - 12, "CPU defended an unseen point-blank shot without reaction time");
            int totalHits = 0, escaped = 0;
            foreach (string id in new[] { "boxing", "judo", "kendo" })
            for (uint seed = 1; seed <= 8; seed++)
            {
                var b = new Battle(new BattleOptions { P1 = "boxing", P2 = id, Difficulty = (CpuDifficulty)level,
                    Stage = StageId.Gym, Seed = seed });
                Advance(b, 3); b.Fighters[0].X = 36; b.Fighters[1].X = 100;
                b.Fighters[0].Hp = 600;
                // Also exercise a slow-rendering device: it still uses the same 120 Hz
                // combat substeps, but receives CPU commands only once per rendered frame.
                int rate = seed % 4 == 0 ? 20 : seed % 4 == 1 ? 30 : seed % 4 == 2 ? 60 : 120;
                float dt = 1f / rate;
                float elapsed = 0, lastButton = -10, freeTime = 1;
                int streak = 0;
                for (int i = 0; i < (int)(10 / dt); i++)
                {
                    b.Update(dt, InputFrame.Empty); elapsed += dt;
                    Assert(!b.Fighters[1].FinisherReady, "CPU gained a free signature charge");
                    var buttons = b.CpuInput;
                    if (buttons.A || buttons.B || buttons.Jump)
                    {
                        Assert(elapsed >= firstActionMinimum[level - 1] &&
                            elapsed - lastButton >= inputIntervalMinimum[level - 1],
                            "CPU button interval too short on level " + level);
                        lastButton = elapsed;
                    }
                    if (b.Hitstop <= 0 && b.Fighters[0].Hitstun <= 0) freeTime += dt;
                    foreach (var e in b.Events) if (e.Owner == 1 && e.Type == "hit")
                    {
                        streak = freeTime >= .23f ? 1 : streak + 1; freeTime = 0; totalHits++;
                        Assert(streak <= maxBurst[level - 1], "Corner pressure left no opening on level " + level);
                    }
                }

                b.Restart(); Advance(b, 3); b.Fighters[0].X = 36; b.Fighters[1].X = 100;
                bool blocked = false, jumped = false;
                float sinceBlock = 0;
                for (int i = 0; i < 12 / dt; i++)
                {
                    b.Update(dt, new InputFrame { Guard = !blocked, Jump = blocked && sinceBlock == 0 });
                    if (blocked) sinceBlock += dt;
                    foreach (var e in b.Events)
                    {
                        if (e.Owner == 1 && e.Type == "block") blocked = true;
                        if (e.Owner == 0 && e.Type == "jump") jumped = true;
                        if (blocked && e.Owner == 1 && e.Type == "hit")
                            Assert(sinceBlock >= .28f, "CPU stuffed the defender's buffered escape after block");
                    }
                    if (blocked && sinceBlock > .28f) break;
                }
                if (blocked) { Assert(jumped, "Defender could not jump out of the corner after blocking"); escaped++; }
            }
            Assert(escaped >= 12 && totalHits > previousTotal, "Difficulty lost its pressure gradient on level " + level);
            previousTotal = totalHits;
        }
    }

    static void DelayedProjectileOpening()
    {
        var b = new Battle(new BattleOptions { P1 = "boxing", P2 = "archery", Difficulty = CpuDifficulty.Level5,
            Stage = StageId.Gym, Seed = 724 });
        Advance(b, 3);
        var player = b.Fighters[0];
        player.Stamina = 1;
        bool broken = false, secondHit = false;
        for (int frame = 0; frame < 223; frame++)
        {
            // An arrow breaks guard, then a previously fired shot arrives a second later.
            if (frame == 0 || frame == 120)
                b.Projectiles.Add(new Projectile { Owner = 1, Kind = "arrow", X = player.X + 12, Y = 80,
                    Vx = -700, Radius = 8, Life = 1, MaxRange = 150, Damage = 5, GuardDamage = 20, Stun = .6f });
            b.Update(1f / 120, new InputFrame { Guard = frame == 0 });
            foreach (var e in b.Events)
            {
                if (e.Type == "guardbreak") broken = true;
                if (frame == 120 && e.Type == "hit" && e.Target == 0) secondHit = true;
            }
            Assert(!b.CpuInput.A && !b.CpuInput.B, "A late projectile consumed the defender's promised response window");
        }
        Assert(broken && secondHit, "Guard-break and delayed-projectile fixture did not connect");
    }

    static void CpuStrategies()
    {
        float[] x = new float[2]; int[] shots = new int[2];
        for (int i = 0; i < 2; i++)
        {
            var b = new Battle(new BattleOptions { P1 = "boxing", P2 = "soccer", Mode = BattleMode.Cpu,
                Difficulty = CpuDifficulty.Level3, Stage = StageId.Classroom, Seed = i == 0 ? 1u : 8u });
            Assert(b.EffectiveCpuPersonality == (i == 0 ? CpuPersonality.Rushdown : CpuPersonality.Ranged),
                "Fixture seeds did not select the expected automatic personalities");
            Advance(b, 3.01f);
            for (int frame = 0; frame < 216; frame++)
            {
                b.Update(1f / 120, new InputFrame { Guard = true });
                foreach (var e in b.Events) if (e.Type == "projectile" && e.Owner == 1) shots[i]++;
            }
            x[i] = b.Fighters[1].X;
        }
        Assert(x[0] < x[1] - 90 && shots[0] == 0 && shots[1] > 0,
            "Automatic rushdown and ranged personalities did not visibly change the same club's plan");
        int meleeAttacks = 0, rangedAttacks = 0;
        foreach (string id in new[] { "boxing", "science" })
        {
            var b = new Battle(new BattleOptions { P1 = "soccer", P2 = id, Mode = BattleMode.Cpu,
                Difficulty = CpuDifficulty.Level4, Stage = StageId.Ground, Seed = 29 });
            Advance(b, 3.01f);
            for (int frame = 0; frame < 660 && b.Phase == BattlePhase.Fight; frame++)
            {
                b.Update(1f / 120, InputFrame.Empty);
                foreach (var e in b.Events) if (e.Type == "attack" && e.Owner == 1)
                {
                    if (id == "boxing" && e.Button == "a") meleeAttacks++;
                    if (id == "science" && e.Button == "b") rangedAttacks++;
                }
            }
        }
        Assert(meleeAttacks > 0 && rangedAttacks > 0, "Level4 must use melee boxing and science flask strengths");
    }

    static void CpuRanges()
    {
        for (int level = 4; level <= 5; level++)
        foreach (var club in Catalog.Clubs)
        foreach (StageId stage in new[] { StageId.Ground, StageId.Classroom, StageId.Gym })
        {
            var b = new Battle(new BattleOptions { P1 = "boxing", P2 = club.Id, Difficulty = (CpuDifficulty)level,
                Stage = stage, Seed = 901 });
            Advance(b, 3); b.Update(1f / 120, InputFrame.Empty);
            float desired = b.CpuTargetDistance;
            Assert(desired > 0 && !float.IsNaN(desired) && !float.IsInfinity(desired), "Invalid CPU target " + club.Id);
            if (club.StrongMove.Projectile != null)
            {
                Assert(desired >= 220 && Battle.CanStrongReachAtDistance(b.Fighters[1], desired, 0),
                    club.Id + " CPU chose a distance where its own shot cannot hit");
                b.Restart(); Advance(b, 3);
                b.Fighters[0].X = 36; b.Fighters[1].X = 1244;
                int shots = 0;
                for (int frame = 0; frame < 72; frame++)
                {
                    b.Update(1f / 120, InputFrame.Empty);
                    foreach (var e in b.Events) if (e.Type == "projectile" && e.Owner == 1) shots++;
                }
                Assert(shots == 0 && b.Fighters[1].X < 1244, club.Id + " fired out of finite range rather than approaching");
            }
        }
    }

    static void ArcheryCpu()
    {
        for (int level = 4; level <= 5; level++)
        foreach (StageId stage in new[] { StageId.Ground, StageId.Classroom, StageId.Gym })
        {
            var b = new Battle(new BattleOptions { P1 = "soccer", P2 = "archery", Difficulty = (CpuDifficulty)level,
                Stage = stage, Seed = 724 });
            Advance(b, 3); b.Fighters[0].X = 420; b.Fighters[1].X = 760; b.Fighters[1].BCooldown = 1.2f;
            b.Update(1f / 120, new InputFrame { B = true });
            Assert(b.EffectiveCpuPersonality == CpuPersonality.Ranged && b.CpuTargetDistance >= 540
                && !b.CpuInput.Right && !b.CpuInput.Left,
                "Bow CPU moved before its reaction delay or selected a melee distance");
            Advance(b, .55f);
            Assert(b.Fighters[1].X > 815, "Bow CPU did not retreat during cooldown");
            int arrows = 0; float distanceSum = 0; int samples = 0;
            for (int frame = 0; frame < 1200 && b.Phase == BattlePhase.Fight; frame++)
            {
                b.Update(1f / 120, new InputFrame { Guard = true });
                distanceSum += Math.Abs(b.Fighters[1].X - b.Fighters[0].X); samples++;
                foreach (var e in b.Events) if (e.Type == "projectile" && e.Owner == 1 && e.Kind == "arrow") arrows++;
            }
            Assert(arrows >= 2 && distanceSum / samples > 450,
                "Bow CPU failed to attack and maintain useful range after retreat");

            // A visible serve crosses the firing lane during bow recovery. Skilled
            // bow users often guard then counter, but can still misjudge a serve.
            int defended = 0, counters = 0, earlyShotsClear = 0, earlyShotsThreatened = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var options = new BattleOptions { P1 = "tennis", P2 = "archery",
                    Difficulty = (CpuDifficulty)level, Stage = stage, Seed = unchecked(seed * 2654435761u) };
                var threatened = new Battle(options);
                var clear = new Battle(options);
                foreach (var match in new[] { threatened, clear })
                { Advance(match, 3); match.Fighters[0].X = 350; match.Fighters[1].X = 900; }
                var serve = threatened.Fighters[0].Club.StrongMove.Projectile;
                threatened.Projectiles.Add(new Projectile { Owner = 0, Kind = serve.Kind,
                    X = 900 - serve.Speed * .60f, Y = serve.Height, Vx = serve.Speed, Vy = serve.Vy,
                    Gravity = serve.Gravity, Radius = serve.Radius, Life = serve.Life, MaxRange = serve.Range,
                    Damage = 24, GuardDamage = 31, Stun = .17f });
                bool guarded = false, answered = false;
                for (int frame = 0; frame < 480; frame++)
                {
                    if (frame < 56)
                    {
                        clear.Update(1f / 120, InputFrame.Empty);
                        if (clear.CpuInput.B) earlyShotsClear++;
                    }
                    threatened.Update(1f / 120, InputFrame.Empty);
                    if (frame < 56 && threatened.CpuInput.B) earlyShotsThreatened++;
                    foreach (var e in threatened.Events)
                    {
                        Assert(e.Type != "justguard" || e.Owner != 1, "CPU gained automatic just guard");
                        if (e.Type == "block" && e.Target == 1) guarded = true;
                        if (e.Type == "projectile" && e.Owner == 1) answered = true;
                    }
                }
                if (guarded) defended++;
                if (answered) counters++;
            }
            Assert(earlyShotsClear >= 10 && earlyShotsThreatened * 3 < earlyShotsClear,
                "Bow firing decisions for clear/threatened lanes: " + earlyShotsClear + "/" + earlyShotsThreatened);
            Assert(defended >= 7 && defended < 20 && counters >= 15,
                "Bow CPU should read some serves, miss some and return fire");
        }
    }

    static void CpuAntiRanged()
    {
        int previousWins = 0;
        for (int difficulty = 4; difficulty <= 5; difficulty++)
        {
            int wins = 0, count = 0;
            foreach (string attacker in new[] { "soccer", "tennis", "science" })
            foreach (var defender in Catalog.Clubs)
            foreach (StageId stage in new[] { StageId.Ground, StageId.Classroom, StageId.Gym })
            for (int policy = 0; policy < 2; policy++)
            {
                var b = new Battle(new BattleOptions { P1 = attacker, P2 = defender.Id, Mode = BattleMode.Cpu,
                    Stage = stage, Difficulty = (CpuDifficulty)difficulty, Seed = (uint)(703 + policy * 419) });
                Advance(b, 3.01f);
                for (int frame = 0; frame < 9600 && b.Phase == BattlePhase.Fight; frame++)
                {
                    bool left = b.Fighters[0].X < b.Fighters[1].X;
                    b.Update(1f / 120, new InputFrame { B = frame % 2 == 0,
                        Left = policy == 1 && left, Right = policy == 1 && !left });
                }
                Assert(b.Phase != BattlePhase.Fight, "CPU ranged counter failed to finish " + defender.Id);
                if (b.RoundWinner == 1) wins++;
                count++;
            }
            Debug.Log("CPU_ANTI_RANGED level=" + difficulty + " cpuWins=" + wins + " rounds=" + count);
            Assert(wins >= count * .40f && wins <= count * .85f && wins > previousWins,
                "Level " + difficulty + " should counter ranged pressure while leaving openings: " + wins + "/" + count);
            previousWins = wins;
        }
    }

    static void HomeStage()
    {
        int ground = 0, classroom = 0, gym = 0;
        foreach (var club in Catalog.Clubs)
        {
            if (club.Id == "home") continue;
            if (club.HomeStage == StageId.Ground) ground++;
            else if (club.HomeStage == StageId.Classroom) classroom++;
            else gym++;
            StageId awayStage = club.HomeStage == StageId.Ground ? StageId.Classroom : StageId.Ground;
            var away = new Fighter(club, 0, awayStage); var home = new Fighter(club, 0, club.HomeStage);
            Assert(home.HomeAdvantage && !away.HomeAdvantage, club.Id + " home stage did not activate");
            Near(home.MaxHp, away.MaxHp * 1.3f, "Home HP"); Near(home.MaxStamina, away.MaxStamina * 1.3f, "Home stamina");
            Near(home.Club.Stats.Speed, away.Club.Stats.Speed * 1.3f, "Home speed");
            Near(home.Club.Stats.Jump, away.Club.Stats.Jump * 1.3f, "Home jump");
            Near(home.Club.Stats.GuardScale, away.Club.Stats.GuardScale / 1.3f, "Home damage reduction");
            Near(home.Club.Stats.GuardCost, away.Club.Stats.GuardCost / 1.3f, "Home guard efficiency");
            Assert(home.Club.PowerRating == club.PowerRating && home.Club.SpeedRating == club.SpeedRating
                && home.Club.GuardRating == club.GuardRating, "Home must preserve base ten-point ratings");
            for (int i = 0; i < 3; i++)
            {
                Near(home.Club.LightMoves[i].Damage, away.Club.LightMoves[i].Damage * 1.3f, "Home light damage");
                Near(home.Club.LightMoves[i].Startup, away.Club.LightMoves[i].Startup / 1.3f, "Home startup");
                Near(home.Club.LightMoves[i].Total, away.Club.LightMoves[i].Total / 1.3f, "Home recovery");
                Near(home.Club.LightMoves[i].Reach, away.Club.LightMoves[i].Reach, "Home must preserve reach");
            }
            Near(home.Club.StrongMove.Damage, away.Club.StrongMove.Damage * 1.3f, "Home strong damage");
            Near(home.Club.StrongMove.Cooldown, away.Club.StrongMove.Cooldown / 1.3f, "Home cooldown");
            Near(home.Club.StrongMove.Reach, away.Club.StrongMove.Reach, "Home strong reach");
            Assert(home.Club.StrongMove.PoisonTicks == away.Club.StrongMove.PoisonTicks, "Home must preserve poison duration");
            var p = away.Club.StrongMove.Projectile; var hp = home.Club.StrongMove.Projectile;
            if (p != null)
            {
                Near(hp.Range, p.Range, "Home must preserve ball range");
                float t = 400 / p.Speed, ht = 400 / hp.Speed;
                Near(hp.Height + hp.Vy * ht - .5f * hp.Gravity * ht * ht,
                    p.Height + p.Vy * t - .5f * p.Gravity * t * t, "Home must preserve spatial arc");
            }
        }
        Assert(ground == 7 && classroom == 5 && gym == 6, "Unexpected home stage distribution for established 18 clubs");
        Assert(Catalog.Get("swimming").HomeStage == StageId.Ground && Catalog.Get("tennis").HomeStage == StageId.Ground,
            "Swimming and tennis must use the outdoor stage");
        var b = Ready("soccer", "boxing", BattleMode.Local, StageId.Ground);
        b.Fighters[0].Stamina = b.Fighters[1].Stamina = 10;
        Advance(b, .1f);
        Near(b.Fighters[0].Stamina, 13.25f, "Home recovery"); Near(b.Fighters[1].Stamina, 12.5f, "Away recovery");
        b.Restart(); Near(b.Fighters[0].MaxHp, 156, "Restart should not compound home multipliers");
    }

    static Battle Neutral(string id)
    {
        var stage = Catalog.Get(id).HomeStage == StageId.Ground ? StageId.Classroom : StageId.Ground;
        return Ready(id, "boxing", BattleMode.Local, stage);
    }

    static BattleEvent FireUntilImpact(Battle b, bool guard, out float spawnY)
    {
        spawnY = -1;
        for (int i = 0; i < 600; i++)
        {
            b.Update(1f / 120, new InputFrame { B = i == 0 }, new InputFrame { Guard = guard });
            foreach (var e in b.Events)
            {
                if (e.Type == "projectile") spawnY = e.Y;
                if ((e.Type == "hit" || e.Type == "block") && e.Projectile && e.Target == 1) return e;
            }
        }
        return null;
    }

    static void Trajectories()
    {
        foreach (var club in Catalog.Clubs)
        {
            if (club.StrongMove.Projectile == null) continue;
            var b = Neutral(club.Id); float launch;
            var impact = FireUntilImpact(b, false, out launch);
            Assert(impact != null, club.Id + " projectile missed the initial 520-pixel gap");
            Assert(impact.Kind == club.StrongMove.Projectile.Kind, club.Id + " impact lost its visual kind");
            if (club.Id == "soccer")
            { Near(launch, 35, "Soccer launches low"); Assert(impact.Y > 50 && impact.Y < 180, "Soccer did not rise into body height"); }
            if (club.Id == "baseball" || club.Id == "handball")
            { Near(launch, 160, "Throw launches at head height"); Assert(impact.Y > 65 && impact.Y < 125, "Throw did not descend toward waist height"); }
            if (club.Id == "science")
                Assert(impact.Y >= 65 && impact.Y <= 150, "Science bottle must strike waist-to-chest height at the initial gap");
            if (club.Id == "volleyball" || club.Id == "tennis")
            {
                Near(launch, 190, "Serve launches overhead");
                Assert(club.StrongMove.Projectile.Vy < 0 && impact.Y < 160, "Serve should descend from above");
                Assert(club.StrongMove.Damage >= 24, "Overhead serve should have higher power");
                b = Neutral(club.Id); b.Fighters[0].X = 250; b.Fighters[1].X = 900;
                Assert(FireUntilImpact(b, false, out launch) != null, club.Id + " serve missed medium range");
            }
            b = Neutral(club.Id); b.Fighters[0].X = 80; b.Fighters[1].X = 1180;
            Advance(b, 4, new InputFrame { B = true });
            Assert(b.Fighters[1].Hp == b.Fighters[1].MaxHp && !b.Fighters[1].IsPoisoned,
                club.Id + " projectile reached the opposite far end");
            Assert(b.Projectiles.Count == 0, club.Id + " projectile did not expire");
        }
    }

    static int PoisonTicks(Battle b, float duration, bool guard)
    {
        int ticks = 0;
        for (float elapsed = 0; elapsed < duration - .00001f; elapsed += 1f / 120)
        {
            b.Update(1f / 120, InputFrame.Empty, new InputFrame { Guard = guard });
            foreach (var e in b.Events) if (e.Type == "poisontick" && e.Target == 1) ticks++;
        }
        return ticks;
    }

    static void PoisonRules()
    {
        float launch; var b = Neutral("science");
        Assert(FireUntilImpact(b, false, out launch) != null, "Bottle did not strike");
        Near(b.Fighters[1].Hp, 112, "Unguarded bottle direct damage");
        Assert(b.Fighters[1].PoisonTicksRemaining == 7, "Poison must begin with seven ticks");
        Assert(PoisonTicks(b, 7.05f, false) == 7, "Poison must tick exactly seven times");
        Near(b.Fighters[1].Hp, 98, "Poison must deal baseline two damage per tick");
        Assert(!b.Fighters[1].IsPoisoned && PoisonTicks(b, 1, false) == 0, "Poison did not expire after seven seconds");

        b = Neutral("science"); var guarded = FireUntilImpact(b, true, out launch);
        Assert(guarded != null && guarded.Type == "block" && guarded.Damage == 0, "Guard must prevent direct bottle damage");
        Near(b.Fighters[1].Hp, 120, "Guarded bottle dealt direct damage");
        Assert(b.Fighters[1].IsPoisoned, "Guard must still admit poison");
        Assert(PoisonTicks(b, 7.05f, true) == 7, "Guarded poison should still tick seven times");
        Near(b.Fighters[1].Hp, 106, "Guarded poison total damage");

        b = Neutral("science"); FireUntilImpact(b, true, out launch); PoisonTicks(b, .3f, true);
        Assert(FireUntilImpact(b, true, out launch) != null && b.Fighters[1].PoisonTicksRemaining == 7,
            "Second bottle must refresh poison to seven ticks");
        float before = b.Fighters[1].Hp;
        Assert(PoisonTicks(b, 7.05f, true) == 7, "Refresh must not create multiple ticking stacks");
        Near(b.Fighters[1].Hp, before - 14, "Refresh must preserve two damage per tick");

        b = Ready("science", "boxing", BattleMode.Local, StageId.Classroom);
        FireUntilImpact(b, true, out launch); before = b.Fighters[1].Hp;
        Assert(PoisonTicks(b, 7.05f, true) == 7, "Home poison duration should remain seven seconds");
        Near(b.Fighters[1].Hp, before - 18.2f, "Home poison damage should scale by 1.3");
        FireUntilImpact(b, true, out launch);
        b.Fighters[1].Hp = 0; b.Update(1f / 120, InputFrame.Empty);
        Assert(b.NextRound(), "Poison round should advance");
        Assert(!b.Fighters[0].IsPoisoned && !b.Fighters[1].IsPoisoned && b.Fighters[1].PoisonRemaining == 0,
            "Round reset must clear poison and its timer");
    }

    static void BottleDodge()
    {
        var b = Neutral("science"); bool jumped = false;
        for (int i = 0; i < 480; i++)
        {
            bool jump = false;
            foreach (var p in b.Projectiles) if (p.Kind == "flask" && p.X > 730 && !jumped) { jump = true; jumped = true; }
            b.Update(1f / 120, new InputFrame { B = i == 0 }, new InputFrame { Jump = jump });
        }
        Assert(jumped && b.Fighters[1].Hp == 120 && !b.Fighters[1].IsPoisoned, "A timed jump should evade the slow bottle arc");
        b = Neutral("science");
        Advance(b, 4, new InputFrame { B = true }, new InputFrame { Right = true });
        Assert(b.Fighters[1].Hp == 120 && !b.Fighters[1].IsPoisoned, "Moving outside bottle range should evade poison");
    }

    static void SweptProjectile()
    {
        var fast = Catalog.Get("soccer").Copy();
        fast.StrongMove.Startup = .01f; fast.StrongMove.Active = .05f; fast.StrongMove.Total = .1f;
        fast.StrongMove.Projectile.Speed = 50000; fast.StrongMove.Projectile.Vy = 0;
        fast.StrongMove.Projectile.Gravity = 0; fast.StrongMove.Projectile.Height = 100;
        fast.StrongMove.Projectile.Range = 900; fast.StrongMove.Projectile.Life = .1f;
        var b = new Battle(new BattleOptions { P1Definition = fast, P2 = "boxing", Mode = BattleMode.Local, Stage = StageId.Classroom });
        Advance(b, 3.05f); float launch;
        Assert(FireUntilImpact(b, false, out launch) != null && b.Fighters[1].Hp < 120,
            "Fast projectile crossed a fighter without a swept collision");
    }

    static void Determinism()
    {
        var a = new Battle(new BattleOptions { P1 = "boxing", P2 = "soccer", Mode = BattleMode.Cpu, Seed = 17 });
        var b = new Battle(new BattleOptions { P1 = "boxing", P2 = "soccer", Mode = BattleMode.Cpu, Seed = 17 });
        for (int i = 0; i < 1500; i++)
        {
            var input = new InputFrame { Right = i % 250 < 200, A = i % 23 == 0, B = i % 119 == 0, Guard = i % 197 > 180, Jump = i % 149 == 0 };
            a.Update(1f / 60, input); b.Update(1f / 60, input);
        }
        for (int i = 0; i < 2; i++)
            Assert(a.Fighters[i].X == b.Fighters[i].X && a.Fighters[i].Hp == b.Fighters[i].Hp
                && a.Fighters[i].Stamina == b.Fighters[i].Stamina, "Identical seed and inputs diverged");
        float x = a.Fighters[0].X, hp = a.Fighters[0].Hp, time = a.Time;
        a.SetPaused(true); a.Update(2, new InputFrame { Right = true, A = true });
        Assert(a.Fighters[0].X == x && a.Fighters[0].Hp == hp && a.Time == time, "Pause advanced the simulation");
    }
}
#endif
