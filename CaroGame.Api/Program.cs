using CaroGame.Api.Data;
using Microsoft.EntityFrameworkCore;
using CaroGame.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using CaroGame.Core;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<CaroDbContext>(o => o.UseSqlite("Data Source=caro.db"));
builder.Services.AddSignalR();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Missing Jwt:Key");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    });
builder.Services.AddAuthorization();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<CaroDbContext>().Database.EnsureCreated();
}
app.UseAuthentication();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<GameHub>("/gamehub");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPost("/games", async (ClaimsPrincipal user, CaroDbContext db) =>
{
    var entity = new GameEntity { Id = Guid.NewGuid(), PlayerXId = GetUserId(user) };
    db.Games.Add(entity);
    await db.SaveChangesAsync();
    return Results.Created($"/games/{entity.Id}", ToDto(entity, new Game()));
}).RequireAuthorization();

app.MapGet("/games/{id:guid}", async (Guid id, CaroDbContext db) =>
{
    var entity = await db.Games.Include(g => g.Moves).FirstOrDefaultAsync(g => g.Id == id);
    return entity is null ? Results.NotFound() : Results.Ok(ToDto(entity, Replay(entity)));
});

app.MapPost("/games/{id:guid}/join", async (Guid id, ClaimsPrincipal user, CaroDbContext db, IHubContext<GameHub> hub) =>
{
    var entity = await db.Games.Include(g => g.Moves).FirstOrDefaultAsync(g => g.Id == id);
    if (entity is null) return Results.NotFound();

    var me = GetUserId(user);
    if (entity.PlayerXId == me || entity.PlayerOId == me) return Results.Ok(ToDto(entity, Replay(entity)));
    if (entity.PlayerOId is not null) return Results.Conflict("Game is full");

    entity.PlayerOId = me;
    await db.SaveChangesAsync();
    var dto = ToDto(entity, Replay(entity));
    await hub.Clients.Group(id.ToString()).SendAsync("GameUpdated", dto);
    return Results.Ok(dto);
}).RequireAuthorization();

app.MapPost("/games/{id:guid}/moves", async (Guid id, MoveRequest req, ClaimsPrincipal user, CaroDbContext db, IHubContext<GameHub> hub) =>
{
    var entity = await db.Games.Include(g => g.Moves).FirstOrDefaultAsync(g => g.Id == id);
    if (entity is null) return Results.NotFound();

    var game = Replay(entity);
    var expected = game.CurrentPlayer == Player.X ? entity.PlayerXId : entity.PlayerOId;
    if (expected is null || expected != GetUserId(user))
        return Results.StatusCode(StatusCodes.Status403Forbidden);

    if (!game.Move(req.Row, req.Col)) return Results.BadRequest("Invalid move");

    entity.Moves.Add(new MoveEntity { Order = entity.Moves.Count + 1, Row = req.Row, Col = req.Col });
    await db.SaveChangesAsync();
    var dto = ToDto(entity, game);
    await hub.Clients.Group(id.ToString()).SendAsync("GameUpdated", dto);
    return Results.Ok(dto);
}).RequireAuthorization();

app.MapPost("/auth/register", async (AuthRequest req, CaroDbContext db) =>
{
    var name = req.Username?.Trim() ?? "";
    if (name.Length == 0 || (req.Password?.Length ?? 0) < 6)
        return Results.BadRequest("Username required, password at least 6 characters");
    if (await db.Users.AnyAsync(u => u.Username == name))
        return Results.Conflict("Username already taken");

    db.Users.Add(new UserEntity
    {
        Id = Guid.NewGuid(),
        Username = name,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
    });
    await db.SaveChangesAsync();
    return Results.Created("/me", null);
});

app.MapPost("/auth/login", async (AuthRequest req, CaroDbContext db) =>
{
    var name = req.Username?.Trim() ?? "";
    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == name);
    if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password ?? "", user.PasswordHash))
        return Results.Unauthorized();

    return Results.Ok(new { token = CreateToken(user, jwtKey) });
});

app.MapGet("/me", (ClaimsPrincipal user) => new
{
    Id = user.FindFirstValue(ClaimTypes.NameIdentifier),
    Name = user.FindFirstValue(ClaimTypes.Name)
}).RequireAuthorization();

app.Run();

static string CreateToken(UserEntity u, string key)
{
    var descriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new Claim(ClaimTypes.Name, u.Username)
        }),
        Expires = DateTime.UtcNow.AddHours(8),
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256)
    };
    return new JsonWebTokenHandler().CreateToken(descriptor);
}

static Game Replay(GameEntity entity)
{
    var game = new Game();
    foreach (var m in entity.Moves.OrderBy(m => m.Order))
        game.Move(m.Row, m.Col);
    return game;
}

static Guid GetUserId(ClaimsPrincipal u) => Guid.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);

static GameDto ToDto(GameEntity e, Game g)
{
    var cells = new int[g.Board.Size][];
    for (int r = 0; r < g.Board.Size; r++)
    {
        cells[r] = new int[g.Board.Size];
        for (int c = 0; c < g.Board.Size; c++)
            cells[r][c] = (int)g.Board.Get(r, c);
    }
    return new GameDto(e.Id, cells, g.CurrentPlayer.ToString(), g.Status.ToString(),
        g.Winner.ToString(), e.PlayerXId, e.PlayerOId);
}

record MoveRequest(int Row, int Col);
record GameDto(Guid Id, int[][] Cells, string CurrentPlayer, string Status, string Winner, Guid? PlayerXId, Guid? PlayerOId);

record AuthRequest(string Username, string Password);