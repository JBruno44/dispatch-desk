import { useEffect, useState } from 'react'
import { longDate } from './dates.js'

// The route sheet a driver takes out: what to load, then each stop in order.
// The C# API builds it (GET /api/trucks/{id}/log); this page lays it out for printing.
export default function DriverLog({ truckId, date, onBack }) {
  const [log, setLog] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    fetch(`/api/trucks/${truckId}/log?date=${date}`)
      .then(async r => { if (!r.ok) throw new Error((await r.json()).error); return r.json() })
      .then(setLog)
      .catch(e => setError(`Couldn't load the driver log: ${e.message}`))
  }, [truckId, date])

  if (error) return <section className="panel"><p className="error">{error}</p><button className="plain" onClick={onBack}>‹ Back to board</button></section>
  if (!log) return <section className="panel"><p className="empty">Loading…</p></section>

  return (
    <section className="panel log">
      <div className="panel-head no-print">
        <button className="plain" onClick={onBack}>‹ Back to board</button>
        <button onClick={() => window.print()}>Print</button>
      </div>

      <header className="log-head">
        <div>
          <div className="eyebrow">Driver log</div>
          <h2>{log.truckName}</h2>
          <div className="log-date">{longDate(log.date)}</div>
        </div>
        <dl className="log-facts">
          <div><dt>Stops</dt><dd>{log.stops.length}</dd></div>
          <div><dt>Load</dt><dd>{log.totalWeightLbs.toLocaleString()} / {log.capacityLbs.toLocaleString()} lbs</dd></div>
          <div><dt>Driver</dt><dd className="blank" /></div>
        </dl>
      </header>

      {log.stops.length === 0 ? <p className="empty">Nothing is booked on this truck for this day.</p> : <>
        <h3>Load list</h3>
        <table className="load-list">
          <thead><tr><th>Material</th><th className="num">Quantity</th><th className="num">Weight</th><th className="check">Loaded</th></tr></thead>
          <tbody>
            {log.loadList.map(i => (
              <tr key={i.product}>
                <td>{i.product}</td>
                <td className="num">{i.quantity.toLocaleString()} {i.unit}</td>
                <td className="num">{i.weightLbs.toLocaleString()} lbs</td>
                <td className="check"><span className="box" /></td>
              </tr>
            ))}
          </tbody>
        </table>

        <h3>Stops</h3>
        <ol className="log-stops">
          {log.stops.map(s => (
            <li key={s.orderId}>
              <div className="stop-num">{s.number}</div>
              <div className="stop-body">
                <div className="stop-head">
                  <strong>{s.customerName}</strong>
                  <span className="weight">Order #{s.orderId} · {s.weightLbs.toLocaleString()} lbs</span>
                </div>
                <div className="addr">{s.jobAddress}</div>
                <ul>{s.lines.map(l => <li key={l.product}>{l.quantity.toLocaleString()} {l.unit} · {l.product}</li>)}</ul>
                <div className="sign">
                  <span>Received by <span className="blank" /></span>
                  <span>Time <span className="blank short" /></span>
                </div>
              </div>
            </li>
          ))}
        </ol>
      </>}
    </section>
  )
}
