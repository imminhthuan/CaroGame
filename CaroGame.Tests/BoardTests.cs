using CaroGame.Core;
using Xunit;

public class BoardTests
{
    [Fact]
    public void FiveInARow_Horizontal_Wins()
    {
        var b = new Board();
        for (int c = 0; c < 5; c++) b.TryPlace(7, c, Player.X);
        Assert.True(b.IsWinningMove(7, 4));
    }

    [Fact]
    public void CannotPlaceOnOccupiedCell()
    {
        var b = new Board();
        b.TryPlace(0, 0, Player.X);
        Assert.False(b.TryPlace(0, 0, Player.O));
    }
}