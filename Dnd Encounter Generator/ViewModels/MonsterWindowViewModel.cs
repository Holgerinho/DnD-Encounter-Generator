using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Data.Junctions;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Dnd_Encounter_Generator.ViewModels;

public class MonsterWindowViewModel : INotifyPropertyChanged
{
    // === Collections ===
    public ObservableCollection<Monster> Monsters { get; } = new();

    // === Selected Monster ===
    private Monster? _selectedMonster;
    public Monster? SelectedMonster
    {
        get => _selectedMonster;
        set
        {
            if (_selectedMonster == value) return;
            _selectedMonster = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsMonsterSelected));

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
        }
    }

    // === Computed Properties ===
    public bool IsMonsterSelected => SelectedMonster != null;
    public bool IsInEditMode => IsEditing || IsCreating;

    public string StatusText
    {
        get
        {
            if (IsCreating) return "Creating New Monster";
            if (IsEditing) return $"Editing: {SelectedMonster?.Name}";
            if (IsMonsterSelected) return $"Selected: {SelectedMonster?.Name}";
            return "No Monster Selected";
        }
    }

    public string ModeText
    {
        get
        {
            if (IsCreating) return "Fill in the details and click Save";
            if (IsEditing) return "Modify the details and click Save";
            return "Select a monster or click New";
        }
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
        EditCommand = new RelayCommand(ExecuteEdit, () => IsMonsterSelected);
        DeleteCommand = new RelayCommand(ExecuteDelete, () => IsMonsterSelected);
        SaveCommand = new RelayCommand(ExecuteSave, () => IsInEditMode);
        CancelCommand = new RelayCommand(ExecuteCancel, () => IsInEditMode);
        HomeCommand = new RelayCommand(ExecuteHome);
        BackCommand = new RelayCommand(ExecuteHome);
    }

    // === Public Methods ===
    public async Task LoadAsync()
    {
        using var db = new AppDbContextFactory().CreateDbContext();

        // Ladda alla tags för senare användning
        _allEnvironmentTags = await db.EnvironmentTags.ToListAsync();
        _allMonsterTypeTags = await db.MonsterTypeTags.ToListAsync();

        // Ladda monsters MED navigation properties
        var monsters = await db.Monsters
            .Include(m => m.Environments).ThenInclude(e => e.EnvironmentTag)
            .Include(m => m.Types).ThenInclude(t => t.MonsterTypeTag)
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync();

        Monsters.Clear();
        foreach (var m in monsters)
            Monsters.Add(m);

        SelectedMonster = null;
    }

    // === Command Implementations ===
    private void ExecuteNew()
    {
        SelectedMonster = new Monster
        {
            Name = "New Monster",
            HP = 10,
            AC = 10,
            XP = 0
        };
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

        // TODO: Lägg till bekräftelsedialog här
        // var result = MessageBox.Show("Are you sure?", "Delete", MessageBoxButton.YesNo);
        // if (result != MessageBoxResult.Yes) return;

        using var db = new AppDbContextFactory().CreateDbContext();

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
        if (SelectedMonster == null) return;

        using var db = new AppDbContextFactory().CreateDbContext();

        if (IsCreating)
        {
            // Skapa ny monster
            var newMonster = new Monster
            {
                Name = SelectedMonster.Name,
                HP = SelectedMonster.HP,
                AC = SelectedMonster.AC,
                XP = SelectedMonster.XP
            };

            // Lägg till environment tags
            foreach (var env in SelectedMonster.Environments)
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
            foreach (var type in SelectedMonster.Types)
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
        }
        else if (IsEditing)
        {
            // Uppdatera befintlig monster
            var existingMonster = await db.Monsters
                .Include(m => m.Environments)
                .Include(m => m.Types)
                .FirstOrDefaultAsync(m => m.Id == SelectedMonster.Id);

            if (existingMonster != null)
            {
                // Uppdatera grundläggande properties
                existingMonster.Name = SelectedMonster.Name;
                existingMonster.HP = SelectedMonster.HP;
                existingMonster.AC = SelectedMonster.AC;
                existingMonster.XP = SelectedMonster.XP;

                // Uppdatera Environment tags
                existingMonster.Environments.Clear();
                foreach (var env in SelectedMonster.Environments)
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
                foreach (var type in SelectedMonster.Types)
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
            }
        }

        // Rensa editing state och reload
        IsCreating = false;
        IsEditing = false;
        await LoadAsync();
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

    // === INotifyPropertyChanged ===
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// === Helper Classes ===

// RelayCommand implementation
public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

    public void Execute(object? parameter) => _execute();

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

// Navigation event args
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