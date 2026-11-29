using System;
using System.Text;

namespace SpookyStreet.Core.Build
{
    /// <summary>
    /// Android build rules for the family test APK (docs/android.md), engine-free so they are unit-tested: the package
    /// name derived from the iOS bundle id, the versionCode from the CI run number and the SDK floor.
    /// </summary>
    public static class AndroidBuildRules
    {
        /// <summary>
        /// Android 10. Tablets sold in 2024–2025 (Galaxy Tab S10 FE, Redmi Pad 2) ship Android 14–15, so this floor costs
        /// nothing for them and leaves older family devices able to install.
        /// </summary>
        public const int MinSdk = 29;

        /// <summary>
        /// The target SDK is the highest platform in the pinned editor image ("automatic"); CI fails the APK if that ever
        /// drops below Android 15 (API 35), the level Google Play requires from 2025.
        /// </summary>
        public const int TargetSdkFloor = 35;

        /// <summary>Largest versionCode Google Play accepts; Android itself takes any positive 32-bit value.</summary>
        public const int MaxVersionCode = 2100000000;

        /// <summary>
        /// Android package name for an Apple bundle id: the same reverse-DNS name, with hyphens (allowed by Apple, not by
        /// Android) turned into underscores. Each segment must start with a letter, as Android requires.
        /// </summary>
        public static string PackageName(string bundleId)
        {
            if (string.IsNullOrEmpty(bundleId))
            {
                throw new ArgumentException("Bundle identifier is empty.");
            }

            string[] segments = bundleId.Split('.');
            if (segments.Length < 2)
            {
                throw new ArgumentException($"Package name '{bundleId}' needs at least two segments, e.g. com.example.game.");
            }

            var result = new StringBuilder(bundleId.Length);
            for (int s = 0; s < segments.Length; s++)
            {
                string segment = segments[s];
                if (segment.Length == 0)
                {
                    throw new ArgumentException($"Package name '{bundleId}' has an empty segment.");
                }

                char first = segment[0];
                if (!IsLetter(first))
                {
                    throw new ArgumentException($"Package segment '{segment}' in '{bundleId}' must start with a letter.");
                }

                if (s > 0)
                {
                    result.Append('.');
                }

                foreach (char c in segment)
                {
                    if (IsLetter(c) || (c >= '0' && c <= '9') || c == '_')
                    {
                        result.Append(c);
                    }
                    else if (c == '-')
                    {
                        result.Append('_');
                    }
                    else
                    {
                        throw new ArgumentException($"Package name '{bundleId}' contains '{c}'.");
                    }
                }
            }

            return result.ToString();
        }

        /// <summary>
        /// versionCode for a build number: the CI run number, a single positive integer that only grows, so every new
        /// APK installs over the previous one (Android refuses a lower versionCode over a higher one).
        /// </summary>
        public static int VersionCode(string buildNumber)
        {
            if (string.IsNullOrEmpty(buildNumber))
            {
                throw new ArgumentException("versionCode is empty.");
            }

            foreach (char c in buildNumber)
            {
                if (c < '0' || c > '9')
                {
                    throw new ArgumentException($"versionCode '{buildNumber}' must be a whole number (the CI run number).");
                }
            }

            if (buildNumber.Length > 10 || !int.TryParse(buildNumber, out int code) || code < 1 || code > MaxVersionCode)
            {
                throw new ArgumentException($"versionCode '{buildNumber}' must be between 1 and {MaxVersionCode}.");
            }

            return code;
        }

        private static bool IsLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
    }
}
