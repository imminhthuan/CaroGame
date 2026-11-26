using System.Collections.Concurrent;
using CaroGame.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var games = new ConcurrentDictionary<Guid, Game>();

app.MapPost("/games", () =>
{
    var id = Guid.NewGuid();
    var game = new Game();
    games[id] = game;
    return Results.Created($"/games/{id}", ToDto(id, game));
});

app.MapGet("/games/{id:guid}", (Guid id) =>
    games.TryGetValue(id, out var game)
        ? Results.Ok(ToDto(id, game))
        : Results.NotFound());

app.MapPost("/games/{id:guid}/moves", (Guid id, MoveRequest req) =>
{
    if (!games.TryGetValue(id, out var game)) return Results.NotFound();

    return game.Move(req.Row, req.Col)
        ? Results.Ok(ToDto(id, game))
        : Results.BadRequest("Invalid move");
});

app.Run();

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