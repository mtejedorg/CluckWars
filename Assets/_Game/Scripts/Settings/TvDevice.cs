using UnityEngine;

namespace CluckWars.Settings
{
    /// <summary>
    /// Couch mode A4: whether this device is a television (Android TV / Google TV), where the game runs as the TV SCREEN
    /// and is driven by a remote, not a touchscreen. <c>Application.isMobilePlatform</c> is also true on Android TV, so
    /// code that means "a phone in the player's hand" asks <see cref="IsPhone"/> instead.
    /// Asked once and cached: Android's <c>UiModeManager.getCurrentModeType()</c> is <see cref="UiModeTypeTelevision"/>
    /// on a TV. Outside an Android player (Editor, Windows) it is never a TV; a desktop TV setup uses the TV SCREEN button.
    /// </summary>
    public static class TvDevice
    {
        /// <summary><c>Configuration.UI_MODE_TYPE_TELEVISION</c>.</summary>
        public const int UiModeTypeTelevision = 4;

        private static bool? _isTelevision;

        /// <summary>True on an Android TV device. Tests and the Editor can force it with <see cref="DebugForce"/>.</summary>
        public static bool IsTelevision => DebugForce ?? (_isTelevision ??= Detect());

        /// <summary>A handheld touch device: a mobile platform that is not a TV.</summary>
        public static bool IsPhone => IsPhoneFor(Application.isMobilePlatform, IsTelevision);

        /// <summary>The pure rule behind <see cref="IsPhone"/>.</summary>
        public static bool IsPhoneFor(bool isMobilePlatform, bool isTelevision) => isMobilePlatform && !isTelevision;

        /// <summary>The pure rule behind the detection: the UI mode type Android reports.</summary>
        public static bool IsTelevisionMode(int uiModeType) => uiModeType == UiModeTypeTelevision;

        /// <summary>Forces the answer (null = detect). For tests and for trying the TV path in the Editor.</summary>
        public static bool? DebugForce { get; set; }

        /// <summary>True when the Android query threw: the device is then treated as not a TV (it keeps the phone
        /// behaviour). Kept so the failure can be read and is not silent.</summary>
        public static bool DetectionFailed { get; private set; }

        private static bool Detect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var uiMode = activity.Call<AndroidJavaObject>("getSystemService", "uimode");
                return uiMode != null && IsTelevisionMode(uiMode.Call<int>("getCurrentModeType"));
            }
            catch (AndroidJavaException)
            {
                DetectionFailed = true;
                return false;
            }
#else
            return false;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _isTelevision = null;
            DebugForce = null;
            DetectionFailed = false;
        }
    }
}
