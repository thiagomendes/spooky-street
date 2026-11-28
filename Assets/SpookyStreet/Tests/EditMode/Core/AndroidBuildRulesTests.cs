using System;
using NUnit.Framework;
using SpookyStreet.Core.Build;

namespace SpookyStreet.Tests.Core
{
    public class AndroidBuildRulesTests
    {
        [TestCase("com.spookystreet.placeholder", "com.spookystreet.placeholder")]
        [TestCase("com.example.spooky-street", "com.example.spooky_street")]
        [TestCase("br.com.Family.Game2", "br.com.Family.Game2")]
        public void PackageNameFollowsTheIosBundleId(string bundleId, string expected)
        {
            Assert.AreEqual(expected, AndroidBuildRules.PackageName(bundleId));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("spooky")]
        [TestCase("com..spooky")]
        [TestCase("com.spooky.")]
        [TestCase("com.1spooky")]
        [TestCase("com.-spooky")]
        [TestCase("com.spo oky")]
        [TestCase("com.spöoky")]
        public void RejectsNamesAndroidCannotInstall(string bundleId)
        {
            Assert.Throws<ArgumentException>(() => AndroidBuildRules.PackageName(bundleId));
        }

        [TestCase("1", 1)]
        [TestCase("57", 57)]
        [TestCase("2100000000", 2100000000)]
        public void VersionCodeIsTheRunNumber(string buildNumber, int expected)
        {
            Assert.AreEqual(expected, AndroidBuildRules.VersionCode(buildNumber));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("0")]
        [TestCase("57.1")]
        [TestCase("-3")]
        [TestCase("2100000001")]
        [TestCase("99999999999")]
        public void RejectsVersionCodesThatWouldNotInstallOverTheLastBuild(string buildNumber)
        {
            Assert.Throws<ArgumentException>(() => AndroidBuildRules.VersionCode(buildNumber));
        }

        [Test]
        public void SdkLevelsSuitTheFamilyTablets()
        {
            // Galaxy Tab S10 FE ships Android 14 (API 34), Redmi Pad 2 Android 15 (API 35): both must be above the floor.
            Assert.LessOrEqual(AndroidBuildRules.MinSdk, 34);
            Assert.GreaterOrEqual(AndroidBuildRules.TargetSdkFloor, 35);
        }
    }
}
