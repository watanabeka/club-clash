using System.Collections.Generic;

namespace ClubClash
{
    // Sheet cells are stable: each is an original two-tone club emblem.
    public sealed class ClubSignature
    {
        public readonly string Name;
        public readonly int Emblem;
        public readonly LightPath Stroke;
        public readonly float Lean, Lift;

        ClubSignature(string name, int emblem, LightPath stroke, float lean, float lift)
        { Name = name; Emblem = emblem; Stroke = stroke; Lean = lean; Lift = lift; }

        static readonly Dictionary<string, ClubSignature> moves = new Dictionary<string, ClubSignature>
        {
            { "home", new ClubSignature("終鈴ダッシュ", 0, LightPath.Drive, -8, 0) },
            { "kendo", new ClubSignature("紫電一閃", 1, LightPath.Jab, -12, 2) },
            { "soccer", new ClubSignature("流星ボレー", 2, LightPath.Rise, 9, 6) },
            { "baseball", new ClubSignature("九回裏の剛速球", 3, LightPath.Drive, -11, 1) },
            { "volleyball", new ClubSignature("天頂サーブ", 4, LightPath.Drop, -6, 15) },
            { "tennis", new ClubSignature("彗星エース", 5, LightPath.Drop, -13, 8) },
            { "golf", new ClubSignature("暁のドライバー", 6, LightPath.Rise, 12, 0) },
            { "boxing", new ClubSignature("閃光クロス", 7, LightPath.Drive, -14, 0) },
            { "archery", new ClubSignature("月影一矢", 8, LightPath.Jab, 5, 0) },
            { "music", new ClubSignature("放課後アンコール", 9, LightPath.Sweep, -9, 3) },
            { "art", new ClubSignature("極彩パレット", 10, LightPath.Sweep, 7, 1) },
            { "science", new ClubSignature("星雲フラスコ", 11, LightPath.Rise, -8, 5) },
            { "shogi", new ClubSignature("龍王詰め", 12, LightPath.Jab, -6, 0) },
            { "handball", new ClubSignature("雷鳴シュート", 13, LightPath.Drop, -10, 11) },
            { "swimming", new ClubSignature("蒼海ドルフィン", 14, LightPath.Drive, -12, 3) },
            { "basketball", new ClubSignature("三日月アーチ", 15, LightPath.Rise, 5, 12) },
            { "badminton", new ClubSignature("白羽旋風", 16, LightPath.Drop, -11, 13) },
            { "judo", new ClubSignature("畳返し", 17, LightPath.Sweep, -10, 0) },
            { "calligraphy", new ClubSignature("墨龍一筆", 18, LightPath.Sweep, 9, 2) }
        };

        public static ClubSignature For(string id) =>
            id != null && moves.TryGetValue(id, out var move) ? move : moves["home"];
    }
}
