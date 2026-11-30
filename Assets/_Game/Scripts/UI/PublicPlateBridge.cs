using System;
using CluckWars.Logging;
using CluckWars.Progression;
using CluckWars.Services;

namespace CluckWars.UI
{
    /// <summary>
    /// Carries the player's composed nameplate from progression to the spawner without Gameplay ever reading progression
    /// (ARCH-PRG-01): it follows <see cref="IProgressionService.OnIdentityChanged"/> and writes the name and the title
    /// key, as plain strings, to <see cref="ISessionSelectionService"/>, where <c>MatchBootstrapper</c> picks them up at spawn.
    /// </summary>
    /// <remarks>
    /// Bound <c>NonLazy</c> in <c>ProjectInstaller</c> (ARCH-DI-02) so it is listening before the journal loads. Only a name
    /// this build's own generator can make is published (<see cref="PublicNameplateRules.IsShowableName"/>), because a
    /// receiver would refuse anything else; a title is published as its key. While progression is not ready, or after a
    /// journal that could not be read, both are empty and rivals see the plain "P{n}" tag. Meta-layer only: nothing here
    /// touches a gameplay value.
    /// </remarks>
    public sealed class PublicPlateBridge : IDisposable
    {
        private const string Source = "PublicPlate";

        private readonly IProgressionService _progression;
        private readonly ISessionSelectionService _selection;
        private readonly ILogService _log;

        public PublicPlateBridge(IProgressionService progression, ISessionSelectionService selection, ILogService log)
        {
            _progression = progression ?? throw new ArgumentNullException(nameof(progression));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _log = log;

            _progression.OnIdentityChanged += HandleIdentityChanged;
            Publish(); // the journal may already be loaded
        }

        public void Dispose() => _progression.OnIdentityChanged -= HandleIdentityChanged;

        private void HandleIdentityChanged(ProgressionIdentity identity) => Publish();

        private void Publish()
        {
            string name = string.Empty;
            string titleKey = string.Empty;

            if (_progression.IsReady)
            {
                var plate = _progression.Identity?.Plate;
                if (plate != null)
                {
                    if (PublicNameplateRules.IsShowableName(plate.Name)) name = plate.Name;
                    titleKey = plate.TitleKey ?? string.Empty;
                }
            }

            if (string.Equals(_selection.PublicPlateName, name, StringComparison.Ordinal) &&
                string.Equals(_selection.PublicPlateTitleKey, titleKey, StringComparison.Ordinal)) return;

            _selection.PublicPlateName = name;
            _selection.PublicPlateTitleKey = titleKey;
            _log?.Debug(Source, $"Public plate set: name {(name.Length > 0 ? "yes" : "none")}, title '{titleKey}'.");
        }
    }
}
