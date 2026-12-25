import { useEffect, useMemo, useState } from 'react'
import { api, type Project, type TimeEntry, type TimeEntryInput } from '../api'
import { ErrorNote } from '../components/ErrorNote'
import { useData, useStored } from '../hooks'
import { addDays, dayLabel, fmtHours, fmtMoney, isoDate, weekStart } from '../format'

interface FormState {
  id?: number
  date: string
  projectId: string
  hours: string
  description: string
  isBillable: boolean
  rate: string
}

const emptyForm = (date: string, projectId = ''): FormState =>
  ({ date, projectId, hours: '', description: '', isBillable: true, rate: '' })

export function Timesheet() {
  const [today] = useState(() => isoDate(new Date()))
  const [personId, setPersonId] = useStored<number | null>('ht.person', null)
  const [week, setWeek] = useState(weekStart(today))
  const weekEnd = addDays(week, 6)

  const people = useData(() => api.people.list(), [])
  const projects = useData(() => api.projects.list(), [])
  const entries = useData(
    () => (personId ? api.entries.list({ personId, from: week, to: weekEnd }) : Promise.resolve([])),
    [personId, week],
  )

  // Pick the first person automatically if none is chosen yet.
  useEffect(() => {
    const list = people.data
    if (list && list.length && !list.some(p => p.id === personId)) setPersonId(list[0].id)
  }, [people.data, personId, setPersonId])

  const [form, setForm] = useState<FormState>(emptyForm(today))
  const [saveError, setSaveError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const projectById = useMemo(() => new Map((projects.data ?? []).map(p => [p.id, p])), [projects.data])

  function chooseProject(id: string) {
    const p = projectById.get(Number(id))
    setForm(f => ({ ...f, projectId: id, isBillable: p ? p.billableByDefault : f.isBillable }))
  }

  async function save(e: React.FormEvent) {
    e.preventDefault()
    if (!personId) return
    const input: TimeEntryInput = {
      personId,
      projectId: Number(form.projectId),
      date: form.date,
      hours: Number(form.hours),
      description: form.description || null,
      isBillable: form.isBillable,
      rate: form.isBillable && form.rate !== '' ? Number(form.rate) : null,
    }
    setSaving(true)
    try {
      if (form.id) await api.entries.update(form.id, input)
      else await api.entries.create(input)
      setForm(emptyForm(form.date, form.projectId))
      setSaveError(null)
      await entries.reload()
    } catch (err) {
      setSaveError(err instanceof Error ? err.message : String(err))
    } finally {
      setSaving(false)
    }
  }

  function edit(t: TimeEntry) {
    setForm({
      id: t.id, date: t.date, projectId: String(t.projectId), hours: String(t.hours),
      description: t.description ?? '', isBillable: t.isBillable, rate: t.rate?.toString() ?? '',
    })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  async function remove(t: TimeEntry) {
    if (!confirm(`Delete ${fmtHours(t.hours)} h on ${t.projectName}?`)) return
    try {
      await api.entries.remove(t.id)
      await entries.reload()
    } catch (err) {
      setSaveError(err instanceof Error ? err.message : String(err))
    }
  }

  const days = Array.from({ length: 7 }, (_, i) => addDays(week, i))
  const list = entries.data ?? []
  const weekTotal = list.reduce((s, t) => s + t.hours, 0)
  const weekBillable = list.filter(t => t.isBillable).reduce((s, t) => s + t.hours, 0)
  const weekAmount = list.reduce((s, t) => s + t.amount, 0)

  if (people.data && people.data.length === 0) {
    return <section className="card"><p>Add a person on the <b>People</b> tab to start tracking hours.</p></section>
  }

  return (
    <>
      <section className="card">
        <div className="row spread">
          <label>
            Tracking hours for{' '}
            <select value={personId ?? ''} onChange={e => setPersonId(Number(e.target.value))}>
              {(people.data ?? []).map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>
          <Timer onStop={hours => setForm(f => ({ ...f, hours: String(hours) }))} personId={personId} />
        </div>

        <form className="entry-form" onSubmit={save}>
          <label>Date<input type="date" required value={form.date} onChange={e => setForm({ ...form, date: e.target.value })} /></label>
          <label className="grow">Project
            <select required value={form.projectId} onChange={e => chooseProject(e.target.value)}>
              <option value="">Choose a project…</option>
              {groupByClient(projects.data ?? []).map(([client, ps]) => (
                <optgroup key={client} label={client}>
                  {ps.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                </optgroup>
              ))}
            </select>
          </label>
          <label>Hours<input type="number" required min="0.01" max="24" step="0.01" placeholder="1.5"
            value={form.hours} onChange={e => setForm({ ...form, hours: e.target.value })} /></label>
          <label className="grow">What did you work on?
            <input value={form.description} maxLength={2000} onChange={e => setForm({ ...form, description: e.target.value })} /></label>
          <label className="check"><input type="checkbox" checked={form.isBillable}
            onChange={e => setForm({ ...form, isBillable: e.target.checked })} /> Billable</label>
          {form.isBillable && (
            <label>Rate ($/h)<input type="number" min="0" step="0.01" placeholder="auto"
              value={form.rate} onChange={e => setForm({ ...form, rate: e.target.value })} /></label>
          )}
          <div className="actions">
            <button type="submit" className="primary" disabled={saving || !personId}>{form.id ? 'Save changes' : 'Add hours'}</button>
            {form.id && <button type="button" onClick={() => setForm(emptyForm(form.date, form.projectId))}>Cancel</button>}
          </div>
        </form>
        <ErrorNote message={saveError ?? projects.error ?? people.error} />
        <p className="hint">Leave the rate empty to use the project's rate, or the person's rate if the project has none.</p>
      </section>

      <section className="card">
        <div className="row spread">
          <div className="row">
            <button onClick={() => setWeek(addDays(week, -7))} aria-label="Previous week">‹</button>
            <strong>{dayLabel(week)} – {dayLabel(weekEnd)}</strong>
            <button onClick={() => setWeek(addDays(week, 7))} aria-label="Next week">›</button>
            {week !== weekStart(today) && <button onClick={() => setWeek(weekStart(today))}>This week</button>}
          </div>
          <div className="totals">
            <span><b>{fmtHours(weekTotal)}</b> h total</span>
            <span><b>{fmtHours(weekBillable)}</b> h billable</span>
            <span><b>{fmtMoney(weekAmount)}</b></span>
          </div>
        </div>
        <ErrorNote message={entries.error} />
        {days.map(day => {
          const dayEntries = list.filter(t => t.date === day)
          if (!dayEntries.length) return null
          const dayTotal = dayEntries.reduce((s, t) => s + t.hours, 0)
          return (
            <div key={day} className="day">
              <h3>{dayLabel(day)} <span className="muted">{fmtHours(dayTotal)} h</span></h3>
              <table>
                <tbody>
                  {dayEntries.map(t => (
                    <tr key={t.id}>
                      <td className="proj">{t.clientName} / {t.projectName}</td>
                      <td>{t.description}</td>
                      <td className="num">{fmtHours(t.hours)} h</td>
                      <td className="num">{t.isBillable ? fmtMoney(t.amount) : <span className="muted">not billable</span>}</td>
                      <td className="row-actions">
                        {t.isInvoiced
                          ? <span className="badge">invoiced</span>
                          : <><button onClick={() => edit(t)}>Edit</button><button onClick={() => remove(t)}>Delete</button></>}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        })}
        {!entries.loading && list.length === 0 && <p className="muted">No hours this week yet.</p>}
      </section>
    </>
  )
}

function groupByClient(projects: Project[]): [string, Project[]][] {
  const map = new Map<string, Project[]>()
  for (const p of projects) map.set(p.clientName, [...(map.get(p.clientName) ?? []), p])
  return [...map.entries()]
}

/** A start/stop timer kept in this browser, one per person. Stopping fills in the hours. */
function Timer({ personId, onStop }: { personId: number | null; onStop: (hours: number) => void }) {
  const [timers, setTimers] = useStored<Record<string, number>>('ht.timers', {})
  const startedAt = personId ? timers[personId] : undefined
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    if (!startedAt) return
    const id = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(id)
  }, [startedAt])

  if (!personId) return null

  const start = () => { setNow(Date.now()); setTimers({ ...timers, [personId]: Date.now() }) }
  const stop = () => {
    const hours = Math.max(0.01, Math.round(((Date.now() - (startedAt ?? Date.now())) / 3_600_000) * 100) / 100)
    const rest = { ...timers }
    delete rest[personId]
    setTimers(rest)
    onStop(hours)
  }

  if (!startedAt) return <button onClick={start}>▶ Start timer</button>

  const secs = Math.max(0, Math.floor((now - startedAt) / 1000))
  const clock = `${Math.floor(secs / 3600)}:${String(Math.floor(secs / 60) % 60).padStart(2, '0')}:${String(secs % 60).padStart(2, '0')}`
  return <button className="timer-on" onClick={stop}>■ Stop {clock}</button>
}
