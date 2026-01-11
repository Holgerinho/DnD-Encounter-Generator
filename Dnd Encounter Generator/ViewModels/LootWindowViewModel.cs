using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Commands;

namespace Dnd_Encounter_Generator.ViewModels;


public class LootWindowViewModel : INotifyPropertyChanged
{
    public ObservableCollection<LootDisplayItem> LootItems { get; } = new();

    private LootDisplayItem? _selectedLootItem;
    public LootDisplayItem? SelectedLootItem
    {
        get => _selectedLootItem;
        set
        {
            if (_selectedLootItem == value) return;
            _selectedLootItem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLootSelected));

            // När man väljer ett item: bygg en edit-kopia
            BuildSelectedLootCopyFromSelection();
        }
    }

    public bool IsLootSelected => SelectedLootItem != null;

    // Detaljpanelen binder mot denna
    private LootItem? _selectedLoot;
    public LootItem? SelectedLoot
    {
        get => _selectedLoot;
        private set
        {
            _selectedLoot = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(SelectedLootValue));
            SyncRarityBoolsFromSelectedLoot();
        }
    }
    public int SelectedLootValue
    {
        get => SelectedLoot?.Value ?? 0;
        set
        {
            if (SelectedLoot == null) return;

            // clamp
            var clamped = Math.Clamp(value, 0, 10000);
            if (SelectedLoot.Value == clamped) return;

            SelectedLoot.Value = clamped;

            // uppdatera både textbox (binder hit) och slider (binder till SelectedLoot.Value)
            OnPropertyChanged(nameof(SelectedLootValue));
            OnPropertyChanged(nameof(SelectedLoot));
            OnPropertyChanged(nameof(SelectedLootValueText));
        }
    }

    public string SelectedLootValueText
    {
        get => (SelectedLoot?.Value ?? 0).ToString();
        set
        {
            if (SelectedLoot == null) return;

            // tomt = behandla som 0 (eller låt den vara tom om du vill)
            if (string.IsNullOrWhiteSpace(value))
            {
                SelectedLootValue = 0;
                OnPropertyChanged(nameof(SelectedLootValueText));
                return;
            }

            // pars:a som long (eller decimal) så vi aldrig overflow:ar här
            if (!long.TryParse(value, out var parsed))
            {
                // ogiltigt -> återställ text till senast giltiga
                OnPropertyChanged(nameof(SelectedLootValueText));
                return;
            }

            // clamp i long-domänen först
            parsed = Math.Clamp(parsed, 0L, 10000L);

            // sätt via din befintliga int-property
            SelectedLootValue = (int)parsed;

            // se till att textboxen visar clampat värde
            OnPropertyChanged(nameof(SelectedLootValueText));
        }
    }

    // UI-texts som din XAML använder
    public string StatusText => SelectedLoot == null ? "Select an item." : $"Selected: {SelectedLoot.Name}";
    public string ModeText => IsInEditMode ? (IsCreating ? "NEW MODE" : "EDIT MODE") : "VIEW MODE";

    // Edit state som din XAML använder
    private bool _isEditing;
    public bool IsEditing
    {
        get => _isEditing;
        private set { _isEditing = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsInEditMode)); OnPropertyChanged(nameof(ModeText)); }
    }

    private bool _isCreating;
    public bool IsCreating
    {
        get => _isCreating;
        private set { _isCreating = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsInEditMode)); OnPropertyChanged(nameof(ModeText)); }
    }

    public bool IsInEditMode => IsEditing || IsCreating;

    // Commands som din XAML binder till
    public ICommand NewCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand HomeCommand { get; }   // kan vara stub om ni kör Click-handlers
    public ICommand BackCommand { get; }   // kan vara stub

    public LootWindowViewModel()
    {
        NewCommand = new RelayCommand(StartNew);
        EditCommand = new RelayCommand(StartEdit, () => IsLootSelected);
        DeleteCommand = new RelayCommand(async () => await DeleteAsync(), () => IsLootSelected);

        SaveCommand = new RelayCommand(async () => await SaveAsync(), () => IsInEditMode && SelectedLoot != null);
        CancelCommand = new RelayCommand(Cancel, () => IsInEditMode);

        // Ni har Click-handlers i XAML, men bindings kräver att props finns:
        HomeCommand = new RelayCommand(() => { });
        BackCommand = new RelayCommand(() => { });
    }

    public async Task LoadAsync()
    {
        using var db = new AppDbContextFactory().CreateDbContext();

        var loot = await db.LootItems
            .AsNoTracking()
            .OrderBy(l => l.Name)
            .ToListAsync();

        LootItems.Clear();
        foreach (var l in loot)
            LootItems.Add(new LootDisplayItem(l));

        SelectedLootItem = null;
        SelectedLoot = null;
        IsEditing = false;
        IsCreating = false;
    }

    private void BuildSelectedLootCopyFromSelection()
    {
        if (SelectedLootItem == null)
        {
            SelectedLoot = null;
            IsEditing = false;
            IsCreating = false;
            RaiseCommandStates();
            return;
        }

        var src = SelectedLootItem.Loot;

        // Gör en kopia så ni inte ändrar listans object direkt
        SelectedLoot = new LootItem
        {
            Id = src.Id,
            Name = src.Name,
            Description = src.Description,
            Value = src.Value,
            Rarity = src.Rarity,
            AttunementRequired = src.AttunementRequired
        };

        IsEditing = false;
        IsCreating = false;
        RaiseCommandStates();
    }

    private void StartEdit()
    {
        if (SelectedLoot == null) return;
        IsEditing = true;
        IsCreating = false;
        RaiseCommandStates();
    }

    private void StartNew()
    {
        SelectedLootItem = null;

        SelectedLoot = new LootItem
        {
            Name = "",
            Description = "",
            Value = 0,
            Rarity = "Common",
            AttunementRequired = false
        };

        IsCreating = true;
        IsEditing = false;
        RaiseCommandStates();
    }

    private void Cancel()
    {
        IsEditing = false;
        IsCreating = false;

        // Återställ till vald item (om någon)
        if (SelectedLootItem != null)
            BuildSelectedLootCopyFromSelection();

        RaiseCommandStates();
    }

    private async Task SaveAsync()
    {
        if (SelectedLoot == null) return;

        using var db = new AppDbContextFactory().CreateDbContext();

        if (IsCreating)
        {
            var entity = new LootItem
            {
                Name = SelectedLoot.Name,
                Description = SelectedLoot.Description,
                Value = SelectedLoot.Value,
                Rarity = SelectedLoot.Rarity,
                AttunementRequired = SelectedLoot.AttunementRequired
            };

            db.LootItems.Add(entity);
            await db.SaveChangesAsync();
        }
        else
        {
            var entity = await db.LootItems.FirstAsync(x => x.Id == SelectedLoot.Id);

            entity.Name = SelectedLoot.Name;
            entity.Description = SelectedLoot.Description;
            entity.Value = SelectedLoot.Value;
            entity.Rarity = SelectedLoot.Rarity;
            entity.AttunementRequired = SelectedLoot.AttunementRequired;

            await db.SaveChangesAsync();
        }

        await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        if (SelectedLootItem == null) return;

        using var db = new AppDbContextFactory().CreateDbContext();
        var entity = await db.LootItems.FirstAsync(x => x.Id == SelectedLootItem.Id);
        db.LootItems.Remove(entity);
        await db.SaveChangesAsync();

        await LoadAsync();
    }

    // ---------------- Rarity RadioButtons ----------------

    public bool RarityNonMagical { get => GetRarity("Non-magical"); set => SetRarity(value, "Non-magical"); }
    public bool RarityCommon { get => GetRarity("Common"); set => SetRarity(value, "Common"); }
    public bool RarityUncommon { get => GetRarity("Uncommon"); set => SetRarity(value, "Uncommon"); }
    public bool RarityRare { get => GetRarity("Rare"); set => SetRarity(value, "Rare"); }
    public bool RarityVeryRare { get => GetRarity("Very Rare"); set => SetRarity(value, "Very Rare"); }
    public bool RarityLegendary { get => GetRarity("Legendary"); set => SetRarity(value, "Legendary"); }

    private bool GetRarity(string value)
        => SelectedLoot != null && string.Equals(SelectedLoot.Rarity, value, StringComparison.OrdinalIgnoreCase);

    private void SetRarity(bool isChecked, string value)
    {
        if (!isChecked || SelectedLoot == null) return;
        SelectedLoot.Rarity = value;
        OnPropertyChanged(nameof(SelectedLoot));
        SyncRarityBoolsFromSelectedLoot();
    }

    private void SyncRarityBoolsFromSelectedLoot()
    {
        OnPropertyChanged(nameof(RarityNonMagical));
        OnPropertyChanged(nameof(RarityCommon));
        OnPropertyChanged(nameof(RarityUncommon));
        OnPropertyChanged(nameof(RarityRare));
        OnPropertyChanged(nameof(RarityVeryRare));
        OnPropertyChanged(nameof(RarityLegendary));
    }

    private void RaiseCommandStates()
    {
        (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsInEditMode));
    }

    // Wrapper för listan
    public class LootDisplayItem
    {
        public LootItem Loot { get; }

        public int Id => Loot.Id;
        public string Name => Loot.Name;
        public string Rarity => Loot.Rarity;

        public LootDisplayItem(LootItem loot) => Loot = loot;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
