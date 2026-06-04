using HospitalApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalApi.Data;

public class HospitalContext : DbContext
{
    public HospitalContext(DbContextOptions<HospitalContext> options) : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<BedAssignment> BedAssignments => Set<BedAssignment>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<BedType> BedTypes => Set<BedType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Ward> Wards => Set<Ward>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.Pesel);
            entity.Property(e => e.Pesel).HasMaxLength(11).IsFixedLength();
            entity.Property(e => e.FirstName).HasMaxLength(50);
            entity.Property(e => e.LastName).HasMaxLength(100);
        });

        modelBuilder.Entity<Admission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientPesel).HasMaxLength(11).IsFixedLength();

            entity.HasOne(e => e.Patient)
                  .WithMany(p => p.Admissions)
                  .HasForeignKey(e => e.PatientPesel)
                  .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.Ward)
                  .WithMany(w => w.Admissions)
                  .HasForeignKey(e => e.WardId)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<BedAssignment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientPesel).HasMaxLength(11).IsFixedLength();
            entity.Property(e => e.From).HasColumnName("From");
            entity.Property(e => e.To).HasColumnName("To");

            entity.HasOne(e => e.Patient)
                  .WithMany(p => p.BedAssignments)
                  .HasForeignKey(e => e.PatientPesel)
                  .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.Bed)
                  .WithMany(b => b.BedAssignments)
                  .HasForeignKey(e => e.BedId)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Bed>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.RoomId).HasMaxLength(4).IsUnicode(false);

            entity.HasOne(e => e.BedType)
                  .WithMany(t => t.Beds)
                  .HasForeignKey(e => e.BedTypeId)
                  .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(e => e.Room)
                  .WithMany(r => r.Beds)
                  .HasForeignKey(e => e.RoomId)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<BedType>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(300);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(4).IsUnicode(false).ValueGeneratedNever();

            entity.HasOne(e => e.Ward)
                  .WithMany(w => w.Rooms)
                  .HasForeignKey(e => e.WardId)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Ward>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(300);
        });
    }
}
