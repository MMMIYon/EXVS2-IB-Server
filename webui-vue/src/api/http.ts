export class ApiError extends Error {
  status: number
  body?: unknown

  constructor(status: number, message: string, body?: unknown) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.body = body
  }
}

async function parseResponse<T>(res: Response): Promise<T> {
  const contentType = res.headers.get('content-type') || ''
  const isJson = contentType.includes('application/json')

  if (!res.ok) {
    const errBody = isJson ? await res.json().catch(() => undefined) : await res.text().catch(() => undefined)
    throw new ApiError(res.status, `HTTP ${res.status} ${res.statusText}`, errBody)
  }

  if (res.status === 204) {
    return undefined as T
  }

  if (isJson) {
    return (await res.json()) as T
  }

  return (await res.text()) as unknown as T
}

export const http = {
  async get<T>(url: string, init?: RequestInit): Promise<T> {
    const res = await fetch(url, {
      method: 'GET',
      headers: { Accept: 'application/json', ...(init?.headers || {}) },
      ...init,
    })
    return parseResponse<T>(res)
  },

  async post<T, B = unknown>(url: string, body?: B, init?: RequestInit): Promise<T> {
    const res = await fetch(url, {
      method: 'POST',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
        ...(init?.headers || {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
      ...init,
    })
    return parseResponse<T>(res)
  },

  async put<T, B = unknown>(url: string, body?: B, init?: RequestInit): Promise<T> {
    const res = await fetch(url, {
      method: 'PUT',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
        ...(init?.headers || {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
      ...init,
    })
    return parseResponse<T>(res)
  },

  async delete<T>(url: string, init?: RequestInit): Promise<T> {
    const res = await fetch(url, {
      method: 'DELETE',
      headers: { Accept: 'application/json', ...(init?.headers || {}) },
      ...init,
    })
    return parseResponse<T>(res)
  },
}
