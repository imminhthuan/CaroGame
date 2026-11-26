namespace CaroGame.Core;

public enum Player { None = 0, X = 1, O = 2 }

public class Board
{
    public int Size { get; }
    private readonly Player[,] _cells;

    public Board(int size = 15)
    {
        Size = size;
        _cells = new Player[size, size];
    }

    public Player Get(int row, int col) => _cells[row, col];

    public bool TryPlace(int row, int col, Player player)
    {
        if (row < 0 || col < 0 || row >= Size || col >= Size) return false;
        if (_cells[row, col] != Player.None) return false;
        _cells[row, col] = player;
        return true;
    }

    // Kiểm tra nước vừa đánh có tạo thành 5 quân liên tiếp không
    public bool IsWinningMove(int row, int col)
    {
        var p = _cells[row, col];
        if (p == Player.None) return false;

        (int dr, int dc)[] dirs = { (0, 1), (1, 0), (1, 1), (1, -1) };
        foreach (var (dr, dc) in dirs)
        {
            int count = 1 + Count(row, col, dr, dc, p) + Count(row, col, -dr, -dc, p);
            if (count >= 5) return true;
        }
        return false;
    }

    private int Count(int r, int c, int dr, int dc, Player p)
    {
        int n = 0;
        r += dr; c += dc;
        while (r >= 0 && c >= 0 && r < Size && c < Size && _cells[r, c] == p)
        {
            n++; r += dr; c += dc;
        }
        return n;
    }
}