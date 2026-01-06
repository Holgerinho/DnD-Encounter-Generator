using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Dnd_Encounter_Generator.Data
{
    // Funkar för migrations (design-time) + runtime (WPF)
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        // ✅ Runtime: ViewModels kan kalla denna utan args
        public AppDbContext CreateDbContext()
        {
            // I WPF är BaseDirectory typ ...\bin\Debug\netX\
            // (där vill vi också kunna lägga appsettings.json)
            var basePath = AppContext.BaseDirectory;

            var config = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            var connectionString = config.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("ConnectionString 'Default' saknas eller är tom i appsettings.json.");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            return new AppDbContext(options);
        }

        // ✅ Design-time: EF migrations använder denna
        public AppDbContext CreateDbContext(string[] args)
        {
            // Vid migrations körs detta ofta från projektroten
            var basePath = Directory.GetCurrentDirectory();

            var config = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            var connectionString = config.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("ConnectionString 'Default' saknas eller är tom i appsettings.json.");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            return new AppDbContext(options);
        }
    }
}
