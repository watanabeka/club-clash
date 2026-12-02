using System;
using System.Collections.Generic;

namespace ClubClash
{
    public enum ClubTrait { None, Dash, Thunder, Drive, Wide, Spike, Rally, Backspin, Weave, Ember, Tempo, Paint, Catalyst, Check, Steal, Breath, Rebound, Feather, Throw, Ink }

    public sealed class ClubAbility
    {
        public readonly ClubTrait Trait;
        public readonly string Name, Description;
        ClubAbility(ClubTrait trait,string name,string description)
        { Trait=trait;Name=name;Description=description; }

        static readonly Dictionary<string,ClubAbility> ByClub=new Dictionary<string,ClubAbility>
        {
            {"home",new ClubAbility(ClubTrait.Dash,"下校ダッシュ","1.8秒間、自分の移動速度＋35％")},
            {"kendo",new ClubAbility(ClubTrait.Thunder,"雷鳴","相手の硬直＋0.32秒")},
            {"soccer",new ClubAbility(ClubTrait.Drive,"ドライブシュート","相手をさらに70押し込む")},
            {"baseball",new ClubAbility(ClubTrait.Wide,"広角打法","強攻撃の射程・打球半径＋30％")},
            {"volleyball",new ClubAbility(ClubTrait.Spike,"床打ちスパイク","0.9秒間、相手のジャンプを封じる")},
            {"tennis",new ClubAbility(ClubTrait.Rally,"高速ラリー","自分の強攻撃の待ち時間を0.8秒短縮")},
            {"golf",new ClubAbility(ClubTrait.Backspin,"バックスピン","相手を手前へ最大65引き戻す")},
            {"boxing",new ClubAbility(ClubTrait.Weave,"ウィービング","命中後0.28秒間、直撃をかわす")},
            {"archery",new ClubAbility(ClubTrait.Ember,"火矢","火傷で毎秒4ダメージを2回追加")},
            {"music",new ClubAbility(ClubTrait.Tempo,"アップテンポ","2秒間、小攻撃の出が30％速くなる")},
            {"art",new ClubAbility(ClubTrait.Paint,"絵の具だまり","1.6秒間、相手の移動速度−40％")},
            {"science",new ClubAbility(ClubTrait.Catalyst,"触媒反応","2秒間、相手への直撃ダメージ＋20％")},
            {"shogi",new ClubAbility(ClubTrait.Check,"王手封じ","1.2秒間、相手の強攻撃を封じる")},
            {"handball",new ClubAbility(ClubTrait.Steal,"パスカット","相手のスタミナを24奪い、自分に戻す")},
            {"swimming",new ClubAbility(ClubTrait.Breath,"息継ぎ","自分の最大体力の6％を回復")},
            {"basketball",new ClubAbility(ClubTrait.Rebound,"ハイリバウンド","2秒以内の次のジャンプの初速＋30％")},
            {"badminton",new ClubAbility(ClubTrait.Feather,"速攻プッシュ","次の強攻撃の出が35％速くなる")},
            {"judo",new ClubAbility(ClubTrait.Throw,"一本背負い","命中した相手を高く投げ上げる")},
            {"calligraphy",new ClubAbility(ClubTrait.Ink,"墨封じ","2秒間、相手のスタミナ回復を止める")},
        };
        public static ClubAbility For(string club) => ByClub.TryGetValue(club??"",out var skill)?skill:null;
    }

    public static class ClubTraining
    {
        public const int MaxLevel = 99;
        public const int TrailLevel = 10;
        public const int AbilityLevel = 20;
        public const int MasteryLevel = 50;
        const int BaseCost = 30;
        const int CostIncrease = 3;
        internal const int CurrentGrowthVersion = 3;
        internal const int LegacyXpPerLevel = 30;
        const int MaxLevelSteps = MaxLevel - 1;
        const int OriginalMaxXp = MaxLevelSteps * BaseCost + CostIncrease * MaxLevelSteps * (MaxLevelSteps - 1) / 2;

        public enum GrowthRate { Fastest = 20000, Early = 21000, Standard = 23000, Late = 25000 }

        public readonly struct Growth
        {
            public readonly GrowthRate Rate;
            public readonly int Attack, Defense, Health;
            public Growth(GrowthRate rate, int attack, int defense, int health)
            {
                Rate = rate;
                Attack = attack;
                Defense = defense;
                Health = health;
            }
        }

