using System.Collections.Generic;

namespace ClubClash
{
    public enum LightPath { Jab, Drive, Sweep, Rise, Drop }
    public enum Footwork { Set, Bounce, Stride, Sway }

    // Heights are measured from the fighter's feet. The six painted light frames
    // are three windup/contact pairs; air attacks borrow a matching contact pose.
    public sealed class ClubMotion
    {
        struct Strike
        {
            public readonly string Name;
            public readonly LightPath Path;
            public readonly int Height;
            public Strike(string name, LightPath path, int height)
            { Name = name; Path = path; Height = height; }
        }

        public readonly Footwork Steps;
        public readonly float Beat;
        public readonly int AirPose;
        readonly Strike first, second, third, air;
        readonly string strongName;

        ClubMotion(Footwork steps, float beat, int airPose, Strike first, Strike second,
            Strike third, Strike air, string strongName)
        {
            Steps = steps; Beat = beat; AirPose = airPose;
            this.first = first; this.second = second; this.third = third;
            this.air = air; this.strongName = strongName;
        }

        static Strike Jab(string name, int height) => new Strike(name, LightPath.Jab, height);
        static Strike Drive(string name, int height) => new Strike(name, LightPath.Drive, height);
        static Strike Sweep(string name, int height) => new Strike(name, LightPath.Sweep, height);
        static Strike Rise(string name, int height) => new Strike(name, LightPath.Rise, height);
        static Strike Drop(string name, int height) => new Strike(name, LightPath.Drop, height);

        static readonly Dictionary<string, ClubMotion> styles = new Dictionary<string, ClubMotion>
        {
            { "home", new ClubMotion(Footwork.Stride, .68f, 13, Jab("通学ジャブ", 112), Drive("前蹴り", 88),
                Drive("駆け込みパンチ", 119), Drop("飛び蹴り", 58), "自転車突進") },
            { "kendo", new ClubMotion(Footwork.Set, .68f, 11, Drop("面打ち", 133), Jab("正面突き", 115),
                Rise("切り返し", 126), Drop("跳び面", 86), "踏み込み突き") },
            { "soccer", new ClubMotion(Footwork.Stride, .39f, 15, Rise("インステップ", 101), Sweep("スライディング", 44),
                Rise("ハイキック", 136), Drive("ジャンピングボレー", 65), "ドライブシュート") },
            { "baseball", new ClubMotion(Footwork.Set, .54f, 15, Jab("バント", 106), Sweep("レベルスイング", 98),
                Rise("アッパースイング", 129), Sweep("空中スイング", 75), "全力投球") },
            { "volleyball", new ClubMotion(Footwork.Bounce, .41f, 13, Jab("片手プッシュ", 114), Drive("胸元プッシュ", 101),
                Rise("トスアップ", 133), Drop("空中プッシュ", 76), "ジャンプサーブ") },
            { "tennis", new ClubMotion(Footwork.Bounce, .42f, 13, Jab("ボレー", 113), Sweep("バックハンド", 93),
                Rise("トップスピン", 124), Drive("跳びボレー", 75), "フラットサーブ") },
            { "golf", new ClubMotion(Footwork.Set, .80f, 13, Sweep("チップショット", 55), Drive("ライン出し", 86),
                Rise("フルスイング", 123), Drop("空中チップ", 58), "弾丸ライナー") },
            { "boxing", new ClubMotion(Footwork.Bounce, .33f, 15, Jab("ジャブ", 124), Drive("ストレート", 121),
                Rise("ボディアッパー", 87), Drop("跳び込みフック", 65), "全力クロス") },
            { "archery", new ClubMotion(Footwork.Set, .84f, 11, Rise("弓払い", 98), Sweep("胴払い", 80),
                Rise("弓返し", 132), Drop("弓落とし", 72), "一文字射ち") },
            { "music", new ClubMotion(Footwork.Sway, .36f, 15, Sweep("カッティング", 107), Drive("ネック突き", 106),
                Drop("ダウンストローク", 119), Drop("ダイブコード", 72), "爆音コード") },
            { "art", new ClubMotion(Footwork.Sway, .55f, 13, Jab("筆先タッチ", 110), Sweep("横塗り", 81),
                Drop("大筆払い", 115), Sweep("空中一筆", 64), "絵の具バースト") },
            { "science", new ClubMotion(Footwork.Set, .76f, 11, Jab("試薬タッチ", 100), Drive("フラスコ突き", 108),
                Rise("攪拌アッパー", 131), Drop("飛沫タッチ", 65), "毒霧フラスコ") },
            { "shogi", new ClubMotion(Footwork.Set, .89f, 15, Jab("扇先突き", 105), Rise("扇返し", 126),
                Drive("踏み込み払い", 94), Sweep("跳ね扇", 70), "飛車打ち") },
            { "handball", new ClubMotion(Footwork.Stride, .40f, 15, Jab("ボールタッチ", 113), Drive("ステップイン", 102),
                Rise("振り上げタッチ", 123), Drop("跳び込みタッチ", 74), "ジャンプシュート") },
            { "swimming", new ClubMotion(Footwork.Sway, .49f, 13, Jab("クロール", 112), Drop("バタフライ", 69),
                Rise("背泳ぎリーチ", 132), Drop("飛び込みストローク", 57), "ドルフィンウェーブ") },
            { "basketball", new ClubMotion(Footwork.Bounce, .35f, 15, Jab("ボールジャブ", 109), Drive("チェストプッシュ", 96),
                Rise("レイアップ", 136), Drop("ダンクタッチ", 83), "ロングシュート") },
            { "badminton", new ClubMotion(Footwork.Bounce, .38f, 13, Jab("ヘアピン", 109), Drive("ドライブ", 96),
                Rise("ロブ", 133), Drop("空中スマッシュ", 73), "弾丸スマッシュ") },
            { "judo", new ClubMotion(Footwork.Set, .46f, 15, Jab("襟取り", 120), Drive("引き手崩し", 106),
                Sweep("足払い", 44), Drop("跳び込み崩し", 60), "踏み込み投げ") },
            { "calligraphy", new ClubMotion(Footwork.Sway, .70f, 15, Jab("点打ち", 105), Sweep("横一文字", 80),
                Drop("払い筆", 111), Drop("空中はらい", 63), "墨しぶき") }
        };

        public static ClubMotion For(string id) =>
            id != null && styles.TryGetValue(id, out var motion) ? motion : styles["home"];

        public void ApplyGroundMoves(ClubDefinition club)
        {
            Apply(club.LightMoves[0], first, false);
            Apply(club.LightMoves[1], second, false);
            Apply(club.LightMoves[2], third, false);
            club.StrongMove.Name = strongName;
        }

        public static void ApplyAirLight(string id, MoveDefinition move) => Apply(move, For(id).air, true);

        static void Apply(MoveDefinition move, Strike strike, bool airborne)
        {
            move.Name = strike.Name;
            move.Path = strike.Path;
            int halfBand = airborne ? 50 : 47;
            move.Low = System.Math.Max(10, strike.Height - halfBand);
            move.High = System.Math.Min(airborne ? 145 : 170, strike.Height + halfBand);
        }
    }
}
