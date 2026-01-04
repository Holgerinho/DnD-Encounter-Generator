using Microsoft.EntityFrameworkCore;
using Dnd_Encounter_Generator.Data.Entities;
using Dnd_Encounter_Generator.Data.Junctions;

namespace Dnd_Encounter_Generator.Data
{
    public class AppDbContext : DbContext
    {
        // DbSets = tabeller
        public DbSet<Monster> Monsters => Set<Monster>();
        public DbSet<EnvironmentTag> EnvironmentTags => Set<EnvironmentTag>();
        public DbSet<MonsterTypeTag> MonsterTypeTags => Set<MonsterTypeTag>();
        public DbSet<LootItem> LootItems => Set<LootItem>();

        // Junction tables
        public DbSet<MonsterEnvironmentJT> MonsterEnvironmentJTs => Set<MonsterEnvironmentJT>();
        public DbSet<MonsterTypeJT> MonsterTypeJTs => Set<MonsterTypeJT>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ✅ HÄR ska den ligga: inne i AppDbContext-klassen
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Monster ↔ Environment (composite PK)
            modelBuilder.Entity<MonsterEnvironmentJT>()
                .HasKey(x => new { x.MonsterId, x.EnvironmentTagId });

            // Monster ↔ Type (composite PK)
            modelBuilder.Entity<MonsterTypeJT>()
                .HasKey(x => new { x.MonsterId, x.MonsterTypeTagId });

            // Unika tag-namn
            modelBuilder.Entity<EnvironmentTag>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<MonsterTypeTag>()
                .HasIndex(x => x.Name)
                .IsUnique();

            // Unika namn (hindrar dubletter)
            modelBuilder.Entity<Monster>()
                .HasIndex(x => x.Name)
                .IsUnique();

            modelBuilder.Entity<LootItem>()
                .HasIndex(x => x.Name)
                .IsUnique();

        }
    }
}