        static readonly Growth Standard = new Growth(GrowthRate.Standard, 100, 100, 100);
        static readonly Dictionary<string, Growth> ByClub = new Dictionary<string, Growth>
        {
            {"home",        new Growth(GrowthRate.Fastest, 66, 64, 72)},
            {"kendo",       new Growth(GrowthRate.Late, 91,100, 78)},
            {"soccer",      new Growth(GrowthRate.Standard, 96, 72, 91)},
            {"baseball",    new Growth(GrowthRate.Late,100, 78, 86)},
            {"volleyball",  new Growth(GrowthRate.Standard, 86, 74,100)},
            {"tennis",      new Growth(GrowthRate.Early, 88, 87, 86)},
            {"golf",        new Growth(GrowthRate.Late,100, 91, 71)},
            {"boxing",      new Growth(GrowthRate.Early,100, 66, 95)},
            {"archery",     new Growth(GrowthRate.Late, 97, 86, 76)},
            {"music",       new Growth(GrowthRate.Early, 85, 94, 83)},
            {"art",         new Growth(GrowthRate.Early, 75,100, 88)},
            {"science",     new Growth(GrowthRate.Late,100, 88, 70)},
            {"shogi",       new Growth(GrowthRate.Standard, 78,100, 88)},
            {"handball",    new Growth(GrowthRate.Standard, 92, 83, 89)},
            {"swimming",    new Growth(GrowthRate.Early, 76, 82,100)},
            {"basketball",  new Growth(GrowthRate.Standard, 89, 73,100)},
            {"badminton",   new Growth(GrowthRate.Early, 88, 84, 86)},
            {"judo",        new Growth(GrowthRate.Late, 92, 78,100)},
            {"calligraphy", new Growth(GrowthRate.Standard, 82,100, 82)}
        };

        public static Growth For(string club) => club != null && ByClub.TryGetValue(club, out var growth) ? growth : Standard;
        public static string GrowthName(string club)
        {
            switch (For(club).Rate)
            {
                case GrowthRate.Fastest: return "最速";
                case GrowthRate.Early: return "早熟";
                case GrowthRate.Late: return "晩成";
                default: return "標準";
            }
        }

        public static int ClampLevel(int level) => Math.Max(1, Math.Min(MaxLevel, level));
        public static int Cost(int level, string club = null) =>
            level >= MaxLevel ? 0 : TotalXpForLevel(level + 1, club) - TotalXpForLevel(level, club);

        public static int TotalXpForLevel(int level, string club = null) =>
            TotalXpForLevel(level, club, CurrentGrowthVersion);

        static int TotalXpForLevel(int level, string club, int version)
        {
            int steps = ClampLevel(level) - 1;
            if (version == 0) return steps * LegacyXpPerLevel;
            int original = steps * BaseCost + CostIncrease * steps * (steps - 1) / 2;
            if (version < 2) return original;
            var rate = For(club).Rate;
            if (version == 2)
            {
                switch (rate)
                {
                    case GrowthRate.Fastest: return original * 65 / 100;
                    case GrowthRate.Early: return original * 85 / 100;
                    case GrowthRate.Late: return original * 120 / 100;
                    default: return original;
                }
            }
            return (int)((long)original * (int)rate / OriginalMaxXp);
        }

        public static int Level(int xp, string club = null) => Level(xp, club, CurrentGrowthVersion);

        static int Level(int xp, string club, int version)
        {
            int low = 1, high = MaxLevel;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                if (TotalXpForLevel(mid, club, version) <= xp) low = mid;
                else high = mid - 1;
            }
            return low;
        }

        public static int MaxXp(string club) => (int)For(club).Rate;

        internal static int MigrateXp(string club, int oldXp, int version)
        {
            int level = Level(oldXp, club, version);
            int threshold = TotalXpForLevel(level, club);
            if (level == MaxLevel) return threshold;
            int oldThreshold = TotalXpForLevel(level, club, version);
            int oldCost = TotalXpForLevel(level + 1, club, version) - oldThreshold;
            int progress = Math.Max(0, oldXp - oldThreshold);
            return threshold + progress * Cost(level, club) / oldCost;
        }

