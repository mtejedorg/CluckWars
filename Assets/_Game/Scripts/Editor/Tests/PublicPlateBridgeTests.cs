using System;
using CluckWars.Progression;
using CluckWars.Services;
using CluckWars.UI;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// D5b, ARCH-PRG-01: <see cref="PublicPlateBridge"/> is the only path from the progression identity to the spawner. It
    /// hands the name and the title key to <see cref="ISessionSelectionService"/> as plain strings, follows the identity,
    /// and publishes nothing while progression is not ready.
    /// </summary>
    public sealed class PublicPlateBridgeTests
    {
        private const string Name = "SwiftBeak#2213";
        private const string TitleKey = "record.devoted";

        private sealed class FakeProgression : IProgressionService
        {
            public bool IsReady { get; set; }
            public ProgressionIdentity Identity { get; set; } = ProgressionIdentity.Empty;
            public ProgressionProfile Profile => ProgressionProfile.Empty;
            public ProgressionUnlocks Unlocks => ProgressionUnlocks.Empty;
            public RoundAward? LatestAward => null;

            public event Action<ProgressionProfile> OnProfileChanged { add { } remove { } }
            public event Action<ProgressionIdentity> OnIdentityChanged;
            public event Action<ProgressionUnlocks> OnUnlocksChanged { add { } remove { } }
            public event Action<RoundAward> OnRoundAwarded { add { } remove { } }
            public event Action<ProgressionFault> OnFault { add { } remove { } }

            public int IdentitySubscribers => OnIdentityChanged?.GetInvocationList().Length ?? 0;

            public void Raise() => OnIdentityChanged?.Invoke(Identity);

            public bool TryRerollName() => throw new NotSupportedException("The bridge takes no commands.");
            public bool TrySelectNameplatePart(NameplateSlot slot, string key) => throw new NotSupportedException("The bridge takes no commands.");
            public void RefreshIfDayChanged() { }
        }

        private static ProgressionIdentity IdentityWith(string name, string titleKey) =>
            new ProgressionIdentity(
                new ProgressionIdentity.Nameplate(name, titleKey, titleKey == null ? null : "Devoted", "role.warrior", 1, null, null, null),
                Array.Empty<ProgressionIdentity.RoleMastery>(), Array.Empty<ProgressionIdentity.RecordView>(),
                Array.Empty<ProgressionIdentity.BannerView>(), ProgressionIdentity.Career.Empty);

        private static (FakeProgression Progression, SessionSelectionService Selection) NewParts(bool ready = false, string name = null, string titleKey = null)
        {
            var progression = new FakeProgression { IsReady = ready, Identity = ready ? IdentityWith(name, titleKey) : ProgressionIdentity.Empty };
            return (progression, new SessionSelectionService());
        }

        [Test]
        public void ASessionSelection_StartsWithNoPlate()
        {
            var selection = new SessionSelectionService();
            Assert.AreEqual(string.Empty, selection.PublicPlateName);
            Assert.AreEqual(string.Empty, selection.PublicPlateTitleKey);
        }

        [Test]
        public void WhenReady_TheNameAndTheTitleKey_AreWrittenToTheSelection()
        {
            var (progression, selection) = NewParts(ready: true, Name, TitleKey);
            using (new PublicPlateBridge(progression, selection, null))
            {
                Assert.AreEqual(Name, selection.PublicPlateName, "the bridge publishes the journal's generated name at once when progression is already ready");
                Assert.AreEqual(TitleKey, selection.PublicPlateTitleKey, "a title travels as its record key, not as text");
            }
        }

        [Test]
        public void WhileNotReady_TheSelectionStaysEmpty()
        {
            var (progression, selection) = NewParts(ready: false);
            using (new PublicPlateBridge(progression, selection, null))
            {
                Assert.AreEqual(string.Empty, selection.PublicPlateName);
                Assert.AreEqual(string.Empty, selection.PublicPlateTitleKey);
            }
        }

        [Test]
        public void ItFollowsOnIdentityChanged_AndEmptiesAgainWhenProgressionIsNotReady()
        {
            var (progression, selection) = NewParts(ready: false);
            using (new PublicPlateBridge(progression, selection, null))
            {
                progression.IsReady = true;
                progression.Identity = IdentityWith(Name, TitleKey);
                progression.Raise();
                Assert.AreEqual(Name, selection.PublicPlateName, "the journal loaded: name published");
                Assert.AreEqual(TitleKey, selection.PublicPlateTitleKey);

                progression.Identity = IdentityWith("AmberBantam#0001", null);
                progression.Raise();
                Assert.AreEqual("AmberBantam#0001", selection.PublicPlateName, "a re-rolled name follows");
                Assert.AreEqual(string.Empty, selection.PublicPlateTitleKey, "a cleared title is published as empty");

                progression.IsReady = false;
                progression.Raise();
                Assert.AreEqual(string.Empty, selection.PublicPlateName, "not ready: nothing is published");
                Assert.AreEqual(string.Empty, selection.PublicPlateTitleKey);
            }
        }

        [Test]
        public void AnIdentityWithNoName_PublishesNoName_ButKeepsItsTitle()
        {
            var (progression, selection) = NewParts(ready: true, name: null, TitleKey);
            using (new PublicPlateBridge(progression, selection, null))
            {
                Assert.AreEqual(string.Empty, selection.PublicPlateName);
                Assert.AreEqual(TitleKey, selection.PublicPlateTitleKey);
            }
        }

        [TestCase("Guest")]
        [TestCase("Swift Beak#2213")]
        [TestCase("FooBeak#2213")]
        public void ANameTheGeneratorCouldNotMake_IsNotPublished(string name)
        {
            var (progression, selection) = NewParts(ready: true, name, TitleKey);
            using (new PublicPlateBridge(progression, selection, null))
                Assert.AreEqual(string.Empty, selection.PublicPlateName, "a receiver would refuse it, so it is not sent");
        }

        [Test]
        public void ADisposedBridge_NoLongerListens()
        {
            var (progression, selection) = NewParts(ready: false);
            var bridge = new PublicPlateBridge(progression, selection, null);
            Assert.AreEqual(1, progression.IdentitySubscribers);

            bridge.Dispose();
            Assert.AreEqual(0, progression.IdentitySubscribers);

            progression.IsReady = true;
            progression.Identity = IdentityWith(Name, TitleKey);
            progression.Raise();
            Assert.AreEqual(string.Empty, selection.PublicPlateName);
        }

        [Test]
        public void TheBridgeRefusesMissingServices_LoudlyAtConstruction()
        {
            Assert.Throws<ArgumentNullException>(() => new PublicPlateBridge(null, new SessionSelectionService(), null));
            Assert.Throws<ArgumentNullException>(() => new PublicPlateBridge(new FakeProgression(), null, null));
        }
    }
}
