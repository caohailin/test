const BASE = '/api/v1'

export interface ApiResult<T> {
  code: number
  message: string
  data: T
}

export async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = localStorage.getItem('xc_token')
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...(options.headers as Record<string, string> || {})
  }
  const res = await fetch(BASE + path, { ...options, headers })
  const json: ApiResult<T> = await res.json()
  if (!res.ok || json.code !== 0) throw new Error(json.message || `HTTP ${res.status}`)
  return json.data
}

export const api = {
  login: (email: string, password: string) =>
    request<{ token: string; email: string; name: string; role: string }>('/auth/login', {
      method: 'POST', body: JSON.stringify({ email, password })
    }),
  metaEntities: () => request<Array<{ key: string; label: string; numberPrefix: string | null }>>('/meta/entities'),
  metaEntity: (key: string) => request<{ key: string; label: string; fields: unknown[]; actions: unknown[] }>(`/meta/entities/${key}`),
  list: (entity: string, query = '') => request<Record<string, unknown>[]>(`/data/${entity}${query ? '?' + query : ''}`),
  create: (entity: string, body: unknown) => request<Record<string, unknown>>(`/data/${entity}`, { method: 'POST', body: JSON.stringify(body) }),
  update: (entity: string, id: string, body: unknown) => request<Record<string, unknown>>(`/data/${entity}/${id}`, { method: 'PUT', body: JSON.stringify(body) }),
  action: (entity: string, id: string, action: string, confirm = false) =>
    request<Record<string, unknown>>(`/data/${entity}/${id}/actions/${action}${confirm ? '?confirm=true' : ''}`, { method: 'POST' }),
  dashboard: () => request<Record<string, number>>('/finance/dashboard'),
  pnl: (projectId: string) => request<Record<string, unknown>>(`/finance/projects/${projectId}/pnl`)
}
