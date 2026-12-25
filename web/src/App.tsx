import { useStored } from './hooks'
import { Timesheet } from './pages/Timesheet'
import { Reports } from './pages/Reports'
import { People } from './pages/People'
import { Clients } from './pages/Clients'

const tabs = [
  { id: 'timesheet', label: 'Timesheet' },
  { id: 'reports', label: 'Reports & billing' },
  { id: 'people', label: 'People' },
  { id: 'clients', label: 'Clients & projects' },
] as const

type TabId = (typeof tabs)[number]['id']

export default function App() {
  const [tab, setTab] = useStored<TabId>('ht.tab', 'timesheet')

  return (
    <div className="app">
      <header className="topbar">
        <h1>Hours Tracker</h1>
        <nav>
          {tabs.map(t => (
            <button key={t.id} className={t.id === tab ? 'tab active' : 'tab'} onClick={() => setTab(t.id)}>
              {t.label}
            </button>
          ))}
        </nav>
      </header>
      <main>
        {tab === 'timesheet' && <Timesheet />}
        {tab === 'reports' && <Reports />}
        {tab === 'people' && <People />}
        {tab === 'clients' && <Clients />}
      </main>
    </div>
  )
}
