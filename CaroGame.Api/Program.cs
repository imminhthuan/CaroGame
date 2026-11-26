using CaroGame.Api.Data;
using Microsoft.EntityFrameworkCore;
using CaroGame.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using CaroGame.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<CaroDbContext>(o => o.UseSqlite("Data Source=caro.db"));
builder.Services.AddSignalR();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<CaroDbContext>().Database.EnsureCreated();
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<GameHub>("/gamehub");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("/games", async (CaroDbContext db) =>
{
    var entity = new GameEntity { Id = Guid.NewGuid() };
    db.Games.Add(entity);
    await db.SaveChangesAsync();
    return Results.Created($"/games/{entity.Id}", ToDto(entity.Id, new Game()));
});

app.MapGet("/games/{id:guid}", async (Guid id, CaroDbContext db) =>
{
    var entity = await db.Games.Include(g => g.Moves).FirstOrDefaultAsync(g => g.Id == id);
    return entity is null ? Results.NotFound() : Results.Ok(ToDto(id, Replay(entity)));
});

app.MapPost("/games/{id:guid}/moves", async (Guid id, MoveRequest req, CaroDbContext db, IHubContext<GameHub> hub) =>
{
    var entity = await db.Games.Include(g => g.Moves).FirstOrDefaultAsync(g => g.Id == id);
    if (entity is null) return Results.NotFound();

    var game = Replay(entity);
    if (!game.Move(req.Row, req.Col)) return Results.BadRequest("Invalid move");

    entity.Moves.Add(new MoveEntity { Order = entity.Moves.Count + 1, Row = req.Row, Col = req.Col });
    await db.SaveChangesAsync();

        var dto = ToDto(id, game);
    await hub.Clients.Group(id.ToString()).SendAsync("GameUpdated", dto);
    return Results.Ok(dto);
});

app.Run();

static Game Replay(GameEntity entity)
{
    var game = new Game();
    foreach (var m in entity.Moves.OrderBy(m => m.Order))
        game.Move(m.Row, m.Col);
    return game;
}

static GameDto ToDto(Guid id, Game g)
{
    var cells = new int[g.Board.Size][];
    for (int r = 0; r < g.Board.Size; r++)
    {
        cells[r] = new int[g.Board.Size];
        for (int c = 0; c < g.Board.Size; c++)
            cells[r][c] = (int)g.Board.Get(r, c);
    }
    return new GameDto(id, cells, g.CurrentPlayer.ToString(), g.Status.ToString(), g.Winner.ToString());
}

record MoveRequest(int Row, int Col);
record GameDto(Guid Id, int[][] Cells, string CurrentPlayer, string Status, string Winner);