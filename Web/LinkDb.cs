using Microsoft.EntityFrameworkCore;

public class LinkDb(DbContextOptions<LinkDb> options) : DbContext(options)
{
    public DbSet<ShortLink> Links => Set<ShortLink>();
    public DbSet<Click> Clicks => Set<Click>();
}

// The public code identifies exactly one destination.
[Index(nameof(Code), IsUnique = true)]
public class ShortLink
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Url { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Expires { get; set; }
    public List<Click> Clicks { get; set; } = [];
}

// Many clicks can point to the same link through ShortLinkId.
[Index(nameof(At))]
public class Click
{
    public int Id { get; set; }
    public int ShortLinkId { get; set; }
    public DateTime At { get; set; }
}
