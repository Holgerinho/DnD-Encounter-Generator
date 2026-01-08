using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data;
using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.ViewModels;

public class LootWindowViewModel : INotifyPropertyChanged
{
    // Listan som LootWindow kan binda till (ListBox ItemsSource)
    public ObservableCollection<LootDisplayItem> LootItems { get; } = new();

    private LootDisplayItem? _selectedLootItem;
    public LootDisplayItem? SelectedLootItem
    {
        get => _selectedLootItem;
        set
        {
            if (_selectedLootItem == value) return;

            _selectedLootItem = value;
            OnPropertyChanged(); // SelectedLootItem
            OnPropertyChanged(nameof(IsLootSelected));
        }
    }

    public bool IsLootSelected => SelectedLootItem != null;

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

        SelectedLootItem = null; // ingen selected by default
    }

    // Wrapper so we can show: "<name> (<rarity>)" in ListBox
    public class LootDisplayItem
    {
        public LootItem Loot { get; }

        public int Id => Loot.Id;
        public string Name => Loot.Name;
        public string Rarity => Loot.Rarity;

        // Bind this in XAML (DisplayMemberPath="Display" or TextBlock Text="{Binding Display}")
        public string Display => $"{Loot.Name} ({Loot.Rarity})";

        public LootDisplayItem(LootItem loot)
        {
            Loot = loot;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
