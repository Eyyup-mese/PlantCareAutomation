using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using PlantCareAutomation.Entities;

namespace PlantCareAutomation.DataAccess
{
    public class PlantCareDbContext : DbContext
    {
        public DbSet<Plant> Plants { get; set; }
        public DbSet<IndoorPlant> IndoorPlants { get; set; }
        public DbSet<OutdoorPlant> OutdoorPlants { get; set; }
        public DbSet<Succulent> Succulents { get; set; }
        public DbSet<CareLog> CareLogs { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Veritabanı dosyası uygulamanın çalıştığı dizinde (bin/Debug/net8.0-windows/) oluşturulur
                string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plantcare.db");
                optionsBuilder.UseSqlite($"Data Source={dbPath}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // TPH (Table-Per-Hierarchy): Tüm bitki türleri tek tabloda tutulur ve "PlantCategory" sütunuyla ayırt edilir
            modelBuilder.Entity<Plant>()
                .HasDiscriminator<string>("PlantCategory")
                .HasValue<IndoorPlant>("Indoor")
                .HasValue<OutdoorPlant>("Outdoor")
                .HasValue<Succulent>("Succulent");

            // Bire-Çok (1-N) İlişki: Bir bitki silindiğinde geçmiş bakım kayıtları da otomatik silinir
            modelBuilder.Entity<CareLog>()
                .HasOne(c => c.Plant)
                .WithMany(p => p.CareLogs)
                .HasForeignKey(c => c.PlantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}