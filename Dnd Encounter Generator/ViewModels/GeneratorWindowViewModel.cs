// File: ViewModels/GeneratorWindowViewModel.cs
// PRIO 3 (Step A): Collect selected Environment/MonsterType tag *names* from the checkbox booleans
// and pass them into EncounterService.CreateEncounterMonstersByBudget(...)

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Dnd_Encounter_Generator.Commands;
using Dnd_Encounter_Generator.Services;

namespace Dnd_Encounter_Generator.ViewModels
{
    public class GeneratorWindowViewModel : INotifyPropertyChanged
    {
        private readonly EncounterService _encounterService = new();

        private int _partySize = 4;     // MVP default
        private int _partyLevel = 1;    // MVP default (1-3)

        private bool _isEasy = true;
        private bool _isMedium;
        private bool _isHard;
        private bool _isDeadly;

        private string _resultText = "Ready. Set party + filters, then hit GENERATE.";
        private string _statusText = "";

        private bool _isBusy;

        // --- Environments (hardcoded booleans for now, match your XAML bindings) ---
        private bool _envArctic, _envCoast, _envDesert, _envForest, _envGrassland, _envHill, _envMountain, _envSwamp, _envUnderdark, _envUnderwater, _envUrban;

        // --- Monster Tags (hardcoded booleans for now, match your XAML bindings) ---
        private bool _tagAberration, _tagBeast, _tagCelestial, _tagConstruct, _tagDragon, _tagElemental, _tagFey, _tagFiend, _tagGiant, _tagHumanoid, _tagMonstrosity, _tagOoze, _tagPlant, _tagUndead;

        // --- Loot options ---
        private bool _lootNone = true;
        private bool _lootNormal;
        private bool _lootGoldOnly;
        private bool _magicItemsAllowed;

        public GeneratorWindowViewModel()
        {
            GenerateCommand = new RelayCommand(async () => await GenerateAsync(), CanGenerate);
        }

