using Dnd_Encounter_Generator.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using System;
using System.Windows;

namespace Dnd_Encounter_Generator
{
    public partial class App : Application
    {
        // Valfritt men praktiskt: gör config och en DbContextFactory globalt tillgängliga
        public static IConfiguration Config { get; private set; } = null!;
        public static IDbContextFactory<AppDbContext> DbFactory { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1) Bygg konfiguration (läser appsettings.json från output-mappen)
            Config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // 2) Skapa DbContextOptions för SQL Server
            var connectionString = Config.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Connection string 'Default' is missing in appsettings.json.");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            // 3) Skapa en factory (rekommenderat i desktopappar så du kan skapa nya DbContext per operation)
            DbFactory = new PooledDbContextFactory<AppDbContext>(options);

            // 4) (Valfritt) Applicera migrationer automatiskt vid start
            // Om ni hellre vill köra Update-Database manuellt i PM Console, kan ni kommentera bort detta.
            using var db = DbFactory.CreateDbContext();
            db.Database.Migrate();

            await DataSeeder.SeedAsync(DbFactory);
        }
    }
}
