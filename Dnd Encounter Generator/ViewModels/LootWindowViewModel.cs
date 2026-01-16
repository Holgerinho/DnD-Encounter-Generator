using System.Windows;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Commands;
using System.Threading.Tasks;

namespace Dnd_Encounter_Generator.ViewModels;


public class LootWindowViewModel : INotifyPropertyChanged
{
    public ObservableCollection<LootDisplayItem> LootItems { get; } = new();

    private LootDisplayItem? _selectedLootItem;
    private LootDisplayItem? _previousLootItem;
    private bool _isRevertingSelection;
    public LootDisplayItem? SelectedLootItem
    {
        get => _selectedLootItem;
        set
        {
            if (_selectedLootItem == value) return;

            // Om vi själva håller på att reverta selection, tillåt uppdatering utan block
            if (_isRevertingSelection)
            {
                _selectedLootItem = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsLootSelected));
                BuildSelectedLootCopyFromSelection();
                return;
            }

            // Spara "förra" selection ifall vi behöver reverta
            _previousLootItem = _selectedLootItem;

            // Blockera om osparade ändringar finns
            if (IsInEditMode && HasUnsavedChanges)
            {
                RequireSaveOrCancelAttention();

                // Revert selection på nästa UI-tick (stabilt i WPF)
                _isRevertingSelection = true;
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _selectedLootItem = _previousLootItem;
                    OnPropertyChanged(nameof(SelectedLootItem));
                    _isRevertingSelection = false;
                }));

                return;
            }

            // Tillåt normalt byte
            _selectedLootItem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLootSelected));

            BuildSelectedLootCopyFromSelection();
        }
    }


    public bool IsLootSelected => SelectedLootItem != null;

    private LootItem? _originalSnapshot;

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
            OnPropertyChanged(nameof(SelectedLootName));
            OnPropertyChanged(nameof(SelectedLootDescription));
            OnPropertyChanged(nameof(SelectedLootAttunementRequired));
            OnPropertyChanged(nameof(SelectedLootValueText));
            OnPropertyChanged(nameof(HasUnsavedChanges));
            RaiseCommandStates();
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
            OnPropertyChanged(nameof(HasUnsavedChanges));
            RaiseCommandStates();
        }
    }

    public string SelectedLootName
    {
        get => SelectedLoot?.Name ?? "";
        set
        {
            if (SelectedLoot == null) return;
            if (SelectedLoot.Name == value) return;
            SelectedLoot.Name = value;
            OnPropertyChanged(nameof(SelectedLootName));
            OnPropertyChanged(nameof(HasUnsavedChanges));
            RaiseCommandStates();
        }
    }

    public string SelectedLootDescription
    {
        get => SelectedLoot?.Description ?? "";
        set
        {
            if (SelectedLoot == null) return;
            if (SelectedLoot.Description == value) return;
            SelectedLoot.Description = value;
            OnPropertyChanged(nameof(SelectedLootDescription));
            OnPropertyChanged(nameof(HasUnsavedChanges));
            RaiseCommandStates();
        }
    }

    public bool SelectedLootAttunementRequired
    {
        get => SelectedLoot?.AttunementRequired ?? false;
        set
        {
            if (SelectedLoot == null) return;
            if (SelectedLoot.AttunementRequired == value) return;
            SelectedLoot.AttunementRequired = value;
            OnPropertyChanged(nameof(SelectedLootAttunementRequired));
            OnPropertyChanged(nameof(HasUnsavedChanges));
            RaiseCommandStates();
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
    public string StatusText
    => SelectedLoot == null
        ? "Select an item."
        : SelectedLoot.IsOfficial
            ? $"Selected: {SelectedLoot.Name} (Official) — you can’t edit/delete official items."
            : $"Selected: {SelectedLoot.Name}";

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

    public bool HasUnsavedChanges
    {
        get
        {
            if (SelectedLoot == null || _originalSnapshot == null) return false;
            return !LootEquals(SelectedLoot, _originalSnapshot);
        }
    }

    private bool _needsAttention;

    private bool HasValidLootName
    => SelectedLoot != null && !string.IsNullOrWhiteSpace(SelectedLoot.Name);


    public bool NeedsAttention
    {
        get => _needsAttention;
        private set
        {
            if (_needsAttention == value) return;
            _needsAttention = value;
            OnPropertyChanged();
        }
    }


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
        EditCommand = new RelayCommand(StartEdit, () => IsLootSelected && SelectedLoot?.IsOfficial == false);
        DeleteCommand = new RelayCommand(async () => await DeleteAsync(), () => IsLootSelected && SelectedLoot?.IsOfficial == false);
        SaveCommand = new RelayCommand(async () => await SaveAsync(), () => IsInEditMode && SelectedLoot != null);
        CancelCommand = new RelayCommand(Cancel, () => IsInEditMode);

        // Ni har Click-handlers i XAML, men bindings kräver att props finns:
        HomeCommand = new RelayCommand(() => { });
        BackCommand = new RelayCommand(() => { });
    }

    public async Task LoadAsync(int? selectLootId = null)
    {
        using var db = new AppDbContextFactory().CreateDbContext();

        var loot = await db.LootItems
            .AsNoTracking()
            .OrderBy(l => l.Name)
            .ToListAsync();

        LootItems.Clear();
        foreach (var l in loot)
            LootItems.Add(new LootDisplayItem(l));

        IsEditing = false;
        IsCreating = false;

        if (selectLootId.HasValue)
        {
            SelectedLootItem = LootItems.FirstOrDefault(x => x.Id == selectLootId.Value);
            // SelectedLoot byggs automatiskt via SelectedLootItem-settern
        }
        else
        {
            SelectedLootItem = null;
            SelectedLoot = null;
        }
    }


    private void BuildSelectedLootCopyFromSelection()
    {
        if (SelectedLootItem == null)
        {
            SelectedLoot = null;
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
            AttunementRequired = src.AttunementRequired,
            IsOfficial = src.IsOfficial
        };

        CaptureSnapshot();
        RaiseCommandStates();
    }

    private void StartEdit()
    {
        if (IsInEditMode)
        {
            RequireSaveOrCancelAttention();
            return;
        }

        if (SelectedLoot == null) return;

        IsEditing = true;
        IsCreating = false;
        CaptureSnapshot();
        RaiseCommandStates();
    }

    private void StartNew()
    {
        if (BlockActionIfUnsaved()) return;
        SelectedLootItem = null;

        SelectedLoot = new LootItem
        {
            Name = "",
            Description = "",
            Value = 0,
            Rarity = "Common",
            AttunementRequired = false,
            IsOfficial = false
        };

        IsCreating = true;
        IsEditing = false;
        CaptureSnapshot();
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

        // VALIDATION
        if (string.IsNullOrWhiteSpace(SelectedLoot.Name))
        {
            NameNeedsAttention = true;
            await Task.Delay(250);
            NameNeedsAttention = false;
            return;
        }

        if (SelectedLoot.Value <= 0)
        {
            TriggerValueAttention();
            return;
        }

        int? savedId = null;
        using var db = new AppDbContextFactory().CreateDbContext();

        if (IsCreating)
        {
            var entity = new LootItem
            {
                Name = SelectedLoot.Name.Trim(),
                Description = SelectedLoot.Description,
                Value = SelectedLoot.Value,
                Rarity = SelectedLoot.Rarity,
                AttunementRequired = SelectedLoot.AttunementRequired,
                IsOfficial = false
            };

            db.LootItems.Add(entity);
            await db.SaveChangesAsync();
            savedId = entity.Id;
        }
        else
        {
            var entity = await db.LootItems.FirstAsync(x => x.Id == SelectedLoot.Id);

            entity.Name = SelectedLoot.Name.Trim();
            entity.Description = SelectedLoot.Description;
            entity.Value = SelectedLoot.Value;
            entity.Rarity = SelectedLoot.Rarity;
            entity.AttunementRequired = SelectedLoot.AttunementRequired;

            await db.SaveChangesAsync();
            savedId = entity.Id;
        }

        await LoadAsync(savedId);
    }


    private async Task DeleteAsync()
    {
        // If you're in Edit/New mode, don't allow delete — blink Save/Cancel to explain why.
        if (IsInEditMode)
        {
            RequireSaveOrCancelAttention();
            return;
        }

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
        OnPropertyChanged(nameof(HasUnsavedChanges));
        RaiseCommandStates();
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
        (NewCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsInEditMode));
    }

    private static bool LootEquals(LootItem a, LootItem b)
    {
        return a.Name == b.Name
            && a.Description == b.Description
            && a.Value == b.Value
            && a.Rarity == b.Rarity
            && a.AttunementRequired == b.AttunementRequired;
    }

    private void CaptureSnapshot()
    {
        if (SelectedLoot == null)
        {
            _originalSnapshot = null;
            OnPropertyChanged(nameof(HasUnsavedChanges));
            return;
        }

        _originalSnapshot = new LootItem
        {
            Id = SelectedLoot.Id,
            Name = SelectedLoot.Name,
            Description = SelectedLoot.Description,
            Value = SelectedLoot.Value,
            Rarity = SelectedLoot.Rarity,
            AttunementRequired = SelectedLoot.AttunementRequired
        };

        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    public void RequireSaveOrCancelAttention()
    {
        // blink bara om det faktiskt finns osparat och vi är i edit/new
        if (!IsInEditMode || !HasUnsavedChanges) return;

        NeedsAttention = true;

        // Stäng av efter en stund så man kan trigga igen
        _ = Task.Run(async () =>
        {
            await Task.Delay(1200);
            Application.Current.Dispatcher.Invoke(() => NeedsAttention = false);
        });
    }

    private bool BlockActionIfUnsaved()
    {
        if (IsInEditMode && HasUnsavedChanges)
        {
            RequireSaveOrCancelAttention();
            return true;
        }
        return false;
    }

    private bool _nameNeedsAttention;
    public bool NameNeedsAttention
    {
        get => _nameNeedsAttention;
        set { _nameNeedsAttention = value; OnPropertyChanged(); }
    }

    private async Task BlinkAsync(params Action[] setTrueActions)
    {
        // slå på blink-flagga(or)
        foreach (var a in setTrueActions) a();

        // stäng av efter en kort stund
        await Task.Delay(250);
        NameNeedsAttention = false;
    }

    private bool _valueNeedsAttention;
    public bool ValueNeedsAttention
    {
        get => _valueNeedsAttention;
        private set
        {
            if (_valueNeedsAttention == value) return;
            _valueNeedsAttention = value;
            OnPropertyChanged();
        }
    }

    private void TriggerValueAttention()
    {
        ValueNeedsAttention = true;

        _ = Task.Run(async () =>
        {
            await Task.Delay(1200);
            Application.Current.Dispatcher.Invoke(() => ValueNeedsAttention = false);
        });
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
