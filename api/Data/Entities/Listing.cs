namespace ListingsApi.Data.Entities;

public class Listing
{
    public int Id { get; set; }

    public string Title { get; set; } = "";

    public decimal Price { get; set; }

    public int Rooms { get; set; }

    public DateTime CreatedAt { get; set; }

    public int DistrictId { get; set; }

    public District? District { get; set; }

    public string? Address { get; set; }

    public int? OwnerId { get; set; }

    public User? Owner { get; set; }

    public string? PhotoUrl { get; set; }

    public List<ListingPhoto> Photos { get; set; } = [];
}
