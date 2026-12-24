using System;
using System.Collections.Generic;
using CluckWars.Gameplay;
using CluckWars.Localization;
using CluckWars.Progression;
using CluckWars.UI;
using NUnit.Framework;
using Entry = CluckWars.UI.MatchStandings.Entry;

namespace CluckWars.Tests
{
    /// <summary>
    /// D5b: what a rival's nameplate shows on the waiting-room seats and the results screen. The plate is raw peer input,
    /// so the label and the title line are pure functions that show only what this build recognises itself.
    /// </summary>
    public sealed class MatchStandingsPlateTests
    {
        private const string ValidName = "SwiftBeak#2213";

        [SetUp] public void SetUp() => UiText.Reset();
        [TearDown] public void TearDown() => UiText.Reset();

        private static string Tag(int corner) => UiText.Format(UiKeys.LobbyPlayerTag, ("n", corner + 1));

        private static ProgressionIdentity.RecordView Record(string key, string title) =>
            new ProgressionIdentity.RecordView(key, "Name", "Description", title, "Group",
                achievableWhileLosing: false, earned: false, earnedOnDay: null, hasProgress: false, progress: 0f, target: 0f);

        // ---- The label: four cases ----------------------------------------------------------------------------------

        [Test]
        public void TheLocalPlayer_IsStillYou_WhateverThePlateSays()
        {
            Assert.AreEqual(UiText.Get(UiKeys.LabelYou), MatchStandings.PlateLabel(true, false, ChickenClass.Warrior, 2, ValidName));
            Assert.AreEqual(UiText.Get(UiKeys.LabelYou), MatchStandings.PlateLabel(true, false, ChickenClass.Warrior, 2, null));
        }

        [TestCase(ChickenClass.Speedy, UiKeys.LobbyBot1)]
        [TestCase(ChickenClass.Fatty, UiKeys.LobbyBot2)]
        [TestCase(ChickenClass.Assassin, UiKeys.LobbyBot3)]
        [TestCase(ChickenClass.Warrior, UiKeys.LobbyBot4)]
        public void ABot_KeepsItsBotName_EvenWithAShowablePlate(ChickenClass cls, string botKey)
        {
            Assert.AreEqual(UiText.Get(botKey), MatchStandings.PlateLabel(false, true, cls, 1, ValidName));
        }

        [Test]
        public void ARemoteHuman_WithAShowableName_IsCalledByIt()
        {
            Assert.AreEqual(ValidName, MatchStandings.PlateLabel(false, false, ChickenClass.Fatty, 3, ValidName));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Guest")]
        [TestCase("SwiftBeak")]
        [TestCase("SwiftBeak#22")]
        [TestCase("Swift Beak#2213")]
        [TestCase("<b>SwiftBeak#2213</b>")]
        [TestCase("FooBeak#2213")]
        [TestCase("SwiftBeak#2213 ")]
        public void ARemoteHuman_WithNoPlateOrAnUnrecognisedName_ShowsTheSeatTag(string plateName)
        {
            Assert.AreEqual(Tag(3), MatchStandings.PlateLabel(false, false, ChickenClass.Fatty, 3, plateName));
            Assert.AreEqual(Tag(0), MatchStandings.PlateLabel(false, false, ChickenClass.Warrior, 0, plateName));
        }

        [Test]
        public void TheEntryOverload_UsesThePlateTheEntryCarries_AndAnEntryWithoutOneIsUnchanged()
        {
            var withPlate = new Entry(1, 12, 0, isLocal: false, isBot: false, ChickenClass.Speedy, plateName: ValidName, plateTitleKey: "record.devoted");
            Assert.AreEqual(ValidName, MatchStandings.DisplayName(withPlate));

            var without = new Entry(1, 12, 0, isLocal: false, isBot: false, ChickenClass.Speedy);
            Assert.AreEqual(Tag(1), MatchStandings.DisplayName(without), "the pre-plate constructor shape reads as no plate");
            Assert.IsNull(without.PlateName);
            Assert.IsNull(without.PlateTitleKey);
        }

        [Test]
        public void TheWinBanner_NamesARemoteHumanByTheirPlate()
        {
            var you = new Entry(2, 12, 0, true, false, ChickenClass.Warrior);
            var rival = new Entry(0, 40, 0, false, false, ChickenClass.Fatty, plateName: ValidName);
            var ranked = MatchStandings.Ranked(new[] { you, rival }, 0);
            // The ribbon is short: it names the winner without the "#dddd" discriminator (the podium and rows keep it).
            Assert.AreEqual(UiText.Format(UiKeys.PostmatchWins, ("name", "SWIFTBEAK")), MatchStandings.WinBanner(ranked, 0));
            Assert.AreEqual(ValidName, MatchStandings.DisplayName(ranked[0]), "only the banner drops the discriminator");
        }

        [Test]
        public void TheWinBanner_KeepsAWinnersNameWithoutADiscriminatorAsIs()
        {
            var you = new Entry(2, 12, 0, true, false, ChickenClass.Warrior);
            var rival = new Entry(0, 40, 0, false, false, ChickenClass.Fatty);   // no plate: the "P1" tag, no '#'
            var ranked = MatchStandings.Ranked(new[] { you, rival }, 0);
            Assert.AreEqual(UiText.Format(UiKeys.PostmatchWins, ("name", Tag(0).ToUpperInvariant())), MatchStandings.WinBanner(ranked, 0));
        }

        // ---- The title line --------------------------------------------------------------------------------------------

        [Test]
        public void ATitle_ShowsOnlyWhenItsKeyIsOneOfTheReceiversOwnRecords()
        {
            var records = new List<ProgressionIdentity.RecordView>
            {
                Record("record.devoted", "Devoted"),
                Record("record.full_coop", "Full Coop"),
            };

            Assert.AreEqual(UiText.Get(UiKeys.ProgressionRecordDevotedName),
                MatchStandings.PlateTitle(false, "record.devoted", records), "a known key shows this build's own wording");
            Assert.AreEqual(UiText.Get(UiKeys.ProgressionRecordFullCoopName),
                MatchStandings.PlateTitle(false, "record.full_coop", records));

            Assert.IsNull(MatchStandings.PlateTitle(false, "record.not_a_thing", records), "an unknown key shows nothing");
            Assert.IsNull(MatchStandings.PlateTitle(false, "Free text from a peer", records), "text is never a title");
            Assert.IsNull(MatchStandings.PlateTitle(false, "RECORD.DEVOTED", records), "keys match exactly");
            Assert.IsNull(MatchStandings.PlateTitle(false, string.Empty, records), "an empty key is no title");
            Assert.IsNull(MatchStandings.PlateTitle(false, null, records));
        }

        [Test]
        public void ATitle_IsNotShown_WhenProgressionIsNotReady_OrForABot_OrForARecordThatGrantsNoTitle()
        {
            var records = new List<ProgressionIdentity.RecordView>
            {
                Record("record.devoted", "Devoted"),
                Record("record.the_unbanked", string.Empty),
            };

            Assert.IsNull(MatchStandings.PlateTitle(false, "record.devoted", null), "records are null while progression is not ready");
            Assert.IsNull(MatchStandings.PlateTitle(false, "record.devoted", Array.Empty<ProgressionIdentity.RecordView>()));
            Assert.IsNull(MatchStandings.PlateTitle(true, "record.devoted", records), "a bot never wears a title");
            Assert.IsNull(MatchStandings.PlateTitle(false, "record.the_unbanked", records), "a record with no title is not a title");
        }
    }
}
