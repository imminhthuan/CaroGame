# CaroGame

![CI](https://github.com/imminhthuan/CaroGame/actions/workflows/ci.yml/badge.svg)

A real-time, two-player Caro (Gomoku) web game: get **five in a row** on a 15×15 board to win.
Built with **ASP.NET Core (.NET 10)** on the backend and **React + TypeScript** on the frontend.

<!-- TODO: add a screenshot or GIF of two browser tabs playing, e.g. docs/demo.gif -->
<!-- TODO: add the live demo link once deployed -->

## Features

- Register and log in (JWT authentication, passwords hashed with BCrypt)
- Create a game and share its ID; a second player joins as **O**, the creator plays **X**
- Real-time board updates for both players with **SignalR**
- Server-side rules: turn order, move validation, win and draw detection
- Games are saved to a database, so a game survives a server restart
- Unit-tested game logic and a GitHub Actions pipeline that builds and tests every push

## Tech stack

| Layer | Technology |
| --- | --- |
| Backend | ASP.NET Core Minimal API, .NET 10 |
| Realtime | SignalR |
| Database | SQLite with Entity Framework Core |
| Auth | JWT Bearer, BCrypt.Net |
| Frontend | React, TypeScript, Vite |
| Tests | xUnit |
| CI | GitHub Actions |

## Project structure

```
CaroGame/
├── CaroGame.Core/      # Game rules (Board, Game). No dependencies on web or database
├── CaroGame.Api/       # HTTP API, SignalR hub, EF Core, authentication
├── CaroGame.Tests/     # xUnit tests for the game rules
├── CaroGame.Client/    # React + Vite frontend
└── .github/workflows/  # CI pipeline
```

## Design notes

- **The server is the single source of truth.** The React client only sends moves and renders the state it receives. Every move is validated on the server, so a modified client cannot cheat.
- **`CaroGame.Core` is pure C#.** The rules know nothing about HTTP or the database, which keeps them easy to test.
- **Games are stored as a list of moves.** To read a game, the API replays its moves through `Game`, so the rules live in one place only.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (22 or newer recommended)

### 1. Set the JWT signing key

The key is read from configuration and is not stored in the repository. Use .NET user-secrets (use your own random value of at least 32 characters):

```bash
dotnet user-secrets init --project CaroGame.Api
dotnet user-secrets set "Jwt:Key" "<a-long-random-string>" --project CaroGame.Api
```

### 2. Run the backend

```bash
dotnet run --project CaroGame.Api
```

The API listens on `http://localhost:5218`. The SQLite database (`caro.db`) is created automatically on first run.

### 3. Run the frontend

```bash
cd CaroGame.Client
npm install
npm.cmd run dev
```

Open `http://localhost:5173`. The Vite dev server proxies API and SignalR requests to the backend.

### 4. Play

1. Open the app in **two browser tabs**. Each tab keeps its own login.
2. In tab 1, register a user and click **New Game**, then copy the game ID.
3. In tab 2, register another user, paste the ID and click **Join Game**.
4. Take turns. Moves appear in both tabs instantly.

### Run the tests

```bash
dotnet test
```

## API overview

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| POST | `/auth/register` | No | Create an account |
| POST | `/auth/login` | No | Returns a JWT |
| GET | `/me` | Yes | Current user |
| POST | `/games` | Yes | Create a game (you play X) |
| GET | `/games/{id}` | No | Get the current state of a game |
| POST | `/games/{id}/join` | Yes | Join a game as O |
| POST | `/games/{id}/moves` | Yes | Play a move: `{ "row": 7, "col": 7 }` |

**SignalR hub:** `/gamehub`. The client calls `JoinGame(gameId)` and listens for the `GameUpdated` event.

## Roadmap

- [ ] Docker setup and a public demo
- [ ] EF Core migrations instead of `EnsureCreated`
- [ ] API integration tests
- [ ] Serve the built React app from the API
- [ ] Build and lint the frontend in CI

## Author

Nguyễn Minh Thuần ([@imminhthuan](https://github.com/imminhthuan))
