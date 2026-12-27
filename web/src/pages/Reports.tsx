import { useState } from 'react'
import { api, type EntryFilter } from '../api'
import { ErrorNote } from '../components/ErrorNote'
import { useData } from '../hooks'
import { fmtHours, fmtMoney, isoDate, monthStart } from '../format'

type GroupBy = 'person' | 'client' | 'project' | 'day'

export function Reports() {
  const [today] = useState(() => isoDate(new Date()))
  const [from, setFrom] = useState(monthStart(today))
  const [to, setTo] = useState(today)
  const [personId, setPersonId] = useState('')
  const [clientId, setClientId] = useState('')
  const [projectId, setProjectId] = useState('')
  const [billing, setBilling] = useState<'all' | 'billable' | 'uninvoiced'>('all')
  const [groupBy, setGroupBy] = useState<GroupBy>('person')
  const [selected, setSelected] = useState<Set<number>>(new Set())
  const [actionError, setActionError] = useState<string | null>(null)

  const people = useData(() => api.people.list(true), [])
  const clients = useData(() => api.clients.list(true), [])
  const projects = useData(() => api.projects.list(true), [])

  const filter: EntryFilter = {
    from: from || undefined,
    to: to || undefined,
    personId: personId ? Number(personId) : undefined,
    clientId: clientId ? Number(clientId) : undefined,
    projectId: projectId ? Number(projectId) : undefined,
    billable: billing === 'all' ? undefined : true,
    invoiced: billing === 'uninvoiced' ? false : undefined,
  }
  const key = JSON.stringify(filter)
  const summary = useData(() => api.reports.summary(filter, groupBy), [key, groupBy])
  const entries = useData(() => api.entries.list(filter), [key])

  const list = entries.data ?? []
  const visibleProjects = (projects.data ?? []).filter(p => !clientId || p.clientId === Number(clientId))

  function toggle(id: number) {
    const next = new Set(selected)
    if (next.has(id)) next.delete(id)
    else next.add(id)
    setSelected(next)
  }

  async function mark(invoiced: boolean) {
    try {
      await api.entries.markInvoiced([...selected], invoiced)
      setSelected(new Set())
      setActionError(null)
      await Promise.all([entries.reload(), summary.reload()])
    } catch (err) {
      setActionError(err instanceof Error ? err.message : String(err))
    }
  }

  return (
    <>
      <section className="card">
        <div className="filters">
          <label>From<input type="date" value={from} onChange={e => setFrom(e.target.value)} /></label>
          <label>To<input type="date" value={to} onChange={e => setTo(e.target.value)} /></label>
          <label>Person
            <select value={personId} onChange={e => setPersonId(e.target.value)}>
              <option value="">Everyone</option>
              {(people.data ?? []).map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>
          <label>Client
            <select value={clientId} onChange={e => { setClientId(e.target.value); setProjectId('') }}>
              <option value="">All clients</option>
              {(clients.data ?? []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </label>
          <label>Project
            <select value={projectId} onChange={e => setProjectId(e.target.value)}>
              <option value="">All projects</option>
              {visibleProjects.map(p => <option key={p.id} value={p.id}>{p.clientName} / {p.name}</option>)}
            </select>
          </label>
          <label>Show
            <select value={billing} onChange={e => setBilling(e.target.value as typeof billing)}>
              <option value="all">All hours</option>
              <option value="billable">Billable only</option>
              <option value="uninvoiced">Billable, not invoiced yet</option>
            </select>
          </label>
          <label>Group by
            <select value={groupBy} onChange={e => setGroupBy(e.target.value as GroupBy)}>
              <option value="person">Person</option>
              <option value="client">Client</option>
              <option value="project">Project</option>
              <option value="day">Day</option>
            </select>
          </label>
          <a className="button" href={api.reports.csvUrl(filter)} download>Download CSV</a>
        </div>
      </section>

      <section className="card">
        <ErrorNote message={summary.error} />
        {summary.data && (
          <table className="summary">
            <thead>
              <tr>
                <th>{groupBy[0].toUpperCase() + groupBy.slice(1)}</th>
                <th className="num">Total h</th><th className="num">Billable h</th><th className="num">Non-billable h</th>
                <th className="num">Billable $</th><th className="num">Not invoiced $</th>
              </tr>
            </thead>
            <tbody>
              {summary.data.rows.map(r => (
                <tr key={r.key}>
                  <td>{r.name}</td>
                  <td className="num">{fmtHours(r.totalHours)}</td>
                  <td className="num">{fmtHours(r.billableHours)}</td>
                  <td className="num">{fmtHours(r.nonBillableHours)}</td>
                  <td className="num">{fmtMoney(r.billableAmount)}</td>
                  <td className="num">{fmtMoney(r.uninvoicedAmount)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr>
                <td>Total</td>
                <td className="num">{fmtHours(summary.data.total.totalHours)}</td>
                <td className="num">{fmtHours(summary.data.total.billableHours)}</td>
                <td className="num">{fmtHours(summary.data.total.nonBillableHours)}</td>
                <td className="num">{fmtMoney(summary.data.total.billableAmount)}</td>
                <td className="num">{fmtMoney(summary.data.total.uninvoicedAmount)}</td>
              </tr>
            </tfoot>
          </table>
        )}
        {summary.data && summary.data.rows.length === 0 && <p className="muted">No hours match these filters.</p>}
      </section>

      <section className="card">
        <div className="row spread">
          <h2>Entries ({list.length})</h2>
          <div className="row">
            <button disabled={!selected.size} onClick={() => mark(true)}>Mark {selected.size || ''} invoiced</button>
            <button disabled={!selected.size} onClick={() => mark(false)}>Un-mark</button>
          </div>
        </div>
        <ErrorNote message={actionError ?? entries.error} />
        <table>
          <thead>
            <tr>
              <th><input type="checkbox" aria-label="Select all"
                checked={list.length > 0 && selected.size === list.length}
                onChange={e => setSelected(e.target.checked ? new Set(list.map(t => t.id)) : new Set())} /></th>
              <th>Date</th><th>Person</th><th>Client / project</th><th>Description</th>
              <th className="num">Hours</th><th className="num">Rate</th><th className="num">Amount</th><th></th>
            </tr>
          </thead>
          <tbody>
            {list.map(t => (
              <tr key={t.id}>
                <td><input type="checkbox" checked={selected.has(t.id)} onChange={() => toggle(t.id)} /></td>
                <td>{t.date}</td>
                <td>{t.personName}</td>
                <td>{t.clientName} / {t.projectName}</td>
                <td>{t.description}</td>
                <td className="num">{fmtHours(t.hours)}</td>
                <td className="num">{t.rate != null ? fmtMoney(t.rate) : '—'}</td>
                <td className="num">{t.isBillable ? fmtMoney(t.amount) : <span className="muted">n/b</span>}</td>
                <td>{t.isInvoiced && <span className="badge">invoiced</span>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </>
  )
}
