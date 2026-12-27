import { useState } from 'react'
import { api, type Person } from '../api'
import { ErrorNote } from '../components/ErrorNote'
import { useData } from '../hooks'
import { fmtMoney } from '../format'

const blank = { name: '', email: '', defaultRate: '', isActive: true }

export function People() {
  const people = useData(() => api.people.list(true), [])
  const [editing, setEditing] = useState<number | null>(null)
  const [form, setForm] = useState(blank)
  const [error, setError] = useState<string | null>(null)

  function edit(p: Person) {
    setEditing(p.id)
    setForm({ name: p.name, email: p.email ?? '', defaultRate: String(p.defaultRate), isActive: p.isActive })
  }

  async function save(e: React.FormEvent) {
    e.preventDefault()
    const body = { name: form.name, email: form.email || null, defaultRate: Number(form.defaultRate || 0), isActive: form.isActive }
    try {
      if (editing) await api.people.update(editing, body)
      else await api.people.create(body)
      setEditing(null)
      setForm(blank)
      setError(null)
      await people.reload()
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    }
  }

  async function remove(p: Person) {
    if (!confirm(`Delete ${p.name}?`)) return
    try {
      await api.people.remove(p.id)
      await people.reload()
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    }
  }

  return (
    <>
      <section className="card">
        <h2>{editing ? 'Edit person' : 'Add a person'}</h2>
        <form className="entry-form" onSubmit={save}>
          <label className="grow">Name<input required maxLength={200} value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></label>
          <label className="grow">Email<input type="email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} /></label>
          <label>Default rate ($/h)<input type="number" min="0" step="0.01" value={form.defaultRate}
            onChange={e => setForm({ ...form, defaultRate: e.target.value })} /></label>
          <label className="check"><input type="checkbox" checked={form.isActive}
            onChange={e => setForm({ ...form, isActive: e.target.checked })} /> Active</label>
          <div className="actions">
            <button className="primary" type="submit">{editing ? 'Save' : 'Add person'}</button>
            {editing && <button type="button" onClick={() => { setEditing(null); setForm(blank) }}>Cancel</button>}
          </div>
        </form>
        <ErrorNote message={error ?? people.error} />
      </section>

      <section className="card">
        <table>
          <thead><tr><th>Name</th><th>Email</th><th className="num">Default rate</th><th>Status</th><th></th></tr></thead>
          <tbody>
            {(people.data ?? []).map(p => (
              <tr key={p.id} className={p.isActive ? '' : 'inactive'}>
                <td>{p.name}</td>
                <td>{p.email}</td>
                <td className="num">{fmtMoney(p.defaultRate)}</td>
                <td>{p.isActive ? 'Active' : 'Inactive'}</td>
                <td className="row-actions"><button onClick={() => edit(p)}>Edit</button><button onClick={() => remove(p)}>Delete</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </>
  )
}
