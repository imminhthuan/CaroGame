using CaroGame.Core;
using Xunit;

public class GameTests
{
    [Fact]
    public void AfterXMoves_TurnPassesToO()
    {
        var g = new Game();
        Assert.True(g.Move(0, 0));
        Assert.Equal(Player.O, g.CurrentPlayer);
    }

    [Fact]
    public void XWinsWithFive_AndGameStopsAcceptingMoves()
    {
        var g = new Game();
        for (int i = 0; i < 4; i++)
        {
            g.Move(7, i); // X
            g.Move(0, i); // O
        }
        g.Move(7, 4);     // X đủ 5 quân

        Assert.Equal(GameStatus.Won, g.Status);
        Assert.Equal(Player.X, g.Winner);
        Assert.False(g.Move(10, 10));
    }
}