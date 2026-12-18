using ListingsApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<District>(e =>
        {
            e.Property(d => d.Name)
             .HasMaxLength(100)
             .IsRequired();

            e.HasData(
                new District { Id = 1, Name = "Чиланзарский" },
                new District { Id = 2, Name = "Юнусабадский" },
                new District { Id = 3, Name = "Мирзо-Улугбекский" }
            );
        });

        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.Email)
             .HasMaxLength(200)
             .IsRequired();

            e.HasIndex(u => u.Email)
             .IsUnique();
        });

        modelBuilder.Entity<ListingPhoto>(e =>
        {
            e.Property(p => p.Url)
             .HasMaxLength(300)
             .IsRequired();

            e.HasOne(p => p.Listing)
             .WithMany(l => l.Photos)
             .HasForeignKey(p => p.ListingId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Listing>(e =>
        {
            e.Property(l => l.Title)
             .HasMaxLength(150)
             .IsRequired();

            e.Property(l => l.Price)
             .HasConversion<double>();

            e.HasOne(l => l.District)
             .WithMany(d => d.Listings)
             .HasForeignKey(l => l.DistrictId);

            e.HasOne(l => l.Owner)
             .WithMany(u => u.Listings)
             .HasForeignKey(l => l.OwnerId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(l => l.CreatedAt);
            e.HasIndex(l => l.Price);
            e.HasIndex(l => new { l.DistrictId, l.Price });

            var seedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            e.HasData(
                new Listing { Id = 1, Title = "2-комн. у метро Чиланзар", Price = 32000, Rooms = 2, DistrictId = 1, CreatedAt = seedDate },
                new Listing { Id = 2, Title = "3-комн. новостройка Юнусабад", Price = 48000, Rooms = 3, DistrictId = 2, CreatedAt = seedDate },
                new Listing { Id = 3, Title = "1-комн. студия Мирзо-Улугбек", Price = 71000, Rooms = 1, DistrictId = 3, CreatedAt = seedDate }
            );
        });
    }
}
