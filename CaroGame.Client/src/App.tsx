
import { useState } from 'react'
import './App.css'

type Player = 'X' | 'O'
type Cell = Player | null

const BOARD_SIZE = 15

function createBoard(): Cell[][] {
  return Array.from({ length: BOARD_SIZE }, () =>
    Array.from({ length: BOARD_SIZE }, () => null),
  )
}

function checkWinner(
  board: Cell[][],
  row: number,
  col: number,
  player: Player,
): boolean {
  const directions = [
    [0, 1],
    [1, 0],
    [1, 1],
    [1, -1],
  ]

  for (const [dr, dc] of directions) {
    let count = 1

    for (const sign of [1, -1]) {
      let r = row + dr * sign
      let c = col + dc * sign

      while (
        r >= 0 &&
        r < BOARD_SIZE &&
        c >= 0 &&
        c < BOARD_SIZE &&
        board[r][c] === player
      ) {
        count++
        r += dr * sign
        c += dc * sign
      }
    }

    if (count >= 5) return true
  }

  return false
}

function App() {
  const [board, setBoard] = useState<Cell[][]>(createBoard)
  const [currentPlayer, setCurrentPlayer] = useState<Player>('X')
  const [winner, setWinner] = useState<Player | null>(null)
  const [moves, setMoves] = useState(0)

  function handleCellClick(row: number, col: number) {
    if (board[row][col] !== null || winner) return

    const newBoard = board.map((r) => [...r])
    newBoard[row][col] = currentPlayer

    setBoard(newBoard)
    setMoves((prev) => prev + 1)

    if (checkWinner(newBoard, row, col, currentPlayer)) {
      setWinner(currentPlayer)
      return
    }

    setCurrentPlayer(currentPlayer === 'X' ? 'O' : 'X')
  }

  function handleReset() {
    setBoard(createBoard())
    setCurrentPlayer('X')
    setWinner(null)
    setMoves(0)
  }

  const isDraw = moves === BOARD_SIZE * BOARD_SIZE && !winner

  return (
    <main className="game-container">
      <header className="game-header">
        <div className="brand">
          <div className="brand-icon">✕</div>
          <div>
            <h1>CaroGame</h1>
            <p>Five in a row</p>
          </div>
        </div>

        <div className="game-badge">LOCAL GAME</div>
      </header>

      <section className="game-content">
        <div className="game-intro">
          <span className="eyebrow">CLASSIC BOARD GAME</span>
          <h2>Ready to play?</h2>
          <p>Make five consecutive marks to win.</p>
        </div>

        <div className="game-panel">
          <div className="game-info">
            <div className="player-card">
              <div className={`player-symbol ${currentPlayer === 'X' && !winner ? 'active' : ''}`}>
                X
              </div>
              <div className="player-details">
                <span>Player 1</span>
                <strong>Cross</strong>
              </div>
            </div>

            <div className="versus">VS</div>

            <div className="player-card">
              <div className={`player-symbol player-o ${currentPlayer === 'O' && !winner ? 'active' : ''}`}>
                O
              </div>
              <div className="player-details">
                <span>Player 2</span>
                <strong>Circle</strong>
              </div>
            </div>
          </div>

          <div className="status-bar">
            {winner ? (
              <span className="status-message">
                🎉 Player {winner} wins!
              </span>
            ) : isDraw ? (
              <span className="status-message">It's a draw!</span>
            ) : (
              <span>
                <span className={`turn-dot ${currentPlayer === 'O' ? 'dot-o' : ''}`} />
                Player <strong>{currentPlayer}</strong>'s turn
              </span>
            )}

            <span className="move-count">{moves} moves</span>
          </div>

          <div className="board-wrapper">
            <div className="board">
              {board.map((row, rowIndex) =>
                row.map((cell, colIndex) => (
                  <button
                    key={`${rowIndex}-${colIndex}`}
                    className={`cell ${cell === 'X' ? 'cell-x' : ''} ${cell === 'O' ? 'cell-o' : ''}`}
                    onClick={() => handleCellClick(rowIndex, colIndex)}
                    disabled={cell !== null || winner !== null}
                    aria-label={`Row ${rowIndex + 1}, column ${colIndex + 1}, ${cell ?? 'empty'}`}
                  >
                    {cell}
                  </button>
                )),
              )}
            </div>
          </div>

          <button className="reset-button" onClick={handleReset}>
            <span>↻</span> New Game
          </button>
        </div>

        <div className="game-footer">
          <span>15 × 15 Board</span>
          <span>•</span>
          <span>5 in a row to win</span>
          <span>•</span>
          <span>Developed by Nguyễn Minh Thuần</span>
        </div>
      </section>
    </main>
  )
}

export default App
