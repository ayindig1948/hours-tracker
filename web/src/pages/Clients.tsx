import { useState } from 'react'
import { api, type Client, type Project } from '../api'
import { ErrorNote } from '../components/ErrorNote'
import { useData } from '../hooks'
import { fmtMoney } from '../format'

const blankClient = { name: '', notes: '', isActive: true }
const blankProject = { clientId: '', name: '', rate: '', billableByDefault: true, isActive: true }

export function Clients() {
  const clients = useData(() => api.clients.list(true), [])
  const projects = useData(() => api.projects.list(true), [])
  const [error, setError] = useState<string | null>(null)

  const [clientEdit, setClientEdit] = useState<number | null>(null)
  const [clientForm, setClientForm] = useState(blankClient)
  const [projectEdit, setProjectEdit] = useState<number | null>(null)
  const [projectForm, setProjectForm] = useState(blankProject)

  const run = async (fn: () => Promise<unknown>) => {
    try {
      await fn()
      setError(null)
      await Promise.all([clients.reload(), projects.reload()])
      return true
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
      return false
    }
  }

  async function saveClient(e: React.FormEvent) {
    e.preventDefault()
    const body = { name: clientForm.name, notes: clientForm.notes || null, isActive: clientForm.isActive }
    const ok = await run(() => clientEdit ? api.clients.update(clientEdit, body) : api.clients.create(body))
    if (ok) { setClientEdit(null); setClientForm(blankClient) }
  }

  async function saveProject(e: React.FormEvent) {
    e.preventDefault()
    const body = {
      clientId: Number(projectForm.clientId),
      name: projectForm.name,
      rate: projectForm.rate === '' ? null : Number(projectForm.rate),
      billableByDefault: projectForm.billableByDefault,
      isActive: projectForm.isActive,
    }
    const ok = await run(() => projectEdit ? api.projects.update(projectEdit, body) : api.projects.create(body))
    if (ok) { setProjectEdit(null); setProjectForm(blankProject) }
  }

  const editClient = (c: Client) => {
    setClientEdit(c.id)
    setClientForm({ name: c.name, notes: c.notes ?? '', isActive: c.isActive })
  }
  const editProject = (p: Project) => {
    setProjectEdit(p.id)
    setProjectForm({ clientId: String(p.clientId), name: p.name, rate: p.rate?.toString() ?? '', billableByDefault: p.billableByDefault, isActive: p.isActive })
  }

  return (
    <>
      <section className="card two-col">
        <form onSubmit={saveClient}>
          <h2>{clientEdit ? 'Edit client' : 'Add a client'}</h2>
          <label>Name<input required maxLength={200} value={clientForm.name} onChange={e => setClientForm({ ...clientForm, name: e.target.value })} /></label>
          <label>Notes<input value={clientForm.notes} onChange={e => setClientForm({ ...clientForm, notes: e.target.value })} /></label>
          <label className="check"><input type="checkbox" checked={clientForm.isActive}
            onChange={e => setClientForm({ ...clientForm, isActive: e.target.checked })} /> Active</label>
          <div className="actions">
            <button className="primary" type="submit">{clientEdit ? 'Save' : 'Add client'}</button>
            {clientEdit && <button type="button" onClick={() => { setClientEdit(null); setClientForm(blankClient) }}>Cancel</button>}
          </div>
        </form>

        <form onSubmit={saveProject}>
          <h2>{projectEdit ? 'Edit project' : 'Add a project'}</h2>
          <label>Client
            <select required value={projectForm.clientId} onChange={e => setProjectForm({ ...projectForm, clientId: e.target.value })}>
              <option value="">Choose a client…</option>
              {(clients.data ?? []).map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </label>
          <label>Project name<input required maxLength={200} value={projectForm.name} onChange={e => setProjectForm({ ...projectForm, name: e.target.value })} /></label>
          <label>Rate ($/h, optional)<input type="number" min="0" step="0.01" placeholder="use each person's rate"
            value={projectForm.rate} onChange={e => setProjectForm({ ...projectForm, rate: e.target.value })} /></label>
          <label className="check"><input type="checkbox" checked={projectForm.billableByDefault}
            onChange={e => setProjectForm({ ...projectForm, billableByDefault: e.target.checked })} /> Billable by default</label>
          <label className="check"><input type="checkbox" checked={projectForm.isActive}
            onChange={e => setProjectForm({ ...projectForm, isActive: e.target.checked })} /> Active</label>
          <div className="actions">
            <button className="primary" type="submit">{projectEdit ? 'Save' : 'Add project'}</button>
            {projectEdit && <button type="button" onClick={() => { setProjectEdit(null); setProjectForm(blankProject) }}>Cancel</button>}
          </div>
        </form>
      </section>
      <ErrorNote message={error ?? clients.error ?? projects.error} />

      {(clients.data ?? []).map(c => {
        const ps = (projects.data ?? []).filter(p => p.clientId === c.id)
        return (
          <section key={c.id} className={c.isActive ? 'card' : 'card inactive'}>
            <div className="row spread">
              <h2>{c.name} {!c.isActive && <span className="badge">inactive</span>}</h2>
              <div className="row-actions">
                <button onClick={() => editClient(c)}>Edit</button>
                <button onClick={() => confirm(`Delete ${c.name}?`) && run(() => api.clients.remove(c.id))}>Delete</button>
              </div>
            </div>
            {c.notes && <p className="muted">{c.notes}</p>}
            {ps.length === 0 ? <p className="muted">No projects yet.</p> : (
              <table>
                <thead><tr><th>Project</th><th className="num">Rate</th><th>Billable by default</th><th>Status</th><th></th></tr></thead>
                <tbody>
                  {ps.map(p => (
                    <tr key={p.id} className={p.isActive ? '' : 'inactive'}>
                      <td>{p.name}</td>
                      <td className="num">{p.rate != null ? fmtMoney(p.rate) : <span className="muted">person's rate</span>}</td>
                      <td>{p.billableByDefault ? 'Yes' : 'No'}</td>
                      <td>{p.isActive ? 'Active' : 'Inactive'}</td>
                      <td className="row-actions">
                        <button onClick={() => editProject(p)}>Edit</button>
                        <button onClick={() => confirm(`Delete ${p.name}?`) && run(() => api.projects.remove(p.id))}>Delete</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
        )
      })}
    </>
  )
}
