// File: ViewModels/GeneratorWindowViewModel.cs
// Swenglish mode: super basic MVP VM så du får bindings + command att funka direkt.

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Dnd_Encounter_Generator.Commands;

namespace Dnd_Encounter_Generator.ViewModels
{
    public class GeneratorWindowViewModel : INotifyPropertyChanged
    {
        private int _partySize = 4;     // MVP default
        private int _partyLevel = 1;    // MVP default (1-3)

        private bool _isEasy = true;
        private bool _isMedium;
        private bool _isHard;
        private bool _isDeadly;

        private string _resultText = "Ready. Set party + filters, then hit GENERATE.";
        private string _statusText = "";

        // --- Environments (hardcoded booleans for now, match your XAML bindings) ---
        public bool EnvArctic { get => _envArctic; set { _envArctic = value; OnPropertyChanged(); } }
        public bool EnvCoast { get => _envCoast; set { _envCoast = value; OnPropertyChanged(); } }
        public bool EnvDesert { get => _envDesert; set { _envDesert = value; OnPropertyChanged(); } }
        public bool EnvForest { get => _envForest; set { _envForest = value; OnPropertyChanged(); } }
        public bool EnvGrassland { get => _envGrassland; set { _envGrassland = value; OnPropertyChanged(); } }
        public bool EnvHill { get => _envHill; set { _envHill = value; OnPropertyChanged(); } }
        public bool EnvMountain { get => _envMountain; set { _envMountain = value; OnPropertyChanged(); } }
        public bool EnvSwamp { get => _envSwamp; set { _envSwamp = value; OnPropertyChanged(); } }
        public bool EnvUnderdark { get => _envUnderdark; set { _envUnderdark = value; OnPropertyChanged(); } }
        public bool EnvUnderwater { get => _envUnderwater; set { _envUnderwater = value; OnPropertyChanged(); } }
        public bool EnvUrban { get => _envUrban; set { _envUrban = value; OnPropertyChanged(); } }

        private bool _envArctic, _envCoast, _envDesert, _envForest, _envGrassland, _envHill, _envMountain, _envSwamp, _envUnderdark, _envUnderwater, _envUrban;

        // --- Monster Tags (hardcoded booleans for now, match your XAML bindings) ---
        public bool TagAberration { get => _tagAberration; set { _tagAberration = value; OnPropertyChanged(); } }
        public bool TagBeast { get => _tagBeast; set { _tagBeast = value; OnPropertyChanged(); } }
        public bool TagCelestial { get => _tagCelestial; set { _tagCelestial = value; OnPropertyChanged(); } }
        public bool TagConstruct { get => _tagConstruct; set { _tagConstruct = value; OnPropertyChanged(); } }
        public bool TagDragon { get => _tagDragon; set { _tagDragon = value; OnPropertyChanged(); } }
        public bool TagElemental { get => _tagElemental; set { _tagElemental = value; OnPropertyChanged(); } }
        public bool TagFey { get => _tagFey; set { _tagFey = value; OnPropertyChanged(); } }
        public bool TagFiend { get => _tagFiend; set { _tagFiend = value; OnPropertyChanged(); } }
        public bool TagGiant { get => _tagGiant; set { _tagGiant = value; OnPropertyChanged(); } }
        public bool TagHumanoid { get => _tagHumanoid; set { _tagHumanoid = value; OnPropertyChanged(); } }
        public bool TagMonstrosity { get => _tagMonstrosity; set { _tagMonstrosity = value; OnPropertyChanged(); } }
        public bool TagOoze { get => _tagOoze; set { _tagOoze = value; OnPropertyChanged(); } }
        public bool TagPlant { get => _tagPlant; set { _tagPlant = value; OnPropertyChanged(); } }
        public bool TagUndead { get => _tagUndead; set { _tagUndead = value; OnPropertyChanged(); } }

        private bool _tagAberration, _tagBeast, _tagCelestial, _tagConstruct, _tagDragon, _tagElemental, _tagFey, _tagFiend, _tagGiant, _tagHumanoid, _tagMonstrosity, _tagOoze, _tagPlant, _tagUndead;

