using UnityEngine;

namespace ClubClash
{
    // Local, facing-relative key points in the impact illustration. Each path is
    // also used to animate the team motif behind the winner during the final hold.
    public sealed class ClubFinale
    {
        public readonly string Pose;
        public readonly int Ready, Accent, Hold;
        public readonly float Lean, Hop, Travel;
        public readonly Vector2[] Path;
        ClubFinale(string pose,int ready,int accent,int hold,float lean,float hop,float travel,params int[] xy)
        {
            Pose=pose;Ready=ready;Accent=accent;Hold=hold;Lean=lean;Hop=hop;Travel=travel;
            Path=new Vector2[xy.Length/2];for(int i=0;i<Path.Length;i++)Path[i]=new Vector2(xy[2*i],xy[2*i+1]);
        }
        static readonly ClubFinale[] book={
            new ClubFinale("終鈴の駆け抜け",2,5,21,-10,13,38,-145,-35,-70,-35,-48,-6,10,-6,35,24,150,24),
            new ClubFinale("残心の一礼",17,8,0,-14,0,-8,-140,-62,125,76,12,28,82,87,-42,8),
            new ClubFinale("勝利の膝スライド",6,13,21,-19,21,35,-140,-32,-64,31,0,50,63,32,125,-30,156,44),
            new ClubFinale("逆転のバット掲げ",16,18,22,12,5,-8,0,-55,82,4,0,76,-82,4,0,-55),
            new ClubFinale("ネット際のガッツポーズ",6,17,22,-8,39,8,-105,-45,-60,42,-13,85,10,54,75,-46,113,-28),
            new ClubFinale("エースのラケット礼",14,17,21,16,8,-12,-138,62,-54,16,-8,-48,25,18,115,52),
            new ClubFinale("余韻のフォロースルー",16,17,18,14,0,6,-113,-42,-68,22,0,70,60,67,110,39,146,-14),
            new ClubFinale("両拳のビクトリー",8,13,22,-9,16,0,-95,-43,-24,51,5,-17,52,75,86,16,131,49),
            new ClubFinale("弓を収める残身",16,17,0,4,0,-5,-157,8,128,8,69,45,128,8,72,-31),
            new ClubFinale("アンコールの指揮",11,17,22,12,9,8,-126,-20,-91,48,-57,-7,-19,62,24,0,67,66,114,18),
            new ClubFinale("パレットを掲げる",14,15,22,-11,7,-3,-129,1,-98,48,-52,22,-6,63,37,29,83,48,126,-10),
            new ClubFinale("フラスコの乾杯",10,16,21,9,8,0,-86,0,-31,51,65,32,86,-16,16,-47,-86,0,55,52),
            new ClubFinale("棋士の一礼",8,10,0,-23,0,-3,-73,-42,-56,38,0,76,57,38,75,-42,-73,-42),
            new ClubFinale("片腕の勝利宣言",6,17,21,-12,29,18,-130,65,-53,35,-72,0,12,18,-9,-20,106,-43),
            new ClubFinale("ドルフィンの跳躍",7,13,22,-16,42,26,-138,-25,-93,31,-52,40,-13,-10,26,-36,73,14,127,39),
            new ClubFinale("リングへ指差し",6,17,22,6,33,6,-125,-44,-85,25,-28,77,30,80,83,38,101,-28,67,-8),
            new ClubFinale("白羽のラケット回し",14,17,22,19,18,4,-105,55,-54,47,25,-17,66,-31,95,-22,77,19,11,62),
            new ClubFinale("畳に響く礼",8,12,0,-28,0,-6,-131,-31,0,-53,122,-24,46,27,-74,41,-131,-31),
            new ClubFinale("納筆の構え",14,17,18,9,0,12,-113,58,86,45,-38,19,68,22,-40,-19,106,-39)
        };
        public static ClubFinale For(string id)=>book[ClubSignature.For(id).Emblem];
        public int Frame(float age)=>age<.24f?Ready:age<.62f?Accent:Hold;
        public Vector2 At(float t)
        {
            float pos=Mathf.Clamp01(t)*(Path.Length-1);int i=Mathf.Min((int)pos,Path.Length-2);
            return Vector2.Lerp(Path[i],Path[i+1],pos-i);
        }
    }
}
