using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ScrapSwarm.Editor
{
    /// <summary>
    /// Milestone M8 setup: the Android player settings from the spec, in code so they're reviewable and repeatable.
    /// IL2CPP, ARM64, landscape only, the target API level Google Play requires, an APK (not an App Bundle), and the
    /// ADS_REAL define once the Google Mobile Ads plugin is installed. Safe to run again.
    /// Settings Unity has no API for (the Gradle templates) are listed in PROGRESS.md as manual steps.
    /// </summary>
    public static class M8Setup
    {
        private const string AdsDefine = "ADS_REAL";

        // Google Play: new apps and updates must target Android 16 (API 36) from 31 August 2026.
        private const int TargetApiLevel = 36;

        // The Google Mobile Ads plugin needs API 24 or higher; Unity 6 already defaults to a higher minimum.
        private const int MinApiLevel = 24;

        // Only replaces Unity's placeholder ID. Change it to your own reverse-domain name before publishing.
        private const string ApplicationId = "com.scrapswarm.game";

        private static readonly NamedBuildTarget Android = NamedBuildTarget.Android;

        [MenuItem("Scrap Swarm/Setup/10. Build M8 (Android player settings, real ads)")]
        private static void BuildM8()
        {
            // productName (the name under the icon) is left alone on purpose: changing it moves
            // Application.persistentDataPath on desktop, so the Editor would lose its save file.

            if (PlayerSettings.GetApplicationIdentifier(Android).Contains("DefaultCompany"))
            {
                PlayerSettings.SetApplicationIdentifier(Android, ApplicationId);
            }

            // IL2CPP compiles C# to native code: faster than Mono, and required for 64-bit (ARM64) on Google Play.
            PlayerSettings.SetScriptingBackend(Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            if ((int)PlayerSettings.Android.minSdkVersion < MinApiLevel)
            {
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinApiLevel;
            }

            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApiLevel;

            // Landscape only, either way up: the phone can be turned over, but never into portrait.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Exceptions on the phone show the file and line, not just the method name. Costs a little build size;
            // worth it while the game is still being tested on devices.
            PlayerSettings.SetIl2CppStacktraceInformation(Android, Il2CppStacktraceInformation.MethodFileLineNumber);

            // The milestone asks for an APK to install on a test phone; Play Store uploads would use an App Bundle.
            EditorUserBuildSettings.buildAppBundle = false;

            SetAdsDefine(IsAdsPluginInstalled());

            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] M8 Android settings applied: IL2CPP, ARM64, landscape, target API " + TargetApiLevel +
                      ", min API " + (int)PlayerSettings.Android.minSdkVersion + ", APK, id " + PlayerSettings.GetApplicationIdentifier(Android) + ".");
        }

        [MenuItem("Scrap Swarm/Ads/Use real ads on Android (ADS_REAL)")]
        private static void UseRealAds()
        {
            if (!IsAdsPluginInstalled())
            {
                Debug.LogError("[Ads] The Google Mobile Ads plugin isn't installed, so ADS_REAL would not compile. Install it first (PROGRESS.md, M8).");
                return;
            }

            SetAdsDefine(true);
        }

        [MenuItem("Scrap Swarm/Ads/Use mock ads on Android")]
        private static void UseMockAds() => SetAdsDefine(false);

        /// <summary>The plugin ships precompiled DLLs; this checks that its main assembly is loaded.</summary>
        private static bool IsAdsPluginInstalled() => Type.GetType("GoogleMobileAds.Api.MobileAds, GoogleMobileAds") != null;

        /// <summary>
        /// Adds or removes ADS_REAL for Android only. The Web build never gets it, so it always uses the mock.
        /// Changing defines recompiles scripts.
        /// </summary>
        private static void SetAdsDefine(bool enabled)
        {
            string defines = PlayerSettings.GetScriptingDefineSymbols(Android);
            bool has = Array.IndexOf(defines.Split(';'), AdsDefine) >= 0;

            if (enabled && !has)
            {
                defines = string.IsNullOrEmpty(defines) ? AdsDefine : defines + ";" + AdsDefine;
            }
            else if (!enabled && has)
            {
                defines = string.Join(";", Array.FindAll(defines.Split(';'), d => d != AdsDefine));
            }
            else
            {
                Debug.Log("[Ads] Android ads: " + (enabled ? "real (ADS_REAL)" : "mock") + ", unchanged.");
                return;
            }

            PlayerSettings.SetScriptingDefineSymbols(Android, defines);
            Debug.Log("[Ads] Android ads: " + (enabled ? "real (ADS_REAL set)." : "mock (ADS_REAL removed).") +
                      (enabled || IsAdsPluginInstalled() ? "" : " Install the Google Mobile Ads plugin, then run this again."));
        }
    }
}
