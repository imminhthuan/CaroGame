using Microsoft.EntityFrameworkCore;

namespace CaroGame.Api.Data;

public class CaroDbContext(DbContextOptions<CaroDbContext> options) : DbContext(options)
{
    public DbSet<GameEntity> Games => Set<GameEntity>();
    public DbSet<MoveEntity> Moves => Set<MoveEntity>();
}