import { useEffect, useState } from 'react'
import { addDeliveryDays, prettyDate } from './dates.js'

// The daily board: one column per truck, showing its load and its stops for the chosen day.
export default function Board({ date, setDate, onOpenLog }) {
  const [trucks, setTrucks] = useState([])
  const [orders, setOrders] = useState([])
  const [error, setError] = useState('')

  async function load() {
    try {
      const [t, o] = await Promise.all([
        fetch(`/api/trucks?date=${date}`),
        fetch(`/api/orders?date=${date}`),
      ])
      if (!t.ok || !o.ok) throw new Error('the server returned an error')
      setTrucks(await t.json())
      setOrders(await o.json())
      setError('')
    } catch (e) {
      setError(`Couldn't load the board: ${e.message}. Is the C# API running?`)
    }
  }

  // Reload whenever the date changes.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { load() }, [date])

  async function cancel(order) {
    if (!window.confirm(`Cancel ${order.customerName}'s order? Its material goes back into yard stock.`)) return
    const res = await fetch(`/api/orders/${order.id}/cancel`, { method: 'POST' })
    if (!res.ok) { setError((await res.json()).error); return }
    load()
  }

  return (
    <section className="panel">
      <div className="panel-head">
        <h2>Deliveries for {prettyDate(date)}</h2>
        <div className="day-nav">
          <button className="plain" onClick={() => setDate(addDeliveryDays(date, -1))} aria-label="Previous day">‹</button>
          <input id="board-date" type="date" value={date} onChange={e => e.target.value && setDate(e.target.value)} />
          <button className="plain" onClick={() => setDate(addDeliveryDays(date, 1))} aria-label="Next day">›</button>
        </div>
      </div>
      {error && <p className="error">{error}</p>}

      <div className="trucks">
        {trucks.map(t => {
          const stops = orders.filter(o => o.truckId === t.id && o.status === 'Scheduled')
          const pct = Math.min(100, Math.round((t.loadLbs / t.capacityLbs) * 100))
          return (
            <div className="truck" key={t.id}>
              <div className="truck-head">
                <h3>{t.name}</h3>
                <button className="plain small" onClick={() => onOpenLog(t.id)}>Driver log</button>
              </div>
              <div className="load">
                <div className="bar"><div className={pct > 90 ? 'fill full' : 'fill'} style={{ width: `${pct}%` }} /></div>
                <span>{t.loadLbs.toLocaleString()} / {t.capacityLbs.toLocaleString()} lbs · {stops.length} {stops.length === 1 ? 'stop' : 'stops'}</span>
              </div>
              {stops.length === 0 && <p className="empty">No deliveries booked.</p>}
              {stops.map(o => (
                <article className="stop" key={o.id}>
                  <div className="stop-head">
                    <strong>{o.customerName}</strong>
                    <span className="weight">{o.totalWeightLbs.toLocaleString()} lbs</span>
                  </div>
                  <div className="addr">{o.jobAddress}</div>
                  <ul>{o.lines.map(l => <li key={l.id}>{l.quantity.toLocaleString()} {l.product.unit} · {l.product.name}</li>)}</ul>
                  {o.requestedDate !== o.deliveryDate &&
                    <div className="moved">Asked for {prettyDate(o.requestedDate)}; moved to the next open delivery day</div>}
                  <button className="plain small" onClick={() => cancel(o)}>Cancel order</button>
                </article>
              ))}
            </div>
          )
        })}
      </div>
    </section>
  )
}