        // -------------------------
        // Core state / anti-spam
        // -------------------------
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged();
                RaiseCanExecuteChanged();
            }
        }

        private bool CanGenerate() => !IsBusy;

        // -------------------------
        // Party settings
        // -------------------------
        public int PartySize
        {
            get => _partySize;
            set
            {
                var clamped = Math.Clamp(value, 1, 10);
                if (_partySize == clamped) return;
                _partySize = clamped;
                OnPropertyChanged();
            }
        }

        public int PartyLevel
        {
            get => _partyLevel;
            set
            {
                var clamped = Math.Clamp(value, 1, 3);
                if (_partyLevel == clamped) return;
                _partyLevel = clamped;
                OnPropertyChanged();
            }
        }

        // -------------------------
        // Difficulty
        // -------------------------
        public bool IsEasy { get => _isEasy; set { if (_isEasy == value) return; _isEasy = value; OnPropertyChanged(); } }
        public bool IsMedium { get => _isMedium; set { if (_isMedium == value) return; _isMedium = value; OnPropertyChanged(); } }
        public bool IsHard { get => _isHard; set { if (_isHard == value) return; _isHard = value; OnPropertyChanged(); } }
        public bool IsDeadly { get => _isDeadly; set { if (_isDeadly == value) return; _isDeadly = value; OnPropertyChanged(); } }

        // -------------------------
        // Output
        // -------------------------
        public string ResultText
        {
            get => _resultText;
            set { if (_resultText == value) return; _resultText = value; OnPropertyChanged(); }
        }

        public string StatusText
        {
            get => _statusText;
            set { if (_statusText == value) return; _statusText = value; OnPropertyChanged(); }
        }

        public ICommand GenerateCommand { get; }

        // -------------------------
        // Environments (bindings)
        // -------------------------
        public bool EnvArctic { get => _envArctic; set { if (_envArctic == value) return; _envArctic = value; OnPropertyChanged(); } }
        public bool EnvCoast { get => _envCoast; set { if (_envCoast == value) return; _envCoast = value; OnPropertyChanged(); } }
        public bool EnvDesert { get => _envDesert; set { if (_envDesert == value) return; _envDesert = value; OnPropertyChanged(); } }
        public bool EnvForest { get => _envForest; set { if (_envForest == value) return; _envForest = value; OnPropertyChanged(); } }
        public bool EnvGrassland { get => _envGrassland; set { if (_envGrassland == value) return; _envGrassland = value; OnPropertyChanged(); } }
        public bool EnvHill { get => _envHill; set { if (_envHill == value) return; _envHill = value; OnPropertyChanged(); } }
        public bool EnvMountain { get => _envMountain; set { if (_envMountain == value) return; _envMountain = value; OnPropertyChanged(); } }
        public bool EnvSwamp { get => _envSwamp; set { if (_envSwamp == value) return; _envSwamp = value; OnPropertyChanged(); } }
        public bool EnvUnderdark { get => _envUnderdark; set { if (_envUnderdark == value) return; _envUnderdark = value; OnPropertyChanged(); } }
        public bool EnvUnderwater { get => _envUnderwater; set { if (_envUnderwater == value) return; _envUnderwater = value; OnPropertyChanged(); } }
        public bool EnvUrban { get => _envUrban; set { if (_envUrban == value) return; _envUrban = value; OnPropertyChanged(); } }

        // -------------------------
        // Monster tags (bindings)
        // -------------------------
        public bool TagAberration { get => _tagAberration; set { if (_tagAberration == value) return; _tagAberration = value; OnPropertyChanged(); } }
        public bool TagBeast { get => _tagBeast; set { if (_tagBeast == value) return; _tagBeast = value; OnPropertyChanged(); } }
        public bool TagCelestial { get => _tagCelestial; set { if (_tagCelestial == value) return; _tagCelestial = value; OnPropertyChanged(); } }
        public bool TagConstruct { get => _tagConstruct; set { if (_tagConstruct == value) return; _tagConstruct = value; OnPropertyChanged(); } }
        public bool TagDragon { get => _tagDragon; set { if (_tagDragon == value) return; _tagDragon = value; OnPropertyChanged(); } }
        public bool TagElemental { get => _tagElemental; set { if (_tagElemental == value) return; _tagElemental = value; OnPropertyChanged(); } }
        public bool TagFey { get => _tagFey; set { if (_tagFey == value) return; _tagFey = value; OnPropertyChanged(); } }
        public bool TagFiend { get => _tagFiend; set { if (_tagFiend == value) return; _tagFiend = value; OnPropertyChanged(); } }
        public bool TagGiant { get => _tagGiant; set { if (_tagGiant == value) return; _tagGiant = value; OnPropertyChanged(); } }
        public bool TagHumanoid { get => _tagHumanoid; set { if (_tagHumanoid == value) return; _tagHumanoid = value; OnPropertyChanged(); } }
        public bool TagMonstrosity { get => _tagMonstrosity; set { if (_tagMonstrosity == value) return; _tagMonstrosity = value; OnPropertyChanged(); } }
        public bool TagOoze { get => _tagOoze; set { if (_tagOoze == value) return; _tagOoze = value; OnPropertyChanged(); } }
        public bool TagPlant { get => _tagPlant; set { if (_tagPlant == value) return; _tagPlant = value; OnPropertyChanged(); } }
        public bool TagUndead { get => _tagUndead; set { if (_tagUndead == value) return; _tagUndead = value; OnPropertyChanged(); } }

        // -------------------------
        // Loot (bindings)
        // -------------------------
        public bool LootNone
        {
            get => _lootNone;
            set
            {
                if (_lootNone == value) return;
                _lootNone = value;
                OnPropertyChanged();

                if (value) MagicItemsAllowed = false;
            }
        }

        public bool LootNormal
        {
            get => _lootNormal;
            set
            {
                if (_lootNormal == value) return;
                _lootNormal = value;
                OnPropertyChanged();

                if (!value) MagicItemsAllowed = false;
            }
        }

        public bool LootGoldOnly
        {
            get => _lootGoldOnly;
            set
            {
                if (_lootGoldOnly == value) return;
                _lootGoldOnly = value;
                OnPropertyChanged();

                if (value) MagicItemsAllowed = false;
            }
        }

        public bool MagicItemsAllowed
        {
            get => _magicItemsAllowed;
            set
            {
                var newValue = LootNormal ? value : false;
                if (_magicItemsAllowed == newValue) return;
                _magicItemsAllowed = newValue;
                OnPropertyChanged();
            }
        }

        // -------------------------
        // PRIO 3: Collect selected tag names (fast MVP)
        // -------------------------
        private List<string> GetSelectedEnvironmentNames()
        {
            var list = new List<string>();

            if (EnvArctic) list.Add("Arctic");
            if (EnvCoast) list.Add("Coast");
            if (EnvDesert) list.Add("Desert");
            if (EnvForest) list.Add("Forest");
            if (EnvGrassland) list.Add("Grassland");
            if (EnvHill) list.Add("Hill");
            if (EnvMountain) list.Add("Mountain");
            if (EnvSwamp) list.Add("Swamp");
            if (EnvUnderdark) list.Add("Underdark");
            if (EnvUnderwater) list.Add("Underwater");
            if (EnvUrban) list.Add("Urban");

            return list;
        }

        private List<string> GetSelectedMonsterTypeNames()
        {
            var list = new List<string>();

            if (TagAberration) list.Add("Aberration");
            if (TagBeast) list.Add("Beast");
            if (TagCelestial) list.Add("Celestial");
            if (TagConstruct) list.Add("Construct");
            if (TagDragon) list.Add("Dragon");
            if (TagElemental) list.Add("Elemental");
            if (TagFey) list.Add("Fey");
            if (TagFiend) list.Add("Fiend");
            if (TagGiant) list.Add("Giant");
            if (TagHumanoid) list.Add("Humanoid");
            if (TagMonstrosity) list.Add("Monstrosity");
            if (TagOoze) list.Add("Ooze");
            if (TagPlant) list.Add("Plant");
            if (TagUndead) list.Add("Undead");

            return list;
        }

        // -------------------------
        // Generate (async + IsBusy)
        // -------------------------
        private async Task GenerateAsync()
        {
            try
            {
                IsBusy = true;
                StatusText = "Generating…";

                var difficulty =
                    IsDeadly ? "Deadly" :
                    IsHard ? "Hard" :
                    IsMedium ? "Medium" :
                    "Easy";

                var lootMode =
                    LootNone ? "No loot" :
                    LootGoldOnly ? "Gold only" :
                    "Normal loot";

                // PRIO 3: Grab selected filters (names). Service resolves them to TagIds.
                var selectedEnvNames = GetSelectedEnvironmentNames();
                var selectedTypeNames = GetSelectedMonsterTypeNames();

                var encounter = await Task.Run(() =>
                    _encounterService.CreateEncounterMonstersByBudget(
                        partySize: PartySize,
                        partyLevel: PartyLevel,
                        difficulty: difficulty,
                        lootMode: lootMode,
                        magicItemsAllowed: MagicItemsAllowed,
                        selectedEnvironmentNames: selectedEnvNames,
                        selectedMonsterTypeNames: selectedTypeNames));

                // STEP 5: Show debug output (EncounterService built this for us)
                // If DebugLog is empty for some reason, fall back to a simple message.
                ResultText = !string.IsNullOrWhiteSpace(encounter.DebugLog)
                    ? encounter.DebugLog
                    : "(No debug log available)";

                StatusText = "Done";
            }
            catch (Exception ex)
            {
                StatusText = "Error";
                ResultText = $"ERROR:\n{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        // -------------------------
        // INotifyPropertyChanged
        // -------------------------
        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private void RaiseCanExecuteChanged()
        {
            if (GenerateCommand is RelayCommand rc)
                rc.RaiseCanExecuteChanged();
        }
    }
}
