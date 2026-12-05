using UnityEngine;

public static class AdConfig
{
   public static string Appkey => GetAppkey();
   public static string BannerAdUnitId => GetBannerAdUnitId();
   public static string InterstitialAdUnitId => GetInterstitialAdUnitId();
   public static string RewardedVideoAdUnitId => GetRewardedVideoAdUnitId();
   public static string AppKey { get; set; }

   static string GetAppkey()
   {
      return "2a3cac2e5";
   }

   static string GetBannerAdUnitId()
   {
      return "bubdb9j0eqii4cet";
   }

   static string GetInterstitialAdUnitId()
   {
      return "zc1tni1fhgtbw533";
   }

   static string GetRewardedVideoAdUnitId()
   {
      return "y78fezi30f7mqxrg";
   }
}
