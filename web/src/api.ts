// Small typed client for the HoursTracker API.

export interface Person { id: number; name: string; email: string | null; defaultRate: number; isActive: boolean }
export interface Client { id: number; name: string; notes: string | null; isActive: boolean }
export interface Project {
  id: number; clientId: number; clientName: string; name: string
  rate: number | null; billableByDefault: boolean; isActive: boolean
}
export interface TimeEntry {
  id: number; personId: number; personName: string; projectId: number; projectName: string
  clientId: number; clientName: string; date: string; hours: number; description: string | null
  isBillable: boolean; rate: number | null; amount: number; isInvoiced: boolean
}
export interface TimeEntryInput {
  personId: number; projectId: number; date: string; hours: number
  description?: string | null; isBillable?: boolean | null; rate?: number | null
}
export interface SummaryRow {
  key: string; id: number | null; name: string; totalHours: number; billableHours: number
  nonBillableHours: number; billableAmount: number; uninvoicedAmount: number; entries: number
}
export interface SummaryResult { groupBy: string; from: string | null; to: string | null; rows: SummaryRow[]; total: SummaryRow }

export interface EntryFilter {
  personId?: number; clientId?: number; projectId?: number
  from?: string; to?: string; billable?: boolean; invoiced?: boolean
}

const base = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

export class ApiError extends Error {
  status: number
  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(base + path, {
    ...init,
    headers: { 'Content-Type': 'application/json', ...(init?.headers ?? {}) },
  })
  if (!res.ok) {
    let message = `Request failed (${res.status})`
    try {
      const body = await res.json()
      if (body.errors) message = Object.values(body.errors as Record<string, string[]>).flat().join(' ')
      else if (body.error) message = body.error
      else if (body.title) message = body.title
    } catch { /* not JSON */ }
    throw new ApiError(message, res.status)
  }
  return res.status === 204 ? (undefined as T) : res.json()
}

export function query(params: object): string {
  const q = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '') q.set(k, String(v))
  }
  const s = q.toString()
  return s ? `?${s}` : ''
}

const json = (method: string, body: unknown): RequestInit => ({ method, body: JSON.stringify(body) })

export const api = {
  people: {
    list: (includeInactive = false) => request<Person[]>(`/api/people${query({ includeInactive })}`),
    create: (p: Omit<Person, 'id'>) => request<Person>('/api/people', json('POST', p)),
    update: (id: number, p: Omit<Person, 'id'>) => request<Person>(`/api/people/${id}`, json('PUT', p)),
    remove: (id: number) => request<void>(`/api/people/${id}`, { method: 'DELETE' }),
  },
  clients: {
    list: (includeInactive = false) => request<Client[]>(`/api/clients${query({ includeInactive })}`),
    create: (c: Omit<Client, 'id'>) => request<Client>('/api/clients', json('POST', c)),
    update: (id: number, c: Omit<Client, 'id'>) => request<Client>(`/api/clients/${id}`, json('PUT', c)),
    remove: (id: number) => request<void>(`/api/clients/${id}`, { method: 'DELETE' }),
  },
  projects: {
    list: (includeInactive = false) => request<Project[]>(`/api/projects${query({ includeInactive })}`),
    create: (p: Omit<Project, 'id' | 'clientName'>) => request<Project>('/api/projects', json('POST', p)),
    update: (id: number, p: Omit<Project, 'id' | 'clientName'>) => request<Project>(`/api/projects/${id}`, json('PUT', p)),
    remove: (id: number) => request<void>(`/api/projects/${id}`, { method: 'DELETE' }),
  },
  entries: {
    list: (f: EntryFilter) => request<TimeEntry[]>(`/api/entries${query(f)}`),
    create: (e: TimeEntryInput) => request<TimeEntry>('/api/entries', json('POST', e)),
    update: (id: number, e: TimeEntryInput) => request<TimeEntry>(`/api/entries/${id}`, json('PUT', e)),
    remove: (id: number) => request<void>(`/api/entries/${id}`, { method: 'DELETE' }),
    markInvoiced: (ids: number[], invoiced: boolean) =>
      request<{ updated: number }>('/api/entries/mark-invoiced', json('POST', { ids, invoiced })),
  },
  reports: {
    summary: (f: EntryFilter, groupBy: string) => request<SummaryResult>(`/api/reports/summary${query({ ...f, groupBy })}`),
    csvUrl: (f: EntryFilter) => `${base}/api/reports/entries.csv${query(f)}`,
  },
}
