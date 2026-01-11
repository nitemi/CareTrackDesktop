using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace CareTrackDesktop.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Patient> Patients { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Nurse> Nurses { get; set; }

        private readonly string _dbPath;

        public AppDbContext()
        {
            _dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CareTrackDesktop", "app.db");
            Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }
    }

    public class User
    {
        [Key]
        public string? Email { get; set; }
        public string? UserId { get; set; }
        public string? Password { get; set; }
        public string? HospitalName { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class Transaction
    {
        public int Id { get; set; }
        public string Description { get; set; } = "";
        public decimal Amount { get; set; }
        public bool IsSynced { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class Patient
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? FullName { get; set; }
        public DateTime? DateIn { get; set; }
        public string? DoctorAssigned { get; set; }
        public bool IsAdmitted { get; set; }
        public string? RoomNumber { get; set; }
        public bool IsSynced { get; set; } = false;
    }

    public class Doctor
    {
        public int Id { get; set; }
        public string? FullName { get; set; }
        public string? Specialization { get; set; }
        public bool IsSynced { get; set; } = false;
    }

    public class Nurse
    {
        public int Id { get; set; }
        public string? FullName { get; set; }
        public bool IsSynced { get; set; } = false;
    }
}
