import { useState } from 'react'
import Board from './Board.jsx'
import NewOrder from './NewOrder.jsx'
import Inventory from './Inventory.jsx'
import DriverLog from './DriverLog.jsx'
import { nextDeliveryDay, prettyDate } from './dates.js'
import './App.css'

const tabs = [
  { id: 'board', label: 'Daily board' },
  { id: 'new', label: 'New order' },
  { id: 'inventory', label: 'Yard inventory' },
]

export default function App() {
  const [tab, setTab] = useState('board')
  const [boardDate, setBoardDate] = useState(nextDeliveryDay())
  const [notice, setNotice] = useState('')
  const [logTruck, setLogTruck] = useState(null)   // truck id whose driver log is open

  // After an order is scheduled, jump to the board for the day it's going out.
  function handleScheduled(order) {
    const moved = order.deliveryDate !== order.requestedDate
    setNotice(`Order #${order.id} scheduled on Truck ${order.truckId} for ${prettyDate(order.deliveryDate)}` +
      (moved ? ` (moved from ${prettyDate(order.requestedDate)})` : '') + '.')
    setBoardDate(order.deliveryDate)
    setTab('board')
  }

  return (
    <div className="app">
      <header className="top">
        <h1>Dispatch Desk</h1>
        <nav>
          {tabs.map(t => (
            <button key={t.id} className={tab === t.id ? 'tab active' : 'tab'} onClick={() => { setTab(t.id); setNotice(''); setLogTruck(null) }}>
              {t.label}
            </button>
          ))}
        </nav>
      </header>
      <main>
        {notice && <p className="notice">{notice}</p>}
        {tab === 'board' && logTruck !== null && <DriverLog truckId={logTruck} date={boardDate} onBack={() => setLogTruck(null)} />}
        {tab === 'board' && logTruck === null && <Board date={boardDate} setDate={setBoardDate} onOpenLog={id => { setNotice(''); setLogTruck(id) }} />}
        {tab === 'new' && <NewOrder onScheduled={handleScheduled} />}
        {tab === 'inventory' && <Inventory />}
      </main>
    </div>
  )
}
