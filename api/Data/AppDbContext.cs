using ListingsApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<District> Districts => Set<District>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<District>(e =>
        {
            e.Property(d => d.Name)
                .HasMaxLength(100)
                .IsRequired();

            e.HasIndex(d => d.Name)
                .IsUnique();
        });

        b.Entity<Listing>(e =>
        {
            e.Property(l => l.Title)
                .HasMaxLength(200)
                .IsRequired();

            e.Property(l => l.Price)
                .HasConversion<double>();

            e.Property(l => l.Address)
                .HasMaxLength(300);

            e.HasOne(l => l.District)
                .WithMany(d => d.Listings)
                .HasForeignKey(l => l.DistrictId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ListingPhoto>(e =>
        {
            e.Property(p => p.Url)
                .HasMaxLength(500)
                .IsRequired();

            e.HasOne(p => p.Listing)
                .WithMany(l => l.Photos)
                .HasForeignKey(p => p.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<User>(e =>
        {
            e.Property(u => u.Email)
                .HasMaxLength(256)
                .IsRequired();

            e.HasIndex(u => u.Email)
                .IsUnique();
        });

        b.Entity<Listing>()
            .HasOne(l => l.Owner)
            .WithMany(u => u.Listings)
            .HasForeignKey(l => l.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Entity<District>().HasData(
            new District { Id = 1, Name = "Чиланзар" },
            new District { Id = 2, Name = "Юнусабад" },
            new District { Id = 3, Name = "Мирзо-Улугбек" }
        );

        var seedDate = new DateTime(
            2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        b.Entity<Listing>().HasData(
            new Listing
            {
                Id = 1,
                Title = "2-комн. рядом с метро Чиланзар",
                Price = 48000,
                Rooms = 2,
                DistrictId = 1,
                CreatedAt = seedDate
            },
            new Listing
            {
                Id = 2,
                Title = "3-комн. с ремонтом",
                Price = 71000,
                Rooms = 3,
                DistrictId = 2,
                CreatedAt = seedDate
            },
            new Listing
            {
                Id = 3,
                Title = "1-комн. студия",
                Price = 32000,
                Rooms = 1,
                DistrictId = 3,
                CreatedAt = seedDate
            }
        );
    }
}