        public static int Rating(int level) => (ClampLevel(level) - 1) * 999 / (MaxLevel - 1);
        public static int AttackRating(int level, string club) => Rating(level) * For(club).Attack / 100;
        public static int DefenseRating(int level, string club) => Rating(level) * For(club).Defense / 100;
        public static int HealthRating(int level, string club) => Rating(level) * For(club).Health / 100;
        public static float AttackScale(int level, string club = null) => 1 + AttackRating(level, club) / 1800f;
        public static float HealthScale(int level, string club = null) => 1 + HealthRating(level, club) / 1350f;
        public static float DamageScale(int level, string club = null) => 2400f / (2400 + DefenseRating(level, club));
        public static float GuardStaminaScale(int level, string club = null) => 1 + DefenseRating(level, club) / 3000f;
        public static float GuardDrainScale(int level, string club = null) => 3000f / (3000 + DefenseRating(level, club));
        public static float GuardRecovery(int level, string club = null) => .8f * GuardDrainScale(level, club);
    }

    public enum ClubStone { None, White, Bronze, Silver, Gold, Rainbow }

    public static class ClubStones
    {
        public const int ColorCount = 5;
        static readonly string[] names = { "", "白", "銅", "銀", "金", "虹" };
        public static bool Valid(ClubStone color) => color >= ClubStone.White && color <= ClubStone.Rainbow;
        public static string Name(ClubStone color) => color == ClubStone.Rainbow ? "虹色" : names[(int)color];
        public static int Experience(ClubStone color) => color == ClubStone.Rainbow ? 2400 :
            Valid(color) ? 15 << ((int)color - 1) : 0;
        public static ClubStone DrawTier(int roll) => roll < 48 ? ClubStone.White : roll < 78 ? ClubStone.Bronze :
            roll < 93 ? ClubStone.Silver : roll < 99 ? ClubStone.Gold : ClubStone.Rainbow;
    }

    public enum AttributeCard { None, Stun, Wide, Slow, StunGuard, SlowGuard, BurnGuard }
    public enum StatusEffect { Stun, Slow, Burn, Shock }
    public enum CharmSkill { None, Stun, Shock, Burn, Fire, StunResist, ShockResist, BurnResist }

    [Serializable]
    public struct CharmAffix
    {
        public CharmSkill skill;
        public int points;

        public bool Valid => skill >= CharmSkill.Stun && skill <= CharmSkill.BurnResist && points > 0;
        public string Label => Valid ? TrainingCharms.Name(skill) + " +" + points : "";
    }

    [Serializable]
    public struct CharmRoll
    {
        public CharmAffix first, second, third;

        public int Get(CharmSkill skill)
        {
            if (skill == CharmSkill.None) return 0;
            return Math.Max(first.skill == skill ? first.points : 0,
                Math.Max(second.skill == skill ? second.points : 0, third.skill == skill ? third.points : 0));
        }

        public string Summary
        {
            get
            {
                string text = first.Label;
                if (second.Valid) text += "   " + second.Label;
                if (third.Valid) text += "   " + third.Label;
                return text.Trim();
            }
        }

        public CharmRoll Normalize()
        {
            var current = this;
            var clean = new CharmRoll();
            foreach (var affix in new[] { current.first, current.second, current.third })
            {
                if (!affix.Valid || clean.Get(affix.skill)>0) continue;
                var clamped = new CharmAffix { skill=affix.skill, points=Math.Min(10,affix.points) };
                if (!clean.first.Valid) clean.first=clamped;
                else if (!clean.second.Valid) clean.second=clamped;
                else clean.third=clamped;
            }
            return clean;
        }
    }

    [Serializable]
    public sealed class TrainingCharm
    {
        public int id;
        public CharmRoll roll;
    }

    public static class TrainingCharms
    {
        static readonly string[] labels = { "", "スタン", "痺れ", "火傷", "火属性", "スタン耐性", "痺れ耐性", "火傷耐性" };
        public static string Name(CharmSkill skill) => labels[(int)skill];

        public static CharmRoll Roll(Random random, int lap, bool captain)
        {
            lap=Tournament.Clamp(lap);
            int max=lap==4?10:lap*2+1;
            int min=lap==4?5:lap;
            int count=captain?(lap>=3?3:2):(lap>=2 && random.Next(100)<55?2:1);
            var possible=new List<CharmSkill>{CharmSkill.Stun,CharmSkill.Shock,CharmSkill.Burn,CharmSkill.Fire,
                CharmSkill.StunResist,CharmSkill.ShockResist,CharmSkill.BurnResist};
            CharmAffix Draw()
            {
                int index=random.Next(possible.Count);
                var skill=possible[index];
                possible.RemoveAt(index);
                return new CharmAffix { skill=skill, points=random.Next(min,max+1) };
            }
            return new CharmRoll { first=Draw(),second=count>1?Draw():default,third=count>2?Draw():default };
        }
    }

    public static class Tournament
    {
        public const int MaxLap=4;
        static readonly string[] names = { "地区大会", "県大会", "地方大会", "全国大会" };
        public static int Clamp(int lap) => Math.Max(1, Math.Min(MaxLap,lap));
        public static string Name(int lap) => names[Clamp(lap)-1];

        public static ClubStone DropStone(Random random,int lap,int match,bool captain)
        {
            int roll=random.Next(100);
            int progress=match/3;
            switch(Clamp(lap))
            {
                case 1: return roll<12+progress*6+(captain?24:0)?ClubStone.Bronze:ClubStone.White;
                case 2: return roll<12+progress*4+(captain?14:0)?ClubStone.Silver:ClubStone.Bronze;
                case 3: return roll<55+progress*5+(captain?20:0)?ClubStone.Silver:ClubStone.Bronze;
                default: return match==School.Total-1 || roll<15+progress*5+(captain?22:0)?ClubStone.Gold:ClubStone.Silver;
            }
        }
    }

    [Serializable]
    public struct CardLoadout
    {
        public AttributeCard attack, defense;
        public CharmRoll charm;
    }

    public static class AttributeCards
    {
        static readonly string[] names = { "", "衝撃", "広域", "鈍足", "衝撃耐性", "鈍足耐性", "火傷耐性" };
        static readonly string[] descriptions = { "", "強攻撃の命中で硬直＋0.28秒", "強攻撃の射程と範囲＋20％",
            "強攻撃の命中で移動速度−30％（1.6秒）", "追加スタンと雷鳴に耐性", "鈍足と絵の具だまりに耐性", "火矢の継続ダメージに耐性" };
        public static bool IsAttack(AttributeCard card) => card >= AttributeCard.Stun && card <= AttributeCard.Slow;
        public static bool IsDefense(AttributeCard card) => card >= AttributeCard.StunGuard && card <= AttributeCard.BurnGuard;
        public static string Name(AttributeCard card) => names[(int)card];
        public static string Description(AttributeCard card) => descriptions[(int)card];

        public static float Resistance(StatusEffect effect, Fighter source, Fighter target)
        {
            AttributeCard guard = effect == StatusEffect.Stun ? AttributeCard.StunGuard :
                effect == StatusEffect.Slow ? AttributeCard.SlowGuard :
                effect == StatusEffect.Burn ? AttributeCard.BurnGuard : AttributeCard.None;
            CharmSkill resistance = effect == StatusEffect.Stun ? CharmSkill.StunResist :
                effect == StatusEffect.Burn ? CharmSkill.BurnResist :
                effect == StatusEffect.Shock ? CharmSkill.ShockResist : CharmSkill.None;
            int edge = 4 * (target.Level - source.Level) + 2 * (target.Club.GuardRating - source.Club.PowerRating);
            float baseResistance = edge / 100f;
            if (guard!=AttributeCard.None && target.Cards.defense==guard) return Clamp(Math.Max(.5f,1+baseResistance));
            float charm=target.Cards.charm.Get(resistance)*.10f;
            return Clamp(charm+baseResistance);
        }

        static float Clamp(float amount) => Math.Min(1, Math.Max(0, amount));
    }

    public struct LeagueReward
    {
        public ClubStone Color;
        public int Count;
        public AttributeCard Card;
        public TrainingCharm Charm;
    }

    public sealed class School
    {
        public readonly string Name, Region, Motto, ChapterName;
        public readonly StageId Stage;
        public readonly string[] Team, Students;
        School(string name, string region, string chapter, string motto, StageId stage, string team, string students)
        {
            Name=name; Region=region; ChapterName=chapter; Motto=motto; Stage=stage;
            Team=team.Split(' '); Students=students.Split(' ');
        }

        public ClubDefinition Enemy(int slot)
        {
            var opponent = Catalog.Get(Team[slot]).Copy();
            opponent.HomeStage = Stage;
            return opponent;
        }
        public const int StudentsPerSchool=3;
        public static readonly School[] Tour={
            new School("朝陽学園","朝陽","校庭の章","放課後の校庭から、全国への一歩を。",StageId.Ground,"home soccer baseball","風見 渚 朝倉"),
            new School("潮風高校","潮風","体育館の章","海沿いの体育館に、速攻の名手が集う。",StageId.Gym,"swimming handball volleyball","水瀬 波多野 湊"),
            new School("白樺学院","白樺","屋外コートの章","静かな山間のコートを貫く一打。",StageId.Ground,"badminton golf tennis","羽柴 芝崎 白石"),
            new School("彩音芸術高校","彩音","茶道部の章","茶道部が会場を開く教室で、軽音・美術・書道の三人と勝負。",StageId.Classroom,"music art calligraphy","音羽 彩原 墨田"),
            new School("星見学舎","星見","教室の章","一手の読みで流れを変える知略の学校。",StageId.Classroom,"science archery shogi","星野 弓月 桂木"),
            new School("武蔵館高校","武蔵館","武道の章","礼に始まり、気迫の一撃で決める。",StageId.Gym,"boxing judo kendo","拳崎 嘉納 剣持"),
            new School("天冠大附属","天冠","全国決勝の章","歴代主将を越え、最後のコートへ。",StageId.Gym,"baseball soccer basketball","真田 一ノ瀬 天城")
        };
        public static readonly string[] Challenges={
            "最後の一球まで、朝陽の試合は終わらない！","この潮風に乗れるなら、ついてきて！","白樺のコートで、私のサーブを返せる？",
            "最後の一筆に、私たちのすべてを込める。","盤面は整った。次の一手を見せてもらおう。","正面から来い。礼を尽くして応じよう。","このリングで、日本一を決めよう。"};
        public static readonly string[] Farewells={
            "朝倉「完敗だ。地区代表の背中、見送らせてくれ！」","湊「その勢いなら、海の向こうにも届くよ！」","白石「決勝の舞台でも、その一打を忘れないで。」",
            "墨田「最高の一筆だった。次の舞台は君のものだ。」","桂木「参りました。この先の一手は君に託そう。」","剣持「見事。武蔵館の分まで、胸を張って行け。」","天城「今日から、全国の目標は君たちだ。」"};
        public static int Total => Tour.Length*StudentsPerSchool;
        public struct CpuProfile
        {
            public int Judgment, Attack, Control;
            public int Strategy => 1 + (Judgment - 1) * 6 / 9;
        }

        public static CpuProfile Profile(int match, int lap)
        {
            match = Math.Max(0, Math.Min(Total - 1, match));
            int school = match / StudentsPerSchool, slot = match % StudentsPerSchool;
            int boss = slot == 2 ? 1 : 0;
            int tier = Math.Min(3, Tournament.Clamp(lap));
            if (tier == 1 && school == 0)
                return new CpuProfile { Judgment = 1, Attack = 1, Control = 1 };
            int judgment = tier == 1 ? 2 + (school - 1) / 2 + boss * 3 :
                tier == 2 ? 4 + school / 2 + boss * 2 : 8 + school / 5 + boss;
            int attack = tier == 1 ? 3 + school + slot + boss * 9 :
                tier == 2 ? 12 + school + slot + boss * 6 : 23 + school / 2 + slot + boss * 2;
            int control = tier == 1 ? 2 + school + slot + boss * 10 :
                tier == 2 ? 12 + school + slot * 2 + boss * 5 : 22 + school / 2 + slot * 2 + boss;
            return new CpuProfile { Judgment = judgment, Attack = attack, Control = control };
        }

        public static int CpuLevel(int match, int lap=1) => Profile(match, lap).Strategy;
        public static bool HasBossBonus(int match, int lap) =>
            match % StudentsPerSchool == 2 && (lap > 1 || match >= StudentsPerSchool);

        public static int OpponentLevel(int match, int lap=1)
        {
            int boss=match%StudentsPerSchool==2?1:0;
            switch (Tournament.Clamp(lap))
            {
                case 1: return match < 3 ? 1+match/2 : 2+match;
                case 2: return 24+match+boss;
                case 3: return 48+match+boss;
                default: return 74+match*4/5;
            }
        }

        static readonly AttributeCard[] schoolCards = {
            AttributeCard.Stun, AttributeCard.StunGuard, AttributeCard.Wide, AttributeCard.Slow,
            AttributeCard.SlowGuard, AttributeCard.BurnGuard, AttributeCard.Wide
        };

        public static AttributeCard CardDrop(int match) => schoolCards[match / StudentsPerSchool];

        public static CardLoadout OpponentCards(int match, int lap)
        {
            if (lap <= 1 || match % StudentsPerSchool != 2) return default;
            var card = CardDrop(match);
            return AttributeCards.IsAttack(card) ? new CardLoadout { attack = card } : new CardLoadout { defense = card };
        }

        public static string CaptainClub(int school)=>Tour[school].Team[2];
        public static string CaptainName(int school)=>Tour[school].Students[2];
    }

    [Serializable]
    public sealed class ClubProgress
    {
        public string club;
        public int xp;
        public CardLoadout cards;
        public int charmId;
    }

    [Serializable]
    public sealed class LegacyLeagueSave
    {
        [Serializable]
        public sealed class Stack
        {
            public string id;
            public int level = 1, extras;
        }

        public int lesson, cleared, tickets, lap = 1, captain = -1;
        public string club;
        public List<int> recruits;
        public List<Stack> stacks;
        public List<string> owned;
    }

    [Serializable]
    public sealed class LeagueSave
    {
        public int lesson, cleared, tickets, lap = 1;
        public int captain = -1;
        public string club = "home";
        public int storyVersion;
        public List<string> unlockedClubs = new List<string> { "home" };
        public int chapterSchool = -1, chapterNext;
        public string chapterClub;
        public bool chapterLost;
        public int ChapterMatch => chapterSchool < 0 ? -1 : chapterSchool * School.StudentsPerSchool + chapterNext;
        public bool IsUnlocked(string id) => id != null && unlockedClubs.Contains(id);
        public bool ChapterOpen(int school) => school >= 0 && school < School.Tour.Length && school * School.StudentsPerSchool <= cleared;
        public bool CanFight(int match) => match >= 0 && match == ChapterMatch && !chapterLost;
        public List<int> recruits = new List<int>();
        public List<ClubProgress> training = new List<ClubProgress>();
        public int reserveXp; // v2 migration input. Cleared after conversion.
        public int growthVersion;
        public int[] stones = new int[ClubStones.ColorCount];
        public List<string> stonePurchaseTransactions = new List<string>();
        public List<AttributeCard> unlockedCards = new List<AttributeCard>();
        public List<TrainingCharm> charms = new List<TrainingCharm>();
        public int nextCharmId=1;

        static bool IsClub(string id) => ClubAbility.For(id) != null;

        public void Normalize()
        {
            lesson = Math.Max(0, Math.Min(5, lesson));
            cleared = Math.Max(0, Math.Min(School.Total, cleared));
            tickets = Math.Max(0, tickets);
            if (lap>Tournament.MaxLap)
            {
                cleared=School.Total;
                EndAttempt();
            }
            lap=Tournament.Clamp(lap);
            if (!IsClub(club)) club = "home";
            if (recruits == null) recruits = new List<int>();
            var known = new HashSet<int>();
            recruits.RemoveAll(i => i < 0 || i >= School.Tour.Length || !known.Add(i));
            int earned = lap > 1 ? School.Tour.Length : cleared / School.StudentsPerSchool;
            for (int i = 0; i < earned; i++) if (!recruits.Contains(i)) recruits.Add(i);
            if (!recruits.Contains(captain) || School.CaptainClub(captain) != club) captain = -1;

            NormalizeStory();

            if (stonePurchaseTransactions == null) stonePurchaseTransactions = new List<string>();
            if (stones == null) stones = new int[ClubStones.ColorCount];
            if (stones.Length != ClubStones.ColorCount) Array.Resize(ref stones, ClubStones.ColorCount);
            for (int i = 0; i < stones.Length; i++) stones[i] = Math.Max(0, stones[i]);
            if (unlockedCards == null) unlockedCards = new List<AttributeCard>();
            var cardsSeen = new HashSet<AttributeCard>();
            unlockedCards.RemoveAll(card => !(AttributeCards.IsAttack(card) || AttributeCards.IsDefense(card)) || !cardsSeen.Add(card));

            if (charms==null) charms=new List<TrainingCharm>();
            var charmIds=new HashSet<int>();
            charms.RemoveAll(charm =>
            {
                if (charm==null || charm.id<=0 || !charmIds.Add(charm.id)) return true;
                charm.roll=charm.roll.Normalize();
                return !charm.roll.first.Valid;
            });
            nextCharmId=Math.Max(1,nextCharmId);
            foreach (var charm in charms)
                nextCharmId=Math.Max(nextCharmId,charm.id==int.MaxValue?int.MaxValue:charm.id+1);

            int savedGrowthVersion = growthVersion;
            if (savedGrowthVersion == 0) ConvertSharedExperience(Math.Max(0, reserveXp));
            reserveXp = 0;
            growthVersion = Math.Max(growthVersion, ClubTraining.CurrentGrowthVersion);
            if (training == null) training = new List<ClubProgress>();
            var best = new Dictionary<string, ClubProgress>();
            training.RemoveAll(entry =>
            {
                if (entry == null || !IsClub(entry.club)) return true;
                int xp = savedGrowthVersion < ClubTraining.CurrentGrowthVersion
                    ? ClubTraining.MigrateXp(entry.club, entry.xp, savedGrowthVersion)
                    : entry.xp;
                entry.xp = Math.Max(0, Math.Min(ClubTraining.MaxXp(entry.club), xp));
                if (!AttributeCards.IsAttack(entry.cards.attack) || !unlockedCards.Contains(entry.cards.attack))
                    entry.cards.attack = AttributeCard.None;
                if (!AttributeCards.IsDefense(entry.cards.defense) || !unlockedCards.Contains(entry.cards.defense))
                    entry.cards.defense = AttributeCard.None;
                if (FindCharm(entry.charmId)==null) entry.charmId=0;
                entry.cards.charm=default;
                if (best.TryGetValue(entry.club, out var current))
                {
                    if (entry.xp > current.xp) { current.xp = entry.xp; current.cards = entry.cards; current.charmId=entry.charmId; }
                    return true;
                }
                best.Add(entry.club, entry);
                return false;
            });
        }

        void NormalizeStory()
        {
            if (unlockedClubs == null) unlockedClubs = new List<string>();
            var seen = new HashSet<string>();
            unlockedClubs.RemoveAll(id => !IsClub(id) || !seen.Add(id));
            Unlock("home");
            int formerProgress = cleared;
            int earned = lap > 1 ? School.Total : formerProgress;
            for (int match = 0; match < earned; match++) Unlock(School.Tour[match / 3].Team[match % 3]);
            foreach (int school in recruits) Unlock(School.CaptainClub(school));

            cleared -= cleared % School.StudentsPerSchool;
            if (!IsUnlocked(club)) { club = "home"; captain = -1; }
            if (storyVersion == 0)
            {
                chapterNext = formerProgress % School.StudentsPerSchool;
                chapterSchool = chapterNext > 0 ? formerProgress / School.StudentsPerSchool : -1;
                chapterClub = chapterNext > 0 ? club : null;
                chapterLost = false;
                storyVersion = 1;
            }
            if (!ChapterOpen(chapterSchool) || !IsUnlocked(chapterClub) ||
                chapterNext < 0 || chapterNext >= School.StudentsPerSchool)
                EndAttempt();
            else
            {
                for (int i = 0; i < chapterNext; i++) Unlock(School.Tour[chapterSchool].Team[i]);
            }
        }

        void Unlock(string id)
        {
            if (!unlockedClubs.Contains(id)) unlockedClubs.Add(id);
        }

        public bool BeginChapter(int school, string fighter)
        {
            if (lesson < 5 || !ChapterOpen(school) || !IsUnlocked(fighter)) return false;
            chapterSchool = school;
            chapterNext = 0;
            chapterClub = fighter;
            chapterLost = false;
            club = fighter;
            if (captain >= 0 && School.CaptainClub(captain) != club) captain = -1;
            return true;
        }

        public bool Lose(int match)
        {
            if (!CanFight(match)) return false;
            chapterLost = true;
            return true;
        }

        public bool ContinueChapter(int match, bool rewardEarned)
        {
            if (!rewardEarned || !chapterLost || match != ChapterMatch) return false;
            chapterLost = false;
            return true;
        }

        public void EndAttempt()
        {
            chapterSchool = -1;
            chapterNext = 0;
            chapterClub = null;
            chapterLost = false;
        }

        void ConvertSharedExperience(long amount)
        {
            // Round any remainder up so every point of legacy shared XP is usable.
            amount = (amount + 14) / 15 * 15;
            for (int i = (int)ClubStone.Gold; i > 0 && amount > 0; i--)
            {
                var color = (ClubStone)i;
                int value = ClubStones.Experience(color);
                CreditStones(color, (int)Math.Min(int.MaxValue, amount / value));
                amount %= value;
            }
        }

        public static LeagueSave Migrate(LegacyLeagueSave legacy)
        {
            var save = new LeagueSave
            {
                lesson = legacy.lesson, cleared = legacy.cleared, tickets = legacy.tickets,
                lap = legacy.lap, captain = legacy.captain, club = legacy.club,
                recruits = legacy.recruits == null ? null : new List<int>(legacy.recruits)
            };
            save.Normalize();
            var items = new Dictionary<string, LegacyLeagueSave.Stack>();
            if (legacy.owned != null)
                foreach (string id in legacy.owned)
                    if (!string.IsNullOrEmpty(id)) items[id] = new LegacyLeagueSave.Stack { id = id };
            if (legacy.stacks != null)
                foreach (var item in legacy.stacks)
                    if (item != null && !string.IsNullOrEmpty(item.id) &&
                        (!items.TryGetValue(item.id, out var seen) || item.level > seen.level || item.extras > seen.extras))
                        items[item.id] = item;

            long shared = 0;
            var trained = new Dictionary<string, int>();
            int[] tierLevels = { 0, 1, 6, 13, 18, 25 };
            foreach (var item in items.Values)
            {
                int dot = item.id.LastIndexOf('.');
                if (dot <= 0 || !int.TryParse(item.id.Substring(dot + 1), out int tier) || tier < 1 || tier > 5)
                    continue;
                string family = item.id.Substring(0, dot);
                string id = family.Length > 2 ? family.Substring(0, family.Length - 2) : "";
                int extraLevels = (ClubTraining.ClampLevel(item.level) - 1) * 74 / 98;
                int material = 15 << (tier - 1);
                if (family.EndsWith("-w", StringComparison.Ordinal) && IsClub(id))
                {
                    int targetXp = (tierLevels[tier] - 1 + extraLevels) * ClubTraining.LegacyXpPerLevel;
                    trained.TryGetValue(id, out int current);
                    trained[id] = Math.Max(current, targetXp);
                    shared += Math.Min(current, targetXp);
                }
                else if ((family.EndsWith("-u", StringComparison.Ordinal) && IsClub(id)) ||
                         family == "gym" || family == "tank" || family == "shorts" || family == "track" || family == "wrap")
                    shared += (tier - 1L + extraLevels) * material;
                else continue;
                shared += (long)Math.Max(0, item.extras) * material;
            }
            foreach (var item in trained) save.AddExperience(item.Key, ClubTraining.MigrateXp(item.Key, item.Value, 0));
            save.ConvertSharedExperience(Math.Min(int.MaxValue, shared));
            return save;
        }

        public int Experience(string id) => training.Find(entry => entry.club == id)?.xp ?? 0;
        public int LevelOf(string id) => ClubTraining.Level(Experience(id), id);

        int AddExperience(string id, int amount)
        {
            if (amount <= 0 || !IsClub(id)) return 0;
            var entry=GetProgress(id);
            int added = Math.Min(amount, ClubTraining.MaxXp(id) - entry.xp);
            entry.xp += added;
            return added;
        }

        public TrainingCharm FindCharm(int id) => id>0 ? charms.Find(charm => charm.id==id) : null;
        public int CharmFor(string id) => training.Find(entry => entry.club==id)?.charmId ?? 0;

        public bool SetCharm(string id,int charmId)
        {
            if (!IsUnlocked(id) || (charmId!=0 && FindCharm(charmId)==null)) return false;
            GetProgress(id).charmId=charmId;
            return true;
        }

        public CardLoadout CardsFor(string id)
        {
            var entry=training.Find(row => row.club==id);
            if (entry==null) return default;
            var cards=entry.cards;
            cards.charm=FindCharm(entry.charmId)?.roll ?? default;
            return cards;
        }

        ClubProgress GetProgress(string id)
        {
            var entry=training.Find(row => row.club==id);
            if (entry!=null) return entry;
            entry=new ClubProgress { club=id };
            training.Add(entry);
            return entry;
        }

        public bool SetCard(string id, bool defensive, AttributeCard card)
        {
            if (!IsClub(id) || (card != AttributeCard.None &&
                (!(defensive ? AttributeCards.IsDefense(card) : AttributeCards.IsAttack(card)) || !unlockedCards.Contains(card))))
                return false;
            var entry=GetProgress(id);
            if (defensive) entry.cards.defense=card;
            else entry.cards.attack=card;
            return true;
        }

        public int StoneCount(ClubStone color) => ClubStones.Valid(color) ? stones[(int)color - 1] : 0;

        public int CreditStones(ClubStone color, int quantity)
        {
            if (!ClubStones.Valid(color) || quantity <= 0) return 0;
            int index = (int)color - 1;
            int added = Math.Min(quantity, int.MaxValue - stones[index]);
            stones[index] += added;
            return added;
        }

        public bool CreditStonePurchase(string transaction, ClubStone color, int quantity, out int added)
        {
            added = 0;
            if (!ulong.TryParse(transaction, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ulong id) ||
                !ClubStones.Valid(color) || quantity <= 0) return false;
            transaction = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (stonePurchaseTransactions.Contains(transaction)) return true;
            if (quantity > int.MaxValue - StoneCount(color)) return false;
            added = CreditStones(color, quantity);
            stonePurchaseTransactions.Add(transaction);
            return true;
        }

        public int FusionLimit(string id, ClubStone color)
        {
            if (!IsClub(id) || !ClubStones.Valid(color)) return 0;
            int value = ClubStones.Experience(color);
            int remaining = ClubTraining.MaxXp(id) - Experience(id);
            return Math.Min(StoneCount(color), (remaining + value - 1) / value);
        }

        public int Fuse(string id, ClubStone color, int quantity)
        {
            int used = Math.Min(quantity, FusionLimit(id, color));
            if (used <= 0) return 0;
            AddExperience(id, used * ClubStones.Experience(color));
            stones[(int)color - 1] -= used;
            return used;
        }

        public int RewardTickets => Math.Min(3, Math.Max(1, lap));

        public bool NextLap()
        {
            if (cleared != School.Total || lap >= Tournament.MaxLap) return false;
            lap++;
            cleared = 0;
            EndAttempt();
            return true;
        }

        public bool CompleteLesson(int step)
        {
            if (step != lesson || lesson >= 5) return false;
            if (++lesson == 5)
            {
                tickets = (int)Math.Min(int.MaxValue, tickets + 1L);
                CreditStones(ClubStone.White, 2);
            }
            return true;
        }

        public LeagueReward Win(int match, Random random)
        {
            if (lesson < 5 || !CanFight(match)) return default;
            bool captainMatch = match % School.StudentsPerSchool == 2;
            var color=Tournament.DropStone(random,lap,match,captainMatch);
            int count=CreditStones(color,(captainMatch?3:2)+Math.Min(3,lap-1));
            TrainingCharm charm=null;
            if (nextCharmId<int.MaxValue && (captainMatch || random.Next(100)<12+lap*5))
            {
                charm=new TrainingCharm { id=nextCharmId++,roll=TrainingCharms.Roll(random,lap,captainMatch) };
                charms.Add(charm);
            }

            var card = School.CardDrop(match);
            // The school captain guarantees the school's card, including on a replay.
            if (unlockedCards.Contains(card) || (!captainMatch && random.Next(100) >= 14)) card = AttributeCard.None;
            else unlockedCards.Add(card);
            tickets = (int)Math.Min(int.MaxValue, tickets + (long)RewardTickets);
            Unlock(School.Tour[chapterSchool].Team[chapterNext]);
            chapterNext++;
            if (captainMatch)
            {
                cleared = Math.Max(cleared, (chapterSchool + 1) * School.StudentsPerSchool);
                if (lap == 1 && !recruits.Contains(chapterSchool)) recruits.Add(chapterSchool);
                EndAttempt();
            }
            return new LeagueReward { Color=color, Count=count, Card=card, Charm=charm };
        }

        public ClubStone Pull(Random random)
        {
            if (tickets <= 0) return ClubStone.None;
            ClubStone color = ClubStones.DrawTier(random.Next(100));
            if (CreditStones(color, 1) == 0) return ClubStone.None;
            tickets--;
            return color;
        }
    }
}
