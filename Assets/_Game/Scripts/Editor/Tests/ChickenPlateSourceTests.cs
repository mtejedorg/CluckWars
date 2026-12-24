using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace CluckWars.Tests
{
    /// <summary>
    /// D5b, ARCH-NET-11/12: the public nameplate is two <c>[Networked]</c> strings on the owner's own chicken, written once
    /// in <c>onBeforeSpawned</c> and never again, by nobody else. These source scans pin that shape, because the properties
    /// look like any other state and a later "just set it here" would put a second writer on a replicated field.
    /// </summary>
    public sealed class ChickenPlateSourceTests
    {
        private const string PlateFile = SourceScan.ScriptsRoot + "/Gameplay/ChickenController.Plate.cs";
        private const string ChickenFile = SourceScan.ScriptsRoot + "/Gameplay/ChickenController.cs";
        private const string Bootstrapper = SourceScan.ScriptsRoot + "/Gameplay/MatchBootstrapper.cs";
        private const string Bridge = SourceScan.ScriptsRoot + "/UI/PublicPlateBridge.cs";

        private static readonly Regex StampCall = new Regex(@"\.StampPlate\s*\(");
        private static readonly Regex PlateWrite = new Regex(@"\bPlate(?:Name|TitleKey)\s*=(?!=)");
        private static readonly Regex SelectionPlateWrite = new Regex(@"\bPublicPlate(?:Name|TitleKey)\s*=(?!=)");

        private static List<string> FilesMatching(Regex pattern) =>
            RuntimeSourceGuardTests.RuntimeFiles()
                .Where(p => pattern.IsMatch(RuntimeSourceGuardTests.Code(p)))
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .ToList();

        [Test]
        public void TheScan_FindsTheFilesItReasonsAbout()
        {
            Assert.IsTrue(System.IO.File.Exists(PlateFile), PlateFile);
            Assert.IsTrue(System.IO.File.Exists(Bootstrapper), Bootstrapper);
            Assert.IsTrue(System.IO.File.Exists(Bridge), Bridge);
        }

        [Test]
        public void StampPlate_IsCalledFromOneFile_AndOnlyOnce()
        {
            CollectionAssert.AreEqual(new[] { Bootstrapper }, FilesMatching(StampCall),
                "only MatchBootstrapper may stamp a plate: a second caller is a second writer of a replicated field");
            Assert.AreEqual(1, StampCall.Matches(RuntimeSourceGuardTests.Code(Bootstrapper)).Count,
                "one call site: the owner's own spawn");
        }

        [Test]
        public void StampPlate_IsCalledInsideHandlePlayerJoinedOnBeforeSpawned_NeverOnTheBotPath()
        {
            var handle = SourceScan.MethodBody(Bootstrapper, "private void HandlePlayerJoined(");
            int onBeforeSpawned = handle.FindIndex(l => l.Code.Contains("onBeforeSpawned"));
            int stamp = handle.FindIndex(l => StampCall.IsMatch(l.Code));
            Assert.GreaterOrEqual(onBeforeSpawned, 0, "HandlePlayerJoined lost its onBeforeSpawned callback");
            Assert.Greater(stamp, onBeforeSpawned, "StampPlate must be called inside the onBeforeSpawned callback, so the plate replicates from tick zero");
            Assert.Greater(handle[stamp].Depth, handle[onBeforeSpawned].Depth,
                "the StampPlate call must sit INSIDE the onBeforeSpawned lambda's braces, not merely after its line");

            var bots = SourceScan.MethodBody(Bootstrapper, "private void TrySpawnBots(");
            Assert.IsFalse(bots.Any(l => l.Code.Contains("StampPlate") || l.Code.Contains("PublicPlate")),
                "bots never get a plate: they keep their bot names");
        }

        private static bool Fits(string text) =>
            (bool)typeof(CluckWars.Gameplay.ChickenController)
                .GetMethod("FitsPlate", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                .Invoke(null, new object[] { text });

        [Test]
        public void FitsPlate_AcceptsUpTo32AsciiChars_AndRejectsTheRest()
        {
            Assert.IsTrue(Fits(string.Empty), "empty is no plate, and fits");
            Assert.IsTrue(Fits(new string('a', 32)), "32 chars is the NetworkString<_32> capacity");
            Assert.IsFalse(Fits(new string('a', 33)), "33 chars would be truncated on the wire");
            Assert.IsFalse(Fits("café"), "non-ASCII does not fit");
            Assert.IsFalse(Fits("a	b"), "control characters do not fit");
        }

        [Test]
        public void NoRpc_NamesAPlate()
        {
            var rpcs = NetworkProtocolTests.Members().Where(m => m.Contains("[Rpc(")).ToList();
            Assert.IsNotEmpty(rpcs, "the RPC scan found nothing; the pattern broke");
            var plateRpcs = rpcs.Where(m => m.IndexOf("Plate", System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            Assert.IsEmpty(plateRpcs, "the plate travels as replicated state set before spawn, never as an RPC:\n" + string.Join("\n", plateRpcs));
        }

        [Test]
        public void ThePlateProperties_AreNetworkedStringsWithPrivateSetters()
        {
            // PA-20a: the declarations live in the main file, after the last other [Networked] field, so the woven
            // order does not depend on partial-file order; the Plate partial holds the logic only.
            string plate = RuntimeSourceGuardTests.Code(PlateFile);
            StringAssert.Contains("partial class ChickenController", plate);
            Assert.AreEqual(0, Regex.Matches(plate, @"\[Networked\]").Count, "the plate partial declares no networked field");

            string code = RuntimeSourceGuardTests.Code(ChickenFile);
            foreach (string property in new[] { "PlateName", "PlateTitleKey" })
            {
                Assert.IsTrue(Regex.IsMatch(code, @"\[Networked\]\s+public NetworkString<_32> " + property + @"\s*\{\s*get;\s*private set;\s*\}"),
                    $"{property} must be a [Networked] NetworkString<_32> with a private setter");
            }

            var networked = Regex.Matches(code, @"\[Networked(?:\([^\]]*\))?\]\s*(?:\[[^\]]*\]\s*)*[^{;=]+?\s*(?:\{|;|=)");
            Assert.GreaterOrEqual(networked.Count, 3, "the scan found the controller's networked members");
            var lastTwo = networked.Cast<Match>().Skip(networked.Count - 2).Select(m => m.Value).ToList();
            StringAssert.Contains("PlateName", lastTwo[0], "PlateName is the second-to-last [Networked] declaration of the controller");
            StringAssert.Contains("PlateTitleKey", lastTwo[1], "PlateTitleKey is the last [Networked] declaration of the controller");
        }

        [Test]
        public void ThePlate_IsWrittenOnlyInsideStampPlate()
        {
            var stamp = SourceScan.MethodBody(PlateFile, "internal bool StampPlate(");
            Assert.AreEqual(2, stamp.Count(l => PlateWrite.IsMatch(l.Code)), "StampPlate writes both fields");
            Assert.AreEqual(2, PlateWrite.Matches(RuntimeSourceGuardTests.Code(PlateFile)).Count,
                "no other member of the chicken writes the plate");

            // The whole class, every partial: a second writer in ChickenController.cs or another partial is caught too.
            string wholeClass = TestSources.ReadClass(ChickenFile);
            wholeClass = Regex.Replace(wholeClass, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            wholeClass = Regex.Replace(wholeClass, @"//[^\n]*", string.Empty);
            Assert.AreEqual(2, PlateWrite.Matches(wholeClass).Count,
                "exactly the two writes inside StampPlate exist across every partial of ChickenController");

            var otherWriters = FilesMatching(new Regex(@"\.Plate(?:Name|TitleKey)\s*=(?!=)")).Where(p => p != PlateFile).ToList();
            Assert.IsEmpty(otherWriters, "another file assigns a Plate* member:\n" + string.Join("\n", otherWriters));
        }

        [Test]
        public void TheSessionPlate_IsWrittenOnlyByTheBridge()
        {
            CollectionAssert.AreEqual(new[] { Bridge }, FilesMatching(SelectionPlateWrite),
                "PublicPlateName / PublicPlateTitleKey are written by PublicPlateBridge alone, so Gameplay never decides a plate");
        }
    }
}
