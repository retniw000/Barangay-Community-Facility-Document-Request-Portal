using BarangayPortalMvc.Models;
using Microsoft.EntityFrameworkCore;

namespace BarangayPortalMvc.Data;

/// <summary>
/// EF Core database context for the barangay.db SQLite database.
/// Tables are created by migrations: dotnet ef migrations add InitialCreate → dotnet ef database update
/// </summary>
public class BarangayContext : DbContext
{
    public BarangayContext(DbContextOptions<BarangayContext> options) : base(options) { }

    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<ClearanceRequest> ClearanceRequests => Set<ClearanceRequest>();
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique values
        modelBuilder.Entity<DocumentType>().HasIndex(d => d.Name).IsUnique();
        modelBuilder.Entity<ClearanceRequest>().HasIndex(r => r.ReferenceNo).IsUnique();
        modelBuilder.Entity<PaymentRecord>().HasIndex(p => p.OrNumber).IsUnique();
        modelBuilder.Entity<Resident>().HasIndex(r => new { r.LastName, r.FirstName });

        // Resident 1 ── * ClearanceRequest: a resident with requests can't be deleted
        modelBuilder.Entity<ClearanceRequest>()
            .HasOne(r => r.Resident)
            .WithMany(p => p.Requests)
            .HasForeignKey(r => r.ResidentId)
            .OnDelete(DeleteBehavior.Restrict);

        // DocumentType 1 ── * ClearanceRequest: a document type in use can't be deleted
        modelBuilder.Entity<ClearanceRequest>()
            .HasOne(r => r.DocumentType)
            .WithMany(d => d.Requests)
            .HasForeignKey(r => r.DocumentTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // ClearanceRequest 1 ── * PaymentRecord: payments go with their request
        modelBuilder.Entity<PaymentRecord>()
            .HasOne(p => p.ClearanceRequest)
            .WithMany(r => r.Payments)
            .HasForeignKey(p => p.ClearanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // The documents the barangay issues (residents and requests start empty)
        var seeded = new DateTime(2026, 1, 1);
        modelBuilder.Entity<DocumentType>().HasData(
            new DocumentType { Id = 1, Name = "Barangay Clearance", Description = "For employment, loans, travel and other transactions.", Fee = 50, ProcessingDays = 0, ValidityMonths = 6, Requirements = "Valid ID\nProof of residency (bill or lease)\nCommunity tax certificate (cedula)", IsActive = true, UpdatedAt = seeded },
            new DocumentType { Id = 2, Name = "Certificate of Residency", Description = "Proof that you live in the barangay.", Fee = 30, ProcessingDays = 0, ValidityMonths = 6, Requirements = "Valid ID\nProof of residency (bill or lease)", IsActive = true, UpdatedAt = seeded },
            new DocumentType { Id = 3, Name = "Certificate of Indigency", Description = "For medical, burial and school assistance.", Fee = 0, ProcessingDays = 1, ValidityMonths = 3, Requirements = "Valid ID\nProof of residency (bill or lease)", IsActive = true, UpdatedAt = seeded },
            new DocumentType { Id = 4, Name = "Business Clearance", Description = "Required for a new or renewed business permit.", Fee = 300, ProcessingDays = 3, ValidityMonths = 12, Requirements = "DTI or SEC registration\nLease contract or proof of ownership\nCommunity tax certificate (cedula)", IsActive = true, UpdatedAt = seeded },
            new DocumentType { Id = 5, Name = "Barangay ID", Description = "Valid ID for local transactions.", Fee = 75, ProcessingDays = 3, ValidityMonths = 12, Requirements = "Valid ID or PSA birth certificate\n1x1 ID photo", IsActive = true, UpdatedAt = seeded },
            new DocumentType { Id = 6, Name = "First-Time Jobseeker Certificate", Description = "Free documents for first-time job seekers (RA 11261).", Fee = 0, ProcessingDays = 1, ValidityMonths = 12, Requirements = "Valid ID\nSigned oath of undertaking", IsActive = true, UpdatedAt = seeded });
    }

    /// <summary>Stamps UpdatedAt on every save, so the pages can tell when data changed.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            switch (entry.Entity)
            {
                case Resident r: r.UpdatedAt = now; break;
                case DocumentType d: d.UpdatedAt = now; break;
                case ClearanceRequest c: c.UpdatedAt = now; break;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
