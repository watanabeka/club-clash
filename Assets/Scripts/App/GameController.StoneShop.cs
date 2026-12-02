using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ClubClash
{
    public sealed partial class GameController
    {
        static readonly Rect ShopTitleRect = new Rect(371, 613, 538, 70);
        const string RainbowStoneProductId = "com.seastar.clubfight.stones.rainbow1";
        const string RainbowPackProductId = "com.seastar.clubfight.stones.rainbow10";
        const string RemoveAdsProductId = "com.seastar.clubfight.ads.remove";
        const string RemoveAdsKey = "ccu.store.removeAds";
        const ClubStone SoldStone = ClubStone.Rainbow;
        public bool InterstitialsRemoved { get; private set; }

        [Serializable]
        sealed class StonePrice
        {
            public string productId;
            public string price;
        }

        [Serializable]
        sealed class StoneStoreEvent
        {
            public string kind;
            public string productId;
            public string transactionId;
            public int quantity;
            public bool owned;
            public StonePrice[] products;
        }

        GameScreen stoneShopFrom;
        StonePrice[] stonePrices = Array.Empty<StonePrice>();
        bool stoneStoreAvailable, stoneStoreLoading, stonePurchaseInProgress;
        string stoneStoreMessage;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ClubStoneStoreStart(string consumables, string removeAds);
        [DllImport("__Internal")] static extern void ClubStoneStoreRefresh();
        [DllImport("__Internal")] static extern void ClubStoneStoreBuy(string productId);
        [DllImport("__Internal")] static extern void ClubStoneStoreRestore();
        [DllImport("__Internal")] static extern void ClubStoneStoreFinish(string transactionId);
        [DllImport("__Internal")] static extern IntPtr ClubStoneStoreNextEvent();
        [DllImport("__Internal")] static extern void ClubStoneStoreFreeEvent(IntPtr pointer);
#endif

        void StartStoneStore()
        {
            InterstitialsRemoved = PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;
#if UNITY_IOS && !UNITY_EDITOR
            stoneStoreAvailable = true;
            ClubStoneStoreStart(RainbowStoneProductId + "," + RainbowPackProductId, RemoveAdsProductId);
#endif
        }

        void OpenStoneShop()
        {
            stoneShopFrom = ScreenState;
            ChangePage(GameScreen.StoneShop);
            if (stoneStoreAvailable && !stoneStoreLoading && !stonePurchaseInProgress && stonePrices.Length == 0)
                RefreshStonePrices();
        }

        void CloseStoneShop()
        {
            if (stonePurchaseInProgress) return;
            ChangePage(stoneShopFrom);
        }

        void RefreshStonePrices()
        {
            if (!stoneStoreAvailable || stoneStoreLoading || stonePurchaseInProgress) return;
            stoneStoreLoading = true;
            stoneStoreMessage = "App Storeの商品を確認中…";
#if UNITY_IOS && !UNITY_EDITOR
            ClubStoneStoreRefresh();
#endif
        }

        string StonePriceFor(string productId) =>
            Array.Find(stonePrices, price => price.productId == productId)?.price;

        void BuyStoreProduct(string productId)
        {
            if (stonePurchaseInProgress || stoneStoreLoading || nativeAds?.FullScreenBusy == true ||
                string.IsNullOrEmpty(StonePriceFor(productId)) ||
                (productId == RemoveAdsProductId && InterstitialsRemoved)) return;
            stonePurchaseInProgress = true;
            stoneStoreMessage = "App Storeで購入を確認中…";
#if UNITY_IOS && !UNITY_EDITOR
            ClubStoneStoreBuy(productId);
#endif
        }

        void RestoreStorePurchases()
        {
            if (!stoneStoreAvailable || stonePurchaseInProgress || nativeAds?.FullScreenBusy == true) return;
            stonePurchaseInProgress = true;
            stoneStoreMessage = "App Storeで購入履歴を確認中…";
#if UNITY_IOS && !UNITY_EDITOR
            ClubStoneStoreRestore();
#endif
        }

        void ApplyAdRemoval(bool owned)
        {
            if (InterstitialsRemoved == owned) return;
            InterstitialsRemoved = owned;
            PlayerPrefs.SetInt(RemoveAdsKey, owned ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ReadStoneStoreEvents()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (!stoneStoreAvailable) return;
            for (int i = 0; i < 16; i++)
            {
                IntPtr pointer = ClubStoneStoreNextEvent();
                if (pointer == IntPtr.Zero) return;
                try
                {
                    var update = JsonUtility.FromJson<StoneStoreEvent>(Marshal.PtrToStringUTF8(pointer));
                    if (update != null) HandleStoneStoreEvent(update);
                }
                finally { ClubStoneStoreFreeEvent(pointer); }
            }
#endif
        }

        void HandleStoneStoreEvent(StoneStoreEvent update)
        {
            switch (update.kind)
            {
                case "products":
                    stonePrices = update.products ?? Array.Empty<StonePrice>();
                    stoneStoreLoading = false;
                    stoneStoreMessage = stonePrices.Length == 0 ? "現在購入できる商品がありません" : null;
                    break;
                case "productsUnavailable":
                    stonePrices = Array.Empty<StonePrice>();
                    stoneStoreLoading = false;
                    stoneStoreMessage = "商品を読み込めませんでした。時間をおいて再試行してください";
                    break;
                case "transaction":
                    DeliverStonePurchase(update);
                    break;
                case "adRemoval":
                    ApplyAdRemoval(update.owned);
                    if (update.owned && stonePurchaseInProgress) stoneStoreMessage = "広告削除が有効になりました";
                    break;
                case "restoreComplete":
                    stonePurchaseInProgress = false;
                    stoneStoreMessage = InterstitialsRemoved ? "広告削除を復元しました" : "復元できる広告削除の購入はありません";
                    break;
                case "restoreUnavailable":
                    stonePurchaseInProgress = false;
                    stoneStoreMessage = "購入履歴を確認できませんでした。時間をおいて再試行してください";
                    break;
                case "purchaseComplete":
                    stonePurchaseInProgress = false;
                    break;
                case "purchasePending":
                    stonePurchaseInProgress = false;
                    stoneStoreMessage = "承認待ちです。承認後に購入内容が反映されます";
                    break;
                case "purchaseCancelled":
                    stonePurchaseInProgress = false;
                    stoneStoreMessage = "購入をキャンセルしました";
                    break;
                case "purchaseUnavailable":
                    stonePurchaseInProgress = false;
                    stoneStoreMessage = "購入を確認できませんでした。時間をおいて再試行してください";
                    break;
            }
        }

        void DeliverStonePurchase(StoneStoreEvent update)
        {
            int packSize = update.productId == RainbowStoneProductId ? 1 : update.productId == RainbowPackProductId ? 10 : 0;
            if (packSize == 0 || update.quantity <= 0 || update.quantity > int.MaxValue / packSize) return;
            int previous = league.StoneCount(SoldStone);
            if (!league.CreditStonePurchase(update.transactionId, SoldStone, update.quantity * packSize, out int added))
            {
                stoneStoreMessage = "部活石を受け取れませんでした。ゲームの再起動後に再確認してください";
                return;
            }
            if (added > 0)
            {
                try { SaveLeague(); }
                catch (Exception error)
                {
                    league.stones[(int)SoldStone - 1] = previous;
                    league.stonePurchaseTransactions.Remove(update.transactionId);
                    PlayerPrefs.SetString(LeagueKey, JsonUtility.ToJson(league));
                    stoneStoreMessage = "部活石の保存に失敗しました。ゲームの再起動後に再確認してください";
                    Debug.LogException(error);
                    return;
                }
                stoneStoreMessage = ClubStones.Name(SoldStone) + "の部活石 ×" + added + " を受け取りました";
            }
#if UNITY_IOS && !UNITY_EDITOR
            ClubStoneStoreFinish(update.transactionId);
#endif
        }

        void DrawStoneShop()
        {
            Caption(new Rect(45,116,1190,48),
                "虹色の部活石はキャラ育成で合成できます　／　所持 " + league.StoneCount(SoldStone) + " 個", 26, cream, true);
            DrawStonePack(new Rect(40,182,388,390), RainbowStoneProductId, 1);
            DrawStonePack(new Rect(446,182,388,390), RainbowPackProductId, 10);
            DrawAdRemoval(new Rect(852,182,388,390));
            string status = stoneStoreMessage ?? (stoneStoreAvailable ? "" : "購入はiOSのApp Storeで利用できます");
            Caption(new Rect(42,590,1196,44),status,23,gold,true);
            if (stoneStoreAvailable && !StoneLoadOrPurchaseInProgress)
            {
                Choice(new Rect(350,646,278,54),"商品を再読み込み",line,RefreshStonePrices);
                Choice(new Rect(652,646,278,54),"広告削除を復元",line,RestoreStorePurchases);
            }
        }

        bool StoneLoadOrPurchaseInProgress => stoneStoreLoading || stonePurchaseInProgress;

        void DrawStonePack(Rect card, string productId, int count)
        {
            Color tint = stoneColors[(int)SoldStone];
            Board(card,tint);
            DrawStone(new Vector2(card.center.x,272),65,SoldStone);
            Caption(new Rect(card.x+20,339,348,49),ClubStones.Name(SoldStone)+"の部活石 ×"+count,30,cream,true);
            Caption(new Rect(card.x+20,396,348,38),
                "+" + (ClubStones.Experience(SoldStone)*count).ToString("N0",CultureInfo.InvariantCulture) + " XP",
                23,tint,true);
            DrawStorePurchaseButton(new Rect(card.x+28,481,332,64),productId,false);
        }

        void DrawAdRemoval(Rect card)
        {
            Board(card,cyan);
            Caption(new Rect(card.x+20,230,348,76),"広告削除",52,cyan,true);
            Caption(new Rect(card.x+20,335,348,42),"CPU対戦・ストーリーの全画面広告を非表示",22,cream,true);
            Caption(new Rect(card.x+20,391,348,40),"動画コンティニューは任意で利用できます",19,cream,true);
            DrawStorePurchaseButton(new Rect(card.x+28,481,332,64),RemoveAdsProductId,InterstitialsRemoved);
        }

        void DrawStorePurchaseButton(Rect bounds,string productId,bool owned)
        {
            string price = StonePriceFor(productId);
            bool hasPrice = !string.IsNullOrEmpty(price);
            bool canBuy = !owned && hasPrice && !StoneLoadOrPurchaseInProgress && nativeAds?.FullScreenBusy != true;
            string label = owned ? "購入済み" : hasPrice ? price+" で購入" : stoneStoreLoading ? "価格を確認中" : "購入できません";
            Choice(bounds,label,canBuy?cyan:line,canBuy?()=>BuyStoreProduct(productId):(Action)null);
        }
    }
}
