
using ListingsApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<District> Districts => Set<District>();

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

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

        b.Entity<User>(e =>
        {
            e.Property(u => u.Email)
                .HasMaxLength(256)
                .IsRequired();

            e.HasIndex(u => u.Email)
                .IsUnique();

            e.Property(u => u.Role)
                .HasMaxLength(20)
                .IsRequired()
                .HasDefaultValue("User");
        });

        b.Entity<Listing>()
            .HasOne(l => l.Owner)
            .WithMany(u => u.Listings)
            .HasForeignKey(l => l.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        // Настройка RefreshToken
        b.Entity<RefreshToken>(e =>
        {
            e.Property(r => r.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            e.HasIndex(r => r.TokenHash)
                .IsUnique();

            e.HasOne(r => r.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Начальные районы
        b.Entity<District>().HasData(
            new District { Id = 1, Name = "Чиланзар" },
            new District { Id = 2, Name = "Юнусабад" },
            new District { Id = 3, Name = "Мирзо-Улугбек" }
        );

        var seedDate = new DateTime(
            2026, 9, 1, 0, 0, 0, DateTimeKind.Utc
        );

        // Начальные объявления
        b.Entity<Listing>().HasData(
            new Listing
            {
                Id = 1,
                Title = "Квартира на Чиланзаре",
                Price = 500,
                DistrictId = 1,
                CreatedAt = seedDate
            },
            new Listing
            {
                Id = 2,
                Title = "Квартира на Юнусабаде",
                Price = 700,
                DistrictId = 2,
                CreatedAt = seedDate
            },
            new Listing
            {
                Id = 3,
                Title = "Квартира в Мирзо-Улугбеке",
                Price = 600,
                DistrictId = 3,
                CreatedAt = seedDate
            }
        );
    }
}
