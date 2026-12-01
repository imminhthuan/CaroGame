import { useCallback, useEffect, useState } from 'react'
import { HubConnectionBuilder } from '@microsoft/signalr'
import './App.css'
import {
  ApiError,
  createGame,
  getGame,
  getMe,
  getToken,
  joinGame,
  login,
  makeMove,
  register,
  saveToken,
} from './services/api'
import type { GameDto, Me } from './services/api'

type Player = 'X' | 'O'
type Cell = Player | null

const BOARD_SIZE = 15

function createBoard(): Cell[][] {
  return Array.from({ length: BOARD_SIZE }, () =>
    Array.from({ length: BOARD_SIZE }, () => null),
  )
}

// checkWinner was removed: the backend now decides who wins.

function App() {
  const [board, setBoard] = useState<Cell[][]>(createBoard)
  const [currentPlayer, setCurrentPlayer] = useState<Player>('X')
  const [winner, setWinner] = useState<Player | null>(null)
  const [moves, setMoves] = useState(0)

  // Online state
  const [me, setMe] = useState<Me | null>(null)
  const [game, setGame] = useState<GameDto | null>(null)
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [joinId, setJoinId] = useState('')
  const [error, setError] = useState('')

  // Copy the game returned by the backend into the board state above
  const applyGame = useCallback((g: GameDto) => {
    setGame(g)
    setBoard(g.cells.map((row) => row.map((v) => (v === 1 ? 'X' : v === 2 ? 'O' : null))))
    setCurrentPlayer(g.currentPlayer)
    setWinner(g.winner === 'None' ? null : g.winner)
    setMoves(g.cells.flat().filter((v) => v !== 0).length)
  }, [])

  function resetLocalState() {
    setBoard(createBoard())
    setCurrentPlayer('X')
    setWinner(null)
    setMoves(0)
  }

  // Restore the login after a page refresh
  useEffect(() => {
    if (!getToken()) return
    getMe()
      .then(setMe)
      .catch(() => saveToken(null))
  }, [])

  // Realtime updates (SignalR) for the game we are in
  const gameId = game?.id
  useEffect(() => {
    if (!gameId) return

    const connection = new HubConnectionBuilder()
      .withUrl('/gamehub')
      .withAutomaticReconnect()
      .build()

    connection.on('GameUpdated', (updated: GameDto) => applyGame(updated))
    connection.onreconnected(() => {
      // groups are per connection, so join again and refresh the board
      void connection.invoke('JoinGame', gameId)
      getGame(gameId)
        .then(applyGame)
        .catch(() => undefined)
    })

    let stopped = false
    connection
      .start()
      .then(() => connection.invoke('JoinGame', gameId))
      .then(() => getGame(gameId)) // catch up on moves made while connecting
      .then((latest) => {
        if (!stopped) applyGame(latest)
      })
      .catch(() => undefined) // happens when the effect is cleaned up mid-connect

    return () => {
      stopped = true
      void connection.stop()
    }
  }, [gameId, applyGame])

  async function run(action: () => Promise<void>) {
    setError('')
    try {
      await action()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Something went wrong')
    }
  }

  function handleAuth(isRegister: boolean) {
    void run(async () => {
      if (isRegister) await register(username, password)
      try {
        saveToken(await login(username, password))
      } catch (e) {
        if (e instanceof ApiError && e.status === 401) {
          throw new Error('Wrong username or password')
        }
        throw e
      }
      setMe(await getMe())
      setPassword('')
    })
  }

  function handleLogout() {
    saveToken(null)
    setMe(null)
    setGame(null)
    setError('')
    resetLocalState()
  }

  function handleJoin() {
    void run(async () => applyGame(await joinGame(joinId.trim())))
  }

  function handleLeave() {
    setGame(null)
    setJoinId('')
    setError('')
    resetLocalState()
  }

  function handleCellClick(row: number, col: number) {
    if (!game || board[row][col] !== null || winner) return
    void run(async () => applyGame(await makeMove(game.id, row, col)))
  }

  // "New Game" now asks the backend for a fresh game (you play X)
  function handleReset() {
    void run(async () => applyGame(await createGame()))
  }

  const isDraw = moves === BOARD_SIZE * BOARD_SIZE && !winner

  const myMark: Player | null =
    game && me ? (game.playerXId === me.id ? 'X' : game.playerOId === me.id ? 'O' : null) : null
  const waiting = !!game && !game.playerOId
  const isMyTurn = !!game && !winner && !isDraw && !waiting && myMark === currentPlayer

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

        <div className="game-badge">{me ? me.name : 'ONLINE'}</div>
      </header>

      <section className="game-content">
        <div className="game-intro">
          <span className="eyebrow">CLASSIC BOARD GAME</span>
          <h2>Ready to play?</h2>
          <p>Make five consecutive marks to win.</p>
        </div>

        {error && <div className="error-banner">{error}</div>}

        {!me && (
          <div className="game-panel compact">
            <form
              onSubmit={(e) => {
                e.preventDefault()
                handleAuth(false)
              }}
            >
              <input
                className="field"
                placeholder="Username"
                autoComplete="username"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
              />
              <input
                className="field"
                type="password"
                placeholder="Password (at least 6 characters)"
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
              <div className="button-row">
                <button type="submit" className="reset-button">
                  Log in
                </button>
                <button
                  type="button"
                  className="reset-button secondary"
                  onClick={() => handleAuth(true)}
                >
                  Register
                </button>
              </div>
            </form>
          </div>
        )}

        {me && !game && (
          <div className="game-panel compact">
            <button className="reset-button" onClick={handleReset}>
              <span>＋</span> New Game
            </button>

            <div className="lobby-divider">or join a game</div>

            <input
              className="field"
              placeholder="Game ID"
              value={joinId}
              onChange={(e) => setJoinId(e.target.value)}
            />
            <div className="button-row">
              <button className="reset-button" disabled={!joinId.trim()} onClick={handleJoin}>
                Join Game
              </button>
              <button className="reset-button secondary" onClick={handleLogout}>
                Log out
              </button>
            </div>
          </div>
        )}

        {me && game && (
          <div className="game-panel">
            <div className="game-info">
              <div className="player-card">
                <div className={`player-symbol ${currentPlayer === 'X' && !winner ? 'active' : ''}`}>
                  X
                </div>
                <div className="player-details">
                  <span>{me ? me.name : 'Player 1'}</span>
                  <strong>Cross{myMark === 'X' ? ' (you)' : ''}</strong>
                </div>
              </div>

              <div className="versus">VS</div>

              <div className="player-card">
                <div className={`player-symbol player-o ${currentPlayer === 'O' && !winner ? 'active' : ''}`}>
                  O
                </div>
                <div className="player-details">
                  <span>{me ? me.name : 'Player 2'}</span>
                  <strong>Circle{myMark === 'O' ? ' (you)' : ''}</strong>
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
              ) : waiting ? (
                <span>Waiting for an opponent…</span>
              ) : (
                <span>
                  <span className={`turn-dot ${currentPlayer === 'O' ? 'dot-o' : ''}`} />
                  Player <strong>{currentPlayer}</strong>'s turn{isMyTurn ? ' (you)' : ''}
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
                      disabled={cell !== null || winner !== null || !isMyTurn}
                      aria-label={`Row ${rowIndex + 1}, column ${colIndex + 1}, ${cell ?? 'empty'}`}
                    >
                      {cell}
                    </button>
                  )),
                )}
              </div>
            </div>

            <div className="game-id">
              <span>Game ID</span>
              <code>{game.id}</code>
              <button
                className="link-button"
                onClick={() => void navigator.clipboard.writeText(game.id)}
              >
                Copy
              </button>
              <button className="link-button" onClick={handleLeave}>
                Leave
              </button>
            </div>

            <button className="reset-button" onClick={handleReset}>
              <span>↻</span> New Game
            </button>
          </div>
        )}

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