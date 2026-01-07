using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.ViewModels;

public class MonsterWindowViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Monster> Monsters { get; } = new();

    private Monster? _selectedMonster;
    public Monster? SelectedMonster
    {
        get => _selectedMonster;
        set
        {
            if (_selectedMonster == value) return;

            _selectedMonster = value;
            OnPropertyChanged(); // SelectedMonster
            OnPropertyChanged(nameof(IsMonsterSelected)); // <-- important
        }
    }

    public bool IsMonsterSelected => SelectedMonster != null;

    public async Task LoadAsync()
    {
        using var db = new AppDbContextFactory().CreateDbContext();

        var monsters = await db.Monsters
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync();

        Monsters.Clear();
        foreach (var m in monsters)
            Monsters.Add(m);

        SelectedMonster = null; // ingen selected by default
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
