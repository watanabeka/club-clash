using System;

namespace ClubClash
{
    public interface IInterstitialAds
    {
        bool PrivacyOptionsRequired { get; }
        void Show(Action closed);
        void ShowPrivacyOptions(Action closed);
    }
    public interface IRewardedContinueAds
    {
        bool ContinueReady { get; }
        void ShowContinue(Action<bool> completed);
    }
}