        // --- Loot options (match your XAML bindings) ---
        private bool _lootNone = true;
        private bool _lootGoldOnly;
        private bool _lootMagicAllowed;

        public bool LootNone { get => _lootNone; set { _lootNone = value; OnPropertyChanged(); } }
        public bool LootGoldOnly { get => _lootGoldOnly; set { _lootGoldOnly = value; OnPropertyChanged(); } }
        public bool LootMagicAllowed { get => _lootMagicAllowed; set { _lootMagicAllowed = value; OnPropertyChanged(); } }

        public GeneratorWindowViewModel()
        {
            GenerateCommand = new RelayCommand(Generate, CanGenerate);

        }

        public int PartySize
        {
            get => _partySize;
            set
            {
                var clamped = Math.Clamp(value, 1, 10);
                if (_partySize == clamped) return;
                _partySize = clamped;
                OnPropertyChanged();
                RaiseCanExecuteChanged();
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
                RaiseCanExecuteChanged();
            }
        }

        public bool IsEasy { get => _isEasy; set { _isEasy = value; OnPropertyChanged(); } }
        public bool IsMedium { get => _isMedium; set { _isMedium = value; OnPropertyChanged(); } }
        public bool IsHard { get => _isHard; set { _isHard = value; OnPropertyChanged(); } }
        public bool IsDeadly { get => _isDeadly; set { _isDeadly = value; OnPropertyChanged(); } }

        public string ResultText
        {
            get => _resultText;
            set { _resultText = value; OnPropertyChanged(); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        public ICommand GenerateCommand { get; }

        private bool CanGenerate()
        {
            // MVP: always true. Sen kan du lägga "isBusy" etc.
            return true;
        }

        private void Generate()
        {
            StatusText = "Generating…";

            var difficulty =
                IsDeadly ? "Deadly" :
                IsHard ? "Hard" :
                IsMedium ? "Medium" :
                "Easy";

            // MVP: just echo settings to prove UI + binding + command works.
            ResultText =
                $"Party Size: {PartySize}\n" +
                $"Party Level: {PartyLevel}\n" +
                $"Difficulty: {difficulty}\n\n" +
                $"Environments selected: {CountSelectedEnvironments()}\n" +
                $"Monster tags selected: {CountSelectedMonsterTags()}\n" +
                $"Loot option: {GetLootOption()}\n\n" +
                $"Next step: load monsters from DB + filter + build encounter.";

            StatusText = "Done";
        }

        private int CountSelectedEnvironments()
        {
            int count = 0;
            if (EnvArctic) count++;
            if (EnvCoast) count++;
            if (EnvDesert) count++;
            if (EnvForest) count++;
            if (EnvGrassland) count++;
            if (EnvHill) count++;
            if (EnvMountain) count++;
            if (EnvSwamp) count++;
            if (EnvUnderdark) count++;
            if (EnvUnderwater) count++;
            if (EnvUrban) count++;
            return count;
        }

        private int CountSelectedMonsterTags()
        {
            int count = 0;
            if (TagAberration) count++;
            if (TagBeast) count++;
            if (TagCelestial) count++;
            if (TagConstruct) count++;
            if (TagDragon) count++;
            if (TagElemental) count++;
            if (TagFey) count++;
            if (TagFiend) count++;
            if (TagGiant) count++;
            if (TagHumanoid) count++;
            if (TagMonstrosity) count++;
            if (TagOoze) count++;
            if (TagPlant) count++;
            if (TagUndead) count++;
            return count;
        }

        private string GetLootOption()
        {
            if (LootMagicAllowed) return "Magic allowed";
            if (LootGoldOnly) return "Gold only";
            return "No loot";
        }

        // --- INotifyPropertyChanged boilerplate ---
        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        // If your RelayCommand supports RaiseCanExecuteChanged, we can call it.
        // If not, this method can be empty (still works for MVP).
        private void RaiseCanExecuteChanged()
        {
            if (GenerateCommand is RelayCommand rc)
            {
                rc.RaiseCanExecuteChanged();
            }
        }
    }
}
