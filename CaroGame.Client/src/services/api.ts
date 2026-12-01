export type Mark = 'X' | 'O'

export type GameDto = {
  id: string
  cells: number[][]
  currentPlayer: Mark
  status: 'InProgress' | 'Won' | 'Draw'
  winner: 'None' | Mark
  playerXId: string | null
  playerOId: string | null
}

export type Me = { id: string; name: string }

const TOKEN_KEY = 'token'

// sessionStorage: each browser tab keeps its own login, so two tabs can be two players
export const getToken = () => sessionStorage.getItem(TOKEN_KEY)

export function saveToken(token: string | null) {
  if (token) sessionStorage.setItem(TOKEN_KEY, token)
  else sessionStorage.removeItem(TOKEN_KEY)
}

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

const DEFAULT_MESSAGES: Record<number, string> = {
  401: 'Please log in first',
  403: "It's not your turn",
  404: 'Game not found',
}

async function request<T>(path: string, method = 'GET', body?: unknown): Promise<T> {
  const headers: Record<string, string> = {}
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  const token = getToken()
  if (token) headers['Authorization'] = `Bearer ${token}`

  const res = await fetch(path, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  })

  const text = await res.text()

  if (!res.ok) {
    let message = text
    try {
      message = JSON.parse(text)
    } catch {
      // plain-text error body, keep as is
    }
    throw new ApiError(
      res.status,
      (typeof message === 'string' && message) ||
        DEFAULT_MESSAGES[res.status] ||
        `Request failed (${res.status})`,
    )
  }

  return (text ? JSON.parse(text) : undefined) as T
}

export const register = (username: string, password: string) =>
  request<void>('/auth/register', 'POST', { username, password })

export const login = async (username: string, password: string) =>
  (await request<{ token: string }>('/auth/login', 'POST', { username, password })).token

export const getMe = () => request<Me>('/me')
export const createGame = () => request<GameDto>('/games', 'POST')
export const getGame = (id: string) => request<GameDto>(`/games/${id}`)
export const joinGame = (id: string) => request<GameDto>(`/games/${id}/join`, 'POST')
export const makeMove = (id: string, row: number, col: number) =>
  request<GameDto>(`/games/${id}/moves`, 'POST', { row, col })