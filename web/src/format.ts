const money = new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD' })

export const fmtMoney = (n: number) => money.format(n)
export const fmtHours = (n: number) => n.toFixed(2)

/** Local date as yyyy-mm-dd (not UTC, so late-evening entries land on the right day). */
export function isoDate(d: Date): string {
  const y = d.getFullYear()
  const m = String(d.getMonth() + 1).padStart(2, '0')
  const day = String(d.getDate()).padStart(2, '0')
  return `${y}-${m}-${day}`
}

export function parseIso(s: string): Date {
  const [y, m, d] = s.split('-').map(Number)
  return new Date(y, m - 1, d)
}

export function addDays(s: string, days: number): string {
  const d = parseIso(s)
  d.setDate(d.getDate() + days)
  return isoDate(d)
}

/** Sunday that starts the week containing the date. */
export function weekStart(s: string): string {
  const d = parseIso(s)
  d.setDate(d.getDate() - d.getDay())
  return isoDate(d)
}

export function dayLabel(s: string): string {
  return parseIso(s).toLocaleDateString(undefined, { weekday: 'short', month: 'short', day: 'numeric' })
}

export function monthStart(s: string): string {
  return s.slice(0, 8) + '01'
}
