namespace CaroGame.Core;

public enum GameStatus { InProgress, Won, Draw }

public class Game
{
    public Board Board { get; }
    public Player CurrentPlayer { get; private set; } = Player.X;
    public GameStatus Status { get; private set; } = GameStatus.InProgress;
    public Player Winner { get; private set; } = Player.None;
    private int _moves;

    public Game(int size = 15)
    {
        Board = new Board(size);
    }

    public bool Move(int row, int col)
    {
        if (Status != GameStatus.InProgress) return false;
        if (!Board.TryPlace(row, col, CurrentPlayer)) return false;

        _moves++;

        if (Board.IsWinningMove(row, col))
        {
            Status = GameStatus.Won;
            Winner = CurrentPlayer;
            return true;
        }

        if (_moves == Board.Size * Board.Size)
        {
            Status = GameStatus.Draw;
            return true;
        }

        CurrentPlayer = CurrentPlayer == Player.X ? Player.O : Player.X;
        return true;
    }
}