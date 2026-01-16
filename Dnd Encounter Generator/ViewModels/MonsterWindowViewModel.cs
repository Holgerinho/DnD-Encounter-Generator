using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Data.Junctions;
using Dnd_Encounter_Generator.Commands;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows;
using System.Threading.Tasks;

namespace Dnd_Encounter_Generator.ViewModels;

public class MonsterWindowViewModel : INotifyPropertyChanged
{
    private bool _isLoading;

    // === Collections ===
    public ObservableCollection<MonsterViewModel> Monsters { get; } = new();

    // === Selected Monster ===
    private MonsterViewModel? _selectedMonster;
    public MonsterViewModel? SelectedMonster
    {
        get => _selectedMonster;
        set
        {
            // Om vi försöker byta monster medan vi är i edit/create mode
            if (!_isLoading && IsInEditMode && value != _selectedMonster && _selectedMonster != null)
            {
                System.Windows.MessageBox.Show(
                    "You have unsaved changes. Please save your work or press Cancel before switching to another monster.",
                    "Unsaved Changes",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);

                return;
            }

            if (_selectedMonster == value) return;
            _selectedMonster = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsMonsterSelected));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(ModeText));

            // Uppdatera command states
            ((RelayCommand)EditCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        }
    }

    // === State Properties ===
    private bool _isEditing;
    public bool IsEditing
    {
        get => _isEditing;
        set
        {
            if (_isEditing == value) return;
            _isEditing = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsInEditMode));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(ModeText));

            ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
            ((RelayCommand)CancelCommand).RaiseCanExecuteChanged();
            ((RelayCommand)EditCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        }
    }

    private bool _isCreating;
    public bool IsCreating
    {
        get => _isCreating;
        set
        {
            if (_isCreating == value) return;
            _isCreating = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsInEditMode));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(ModeText));

            ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
            ((RelayCommand)CancelCommand).RaiseCanExecuteChanged();
            ((RelayCommand)EditCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        }
    }

    // === Computed Properties ===
    public bool IsMonsterSelected => SelectedMonster != null;
    public bool IsInEditMode => IsEditing || IsCreating;

    // PRIO: add hint when official is selected (explains why Edit/Delete are disabled)
    public string StatusText
    {
        get
        {
            if (IsCreating) return "Creating New Monster";
            if (IsEditing) return $"Editing: {SelectedMonster?.Name}";

            if (IsMonsterSelected)
            {
                if (SelectedMonster?.IsOfficial == true)
                    return $"Selected: {SelectedMonster?.Name} (Official) — you can’t edit/delete official monsters.";

                return $"Selected: {SelectedMonster?.Name}";
            }

            return "No Monster Selected";
        }
    }

    public string ModeText
    {
        get
        {
            if (IsCreating) return "Fill in the details and click Save (NEW MODE)";
            if (IsEditing) return "Modify the details and click Save (EDIT MODE)";
            if (IsMonsterSelected) return "Viewing selected monster (VIEW MODE)";
            return "Select a monster or click New";
        }
    }

    private bool _nameNeedsAttention;
    public bool NameNeedsAttention
    {
        get => _nameNeedsAttention;
        private set { _nameNeedsAttention = value; OnPropertyChanged(); }
    }

    private bool _xpNeedsAttention;
    public bool XpNeedsAttention
    {
        get => _xpNeedsAttention;
        private set { _xpNeedsAttention = value; OnPropertyChanged(); }
    }

    private void TriggerNameAttention()
    {
        NameNeedsAttention = true;
        _ = Task.Run(async () =>
        {
            await Task.Delay(1200);
            Application.Current.Dispatcher.Invoke(() => NameNeedsAttention = false);
        });
    }

    private void TriggerXpAttention()
    {
        XpNeedsAttention = true;
        _ = Task.Run(async () =>
        {
            await Task.Delay(1200);
            Application.Current.Dispatcher.Invoke(() => XpNeedsAttention = false);
        });
    }

    // === Commands ===
    public ICommand NewCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand HomeCommand { get; }
    public ICommand BackCommand { get; }

    // === Events ===
    public event EventHandler<WindowNavigationEventArgs>? NavigationRequested;
    public event PropertyChangedEventHandler? PropertyChanged;

    // === Cache för tags (används vid save) ===
    private List<EnvironmentTag> _allEnvironmentTags = new();
    private List<MonsterTypeTag> _allMonsterTypeTags = new();

    // === Constructor ===
    public MonsterWindowViewModel()
    {
        NewCommand = new RelayCommand(ExecuteNew);
        EditCommand = new RelayCommand(ExecuteEdit, () =>
            IsMonsterSelected && SelectedMonster?.IsOfficial == false && !IsInEditMode);
        DeleteCommand = new RelayCommand(ExecuteDelete, () =>
            IsMonsterSelected && SelectedMonster?.IsOfficial == false && !IsInEditMode);
        SaveCommand = new RelayCommand(ExecuteSave, () => IsInEditMode);
        CancelCommand = new RelayCommand(ExecuteCancel, () => IsInEditMode);
        HomeCommand = new RelayCommand(ExecuteHome);
        BackCommand = new RelayCommand(ExecuteLoot);
    }

    // === Public Methods ===
    public async Task LoadAsync()
    {
        _isLoading = true;
        try
        {
            using var db = new AppDbContextFactory().CreateDbContext();

            _allEnvironmentTags = await db.EnvironmentTags.ToListAsync();
            _allMonsterTypeTags = await db.MonsterTypeTags.ToListAsync();

            var monsters = await db.Monsters
                .Include(m => m.Environments).ThenInclude(e => e.EnvironmentTag)
                .Include(m => m.Types).ThenInclude(t => t.MonsterTypeTag)
                .AsNoTracking()
                .OrderBy(m => m.Name)
                .ToListAsync();

            Monsters.Clear();
            foreach (var m in monsters)
                Monsters.Add(new MonsterViewModel(m));

            SelectedMonster = null;
        }
        finally
        {
            _isLoading = false;
        }
    }

    // === Command Implementations ===
    private void ExecuteNew()
    {
        // Skapar en MonsterViewModel som wrappar en ny Monster
        var newMonster = new Monster
        {
            Name = "New Monster",
            HP = 10,
            AC = 10,
            XP = 0,
            IsOfficial = false
        };
        SelectedMonster = new MonsterViewModel(newMonster);
        IsCreating = true;
    }

    private void ExecuteEdit()
    {
        if (SelectedMonster == null) return;
        IsEditing = true;
    }

    private async void ExecuteDelete()
    {
        if (SelectedMonster == null) return;

        using var db = new AppDbContextFactory().CreateDbContext();

        // Använder Id från MonsterViewModel
        var monsterToDelete = await db.Monsters.FindAsync(SelectedMonster.Id);
        if (monsterToDelete != null)
        {
            db.Monsters.Remove(monsterToDelete);
            await db.SaveChangesAsync();
        }

        await LoadAsync();
    }

    private async void ExecuteSave()
    {
        int? savedMonsterId = null;

        if (SelectedMonster == null) return;

        // VALIDATION: Name krävs
        if (string.IsNullOrWhiteSpace(SelectedMonster.Name))
        {
            TriggerNameAttention();
            return;
        }

        // VALIDATION: användaren måste ha ändrat XP
        if (!SelectedMonster.XpWasChanged)
        {
            TriggerXpAttention();
            return;
        }

        using var db = new AppDbContextFactory().CreateDbContext();

        if (IsCreating)
        {
            // Använder ToEntity() för att få den underliggande Monster-entiteten
            var entity = SelectedMonster.ToEntity();

            // Skapa ny monster med samma värden
            var newMonster = new Monster
            {
                Name = entity.Name,
                HP = entity.HP,
                AC = entity.AC,
                XP = entity.XP,
                Description = entity.Description,
                IsOfficial = false
            };

            // Lägg till environment tags
            foreach (var env in entity.Environments)
            {
                var tagId = _allEnvironmentTags.FirstOrDefault(t => t.Name == env.EnvironmentTag?.Name)?.Id;
                if (tagId.HasValue)
                {
                    newMonster.Environments.Add(new MonsterEnvironmentJT
                    {
                        Monster = newMonster,
                        EnvironmentTagId = tagId.Value
                    });
                }
            }

            // Lägg till monster type tags
            foreach (var type in entity.Types)
            {
                var tagId = _allMonsterTypeTags.FirstOrDefault(t => t.Name == type.MonsterTypeTag?.Name)?.Id;
                if (tagId.HasValue)
                {
                    newMonster.Types.Add(new MonsterTypeJT
                    {
                        Monster = newMonster,
                        MonsterTypeTagId = tagId.Value
                    });
                }
            }

            db.Monsters.Add(newMonster);
            await db.SaveChangesAsync();

            savedMonsterId = newMonster.Id;
        }
        else if (IsEditing)
        {
            // Använder ToEntity() för att få den underliggande Monster-entiteten
            var entity = SelectedMonster.ToEntity();

            // Uppdatera befintlig monster
            var existingMonster = await db.Monsters
                .Include(m => m.Environments)
                .Include(m => m.Types)
                .FirstOrDefaultAsync(m => m.Id == entity.Id);

            if (existingMonster != null)
            {
                // Uppdatera grundläggande properties
                existingMonster.Name = entity.Name;
                existingMonster.HP = entity.HP;
                existingMonster.AC = entity.AC;
                existingMonster.XP = entity.XP;
                existingMonster.Description = entity.Description;

                // Uppdatera Environment tags
                existingMonster.Environments.Clear();
                foreach (var env in entity.Environments)
                {
                    var tagId = _allEnvironmentTags.FirstOrDefault(t => t.Name == env.EnvironmentTag?.Name)?.Id;
                    if (tagId.HasValue)
                    {
                        existingMonster.Environments.Add(new MonsterEnvironmentJT
                        {
                            MonsterId = existingMonster.Id,
                            EnvironmentTagId = tagId.Value
                        });
                    }
                }

                // Uppdatera Monster Type tags
                existingMonster.Types.Clear();
                foreach (var type in entity.Types)
                {
                    var tagId = _allMonsterTypeTags.FirstOrDefault(t => t.Name == type.MonsterTypeTag?.Name)?.Id;
                    if (tagId.HasValue)
                    {
                        existingMonster.Types.Add(new MonsterTypeJT
                        {
                            MonsterId = existingMonster.Id,
                            MonsterTypeTagId = tagId.Value
                        });
                    }
                }

                await db.SaveChangesAsync();

                savedMonsterId = existingMonster.Id;
            }
        }

        // Rensa editing state och reload
        IsCreating = false;
        IsEditing = false;
        await LoadAsync();

        if (savedMonsterId.HasValue)
        {
            SelectedMonster = Monsters
                .FirstOrDefault(m => m.Id == savedMonsterId.Value);
        }
    }

    private async void ExecuteCancel()
    {
        IsCreating = false;
        IsEditing = false;
        await LoadAsync();
    }

    private void ExecuteHome()
    {
        NavigationRequested?.Invoke(this, new WindowNavigationEventArgs(NavigationTarget.Home));
    }

    private void ExecuteLoot()
    {
        NavigationRequested?.Invoke(this, new WindowNavigationEventArgs(NavigationTarget.Loot));
    }

    // === INotifyPropertyChanged ===
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// === Helper Classes ===

public enum NavigationTarget
{
    Home,
    Loot
}

public class WindowNavigationEventArgs : EventArgs
{
    public NavigationTarget Target { get; }
    public WindowNavigationEventArgs(NavigationTarget target) => Target = target;
}
