namespace CaroGame.Api.Data;

public class GameEntity
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<MoveEntity> Moves { get; set; } = new();

    public Guid? PlayerXId { get; set; }
    public Guid? PlayerOId { get; set; }
}

public class MoveEntity
{
    public int Id { get; set; }
    public Guid GameEntityId { get; set; }
    public int Order { get; set; }
    public int Row { get; set; }
    public int Col { get; set; }
}


public class UserEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}