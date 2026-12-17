using Microsoft.EntityFrameworkCore;

namespace YardTrack.Infrastructure;

public class YardTrackDbContext : DbContext
{
    public YardTrackDbContext(DbContextOptions<YardTrackDbContext> options)
        : base(options)
    {
    }
}
