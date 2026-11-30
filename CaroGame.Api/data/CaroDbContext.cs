using Microsoft.EntityFrameworkCore;

namespace CaroGame.Api.Data;

public class CaroDbContext(DbContextOptions<CaroDbContext> options) : DbContext(options)
{
    public DbSet<GameEntity> Games => Set<GameEntity>();
    public DbSet<MoveEntity> Moves => Set<MoveEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.Entity<UserEntity>().HasIndex(u => u.Username).IsUnique();
}