using System;
using CluckWars.Abilities;
using CluckWars.Gameplay;

namespace CluckWars.Services
{
    /// <summary>
    /// In-memory <see cref="ISessionSelectionService"/>. Lives for the lifetime of the
    /// app (singleton bound under <c>ProjectContext</c>); resets to defaults on cold
    /// start. No persistence yet — that lands when UGS profiles arrive post-demo.
    /// </summary>
    public sealed class SessionSelectionService : ISessionSelectionService
    {
        private ChickenClass _selectedClass = ChickenClass.Warrior;

        public ChickenClass SelectedClass
        {
            get => _selectedClass;
            set
            {
                if (_selectedClass == value) return;
                _selectedClass = value;
                OnSelectionChanged?.Invoke(value);
            }
        }

        public SessionMode Mode { get; set; } = SessionMode.Solo;

        // Single hardcoded session name for the LAN demo: any peer that picks Host
        // creates "cluck-lan", any peer that picks Join joins it. Phase 7 will replace
        // this with proper UGUI session entry.
        public string SessionName { get; set; } = "cluck-lan";

        public PassiveAbilitySO Passive { get; set; }

        // Null = use the prefab-default slot; set by CharacterSelectController when the
        // player picks from the global AbilityRegistrySO pool.
        public AbilityBaseSO Ability0 { get; set; }
        public AbilityBaseSO Ability1 { get; set; }
        // Slot 2 — Assassin (Combo passive) only.
        public AbilityBaseSO Ability2 { get; set; }
        public AbilityBaseSO Ability3 { get; set; }

        public bool OpenLobbyOnMenuLoad { get; set; }
        public bool OpenClassSelectOnMenuLoad { get; set; }
        public bool DisconnectNoticeOnMenuLoad { get; set; }

        // Random until the menu rolls one, so a Play straight into Game.unity still varies.
        public int SoloCornerSeed { get; set; } = CluckWars.Diagnostics.DevSeed.TryGet(out int devSeed) ? devSeed : Environment.TickCount;

        public System.Collections.Generic.IReadOnlyList<ChickenSubclass> DevBotSubclasses { get; set; }

        public bool TvScreen { get; set; }

        public bool FillWithBots { get; set; }

        public bool OpenToOnline { get; set; }

        // Empty until PublicPlateBridge publishes the progression identity (and again whenever progression is not ready).
        public string PublicPlateName { get; set; } = string.Empty;
        public string PublicPlateTitleKey { get; set; } = string.Empty;

        public string MapVariantName { get; set; } = string.Empty;

        public event Action<ChickenClass> OnSelectionChanged;
    }
}
