using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data.Entities;

namespace Dnd_Encounter_Generator.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(IDbContextFactory<AppDbContext> dbFactory)
    {
        using var db = dbFactory.CreateDbContext();

        // =========================
        // Environment Tags
        // =========================
        if (!await db.EnvironmentTags.AnyAsync())
        {
            db.EnvironmentTags.AddRange(
                new EnvironmentTag { Name = "Arctic" },
                new EnvironmentTag { Name = "Coastal" },
                new EnvironmentTag { Name = "Desert" },
                new EnvironmentTag { Name = "Forest" },
                new EnvironmentTag { Name = "Grassland" },
                new EnvironmentTag { Name = "Hill" },
                new EnvironmentTag { Name = "Mountain" },
                new EnvironmentTag { Name = "Swamp" },
                new EnvironmentTag { Name = "Underdark" },
                new EnvironmentTag { Name = "Underwater" },
                new EnvironmentTag { Name = "Urban" }
            );
        }

        // =========================
        // Monster Type Tags
        // =========================
        if (!await db.MonsterTypeTags.AnyAsync())
        {
            db.MonsterTypeTags.AddRange(
                new MonsterTypeTag { Name = "Aberration" },
                new MonsterTypeTag { Name = "Beast" },
                new MonsterTypeTag { Name = "Celestial" },
                new MonsterTypeTag { Name = "Construct" },
                new MonsterTypeTag { Name = "Dragon" },
                new MonsterTypeTag { Name = "Elemental" },
                new MonsterTypeTag { Name = "Fey" },
                new MonsterTypeTag { Name = "Fiend" },
                new MonsterTypeTag { Name = "Giant" },
                new MonsterTypeTag { Name = "Humanoid" },
                new MonsterTypeTag { Name = "Monstrosity" },
                new MonsterTypeTag { Name = "Ooze" },
                new MonsterTypeTag { Name = "Plant" },
                new MonsterTypeTag { Name = "Undead" }
            );
        }

        await db.SaveChangesAsync();
    }
}
