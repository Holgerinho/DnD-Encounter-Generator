using System.ComponentModel;
using System.Runtime.CompilerServices;
using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.ViewModels;

/// <summary>
/// ViewModel som wrappar en Monster-entity och lägger till validering + UI-logik
/// </summary>
public class MonsterViewModel : INotifyPropertyChanged
{
    // Den underliggande Monster-entiteten (från databasen)
    private readonly Monster _monster;

    // Constructor: tar emot en Monster och wrappar den
    public MonsterViewModel(Monster monster)
    {
        _monster = monster;
    }

    private bool _xpWasChanged;
    public bool XpWasChanged => _xpWasChanged;

    // === Database Properties med validering ===

    // Id behöver ingen validering, bara passera igenom
    public int Id => _monster.Id;
    public bool IsOfficial
    {
        get => _monster.IsOfficial;
        set
        {
            if (_monster.IsOfficial == value) return;
            _monster.IsOfficial = value;
            OnPropertyChanged();
        }
    }

    // Name - ingen validering behövs, men vi wrappar för binding
    public string Name
    {
        get => _monster.Name;
        set
        {
            _monster.Name = value;
            OnPropertyChanged();
        }
    }

    // HP - validering: 1-500
    public int HP
    {
        get => _monster.HP;
        set
        {
            // Klampa värdet mellan 1 och 500
            if (value < 1) value = 1;
            else if (value > 500) value = 500;

            _monster.HP = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HPText));
        }
    }

    // AC - validering: 1-30
    public int AC
    {
        get => _monster.AC;
        set
        {
            // Klampa värdet mellan 1 och 30
            if (value < 1) value = 1;
            else if (value > 30) value = 30;

            _monster.AC = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ACText));
        }
    }

    // XP - validering: 0-150000
    public int XP
    {
        get => _monster.XP;
        set
        {
            if (value < 0) value = 0;
            else if (value > 150000) value = 150000;

            if (_monster.XP == value) return;

            _monster.XP = value;
            _xpWasChanged = true;

            OnPropertyChanged();
            OnPropertyChanged(nameof(XPText));
            OnPropertyChanged(nameof(XpWasChanged));
        }
    }

    public string HPText
    {
        get => _monster.HP.ToString();
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                HP = 1;
                OnPropertyChanged(nameof(HPText));
                return;
            }

            if (!long.TryParse(value, out var parsed))
            {
                // ogiltigt -> återställ texten till senaste giltiga
                OnPropertyChanged(nameof(HPText));
                return;
            }

            parsed = Math.Clamp(parsed, 1L, 500L);
            HP = (int)parsed;
            OnPropertyChanged(nameof(HPText));
        }
    }

    public string ACText
    {
        get => _monster.AC.ToString();
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                AC = 1;
                OnPropertyChanged(nameof(ACText));
                return;
            }

            if (!long.TryParse(value, out var parsed))
            {
                OnPropertyChanged(nameof(ACText));
                return;
            }

            parsed = Math.Clamp(parsed, 1L, 30L);
            AC = (int)parsed;
            OnPropertyChanged(nameof(ACText));
        }
    }

    public string XPText
    {
        get => _monster.XP.ToString();
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                XP = 0;
                OnPropertyChanged(nameof(XPText));
                return;
            }

            if (!long.TryParse(value, out var parsed))
            {
                OnPropertyChanged(nameof(XPText));
                return;
            }

            parsed = Math.Clamp(parsed, 0L, 150000L);
            XP = (int)parsed;
            OnPropertyChanged(nameof(XPText));
        }
    }


    // Description - ingen validering
    public string? Description
    {
        get => _monster.Description;
        set
        {
            _monster.Description = value;
            OnPropertyChanged();
        }
    }

    // === Environment Tag Properties (passera igenom) ===

    public bool EnvArctic
    {
        get => _monster.EnvArctic;
        set
        {
            _monster.EnvArctic = value;
            OnPropertyChanged();
        }
    }

    public bool EnvCoast
    {
        get => _monster.EnvCoast;
        set
        {
            _monster.EnvCoast = value;
            OnPropertyChanged();
        }
    }

    public bool EnvDesert
    {
        get => _monster.EnvDesert;
        set
        {
            _monster.EnvDesert = value;
            OnPropertyChanged();
        }
    }

    public bool EnvForest
    {
        get => _monster.EnvForest;
        set
        {
            _monster.EnvForest = value;
            OnPropertyChanged();
        }
    }

    public bool EnvGrassland
    {
        get => _monster.EnvGrassland;
        set
        {
            _monster.EnvGrassland = value;
            OnPropertyChanged();
        }
    }

    public bool EnvHill
    {
        get => _monster.EnvHill;
        set
        {
            _monster.EnvHill = value;
            OnPropertyChanged();
        }
    }

    public bool EnvMountain
    {
        get => _monster.EnvMountain;
        set
        {
            _monster.EnvMountain = value;
            OnPropertyChanged();
        }
    }

    public bool EnvSwamp
    {
        get => _monster.EnvSwamp;
        set
        {
            _monster.EnvSwamp = value;
            OnPropertyChanged();
        }
    }

    public bool EnvUnderdark
    {
        get => _monster.EnvUnderdark;
        set
        {
            _monster.EnvUnderdark = value;
            OnPropertyChanged();
        }
    }

    public bool EnvUnderwater
    {
        get => _monster.EnvUnderwater;
        set
        {
            _monster.EnvUnderwater = value;
            OnPropertyChanged();
        }
    }

    public bool EnvUrban
    {
        get => _monster.EnvUrban;
        set
        {
            _monster.EnvUrban = value;
            OnPropertyChanged();
        }
    }

    // === Monster Type Tag Properties (passera igenom) ===

    public bool TagAberration
    {
        get => _monster.TagAberration;
        set
        {
            _monster.TagAberration = value;
            OnPropertyChanged();
        }
    }

    public bool TagBeast
    {
        get => _monster.TagBeast;
        set
        {
            _monster.TagBeast = value;
            OnPropertyChanged();
        }
    }

    public bool TagCelestial
    {
        get => _monster.TagCelestial;
        set
        {
            _monster.TagCelestial = value;
            OnPropertyChanged();
        }
    }

    public bool TagConstruct
    {
        get => _monster.TagConstruct;
        set
        {
            _monster.TagConstruct = value;
            OnPropertyChanged();
        }
    }

    public bool TagDragon
    {
        get => _monster.TagDragon;
        set
        {
            _monster.TagDragon = value;
            OnPropertyChanged();
        }
    }

    public bool TagElemental
    {
        get => _monster.TagElemental;
        set
        {
            _monster.TagElemental = value;
            OnPropertyChanged();
        }
    }

    public bool TagFey
    {
        get => _monster.TagFey;
        set
        {
            _monster.TagFey = value;
            OnPropertyChanged();
        }
    }

    public bool TagFiend
    {
        get => _monster.TagFiend;
        set
        {
            _monster.TagFiend = value;
            OnPropertyChanged();
        }
    }

    public bool TagGiant
    {
        get => _monster.TagGiant;
        set
        {
            _monster.TagGiant = value;
            OnPropertyChanged();
        }
    }

    public bool TagHumanoid
    {
        get => _monster.TagHumanoid;
        set
        {
            _monster.TagHumanoid = value;
            OnPropertyChanged();
        }
    }

    public bool TagMonstrosity
    {
        get => _monster.TagMonstrosity;
        set
        {
            _monster.TagMonstrosity = value;
            OnPropertyChanged();
        }
    }

    public bool TagOoze
    {
        get => _monster.TagOoze;
        set
        {
            _monster.TagOoze = value;
            OnPropertyChanged();
        }
    }

    public bool TagPlant
    {
        get => _monster.TagPlant;
        set
        {
            _monster.TagPlant = value;
            OnPropertyChanged();
        }
    }

    public bool TagUndead
    {
        get => _monster.TagUndead;
        set
        {
            _monster.TagUndead = value;
            OnPropertyChanged();
        }
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsOfficial));
    }

    // === Public Method för att få ut underliggande entity ===

    /// <summary>
    /// Returnerar den underliggande Monster-entiteten (används vid databas-saves)
    /// </summary>
    public Monster ToEntity() => _monster;

    // === INotifyPropertyChanged Implementation ===

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}