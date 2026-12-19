import { useEffect, useState } from 'react'
import { nextDeliveryDay, prettyDate } from './dates.js'

const emptyLine = () => ({ productId: '', quantity: '' })

// Order entry: who, where, when and what. The C# API picks the truck and day.
export default function NewOrder({ onScheduled }) {
  const [products, setProducts] = useState([])
  const [customerName, setCustomerName] = useState('')
  const [jobAddress, setJobAddress] = useState('')
  const [requestedDate, setRequestedDate] = useState(nextDeliveryDay())
  const [lines, setLines] = useState([emptyLine()])
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    fetch('/api/products').then(r => r.json()).then(setProducts).catch(() => setError('Couldn\'t load products. Is the C# API running?'))
  }, [])

  function updateLine(i, field, value) {
    setLines(lines.map((l, j) => (j === i ? { ...l, [field]: value } : l)))
  }

  // Running weight total, so the dispatcher can see roughly how big the load is.
  const weight = lines.reduce((sum, l) => {
    const p = products.find(p => p.id === Number(l.productId))
    return sum + (p ? p.weightLbs * (Number(l.quantity) || 0) : 0)
  }, 0)

  async function submit(e) {
    e.preventDefault()
    setSaving(true)
    setError('')
    const body = {
      customerName,
      jobAddress,
      requestedDate,
      lines: lines.filter(l => l.productId).map(l => ({ productId: Number(l.productId), quantity: Number(l.quantity) })),
    }
    const res = await fetch('/api/orders', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    })
    setSaving(false)
    const data = await res.json()
    if (!res.ok) { setError(data.error ?? 'Something went wrong.'); return }

    setCustomerName(''); setJobAddress(''); setLines([emptyLine()])
    onScheduled(data)
  }

  return (
    <section className="panel narrow">
      <div className="panel-head"><h2>New order</h2></div>
      <form onSubmit={submit} className="form">
        <label htmlFor="customer">Customer</label>
        <input id="customer" value={customerName} onChange={e => setCustomerName(e.target.value)} placeholder="e.g. Sunrise Homes" />

        <label htmlFor="address">Job address</label>
        <input id="address" value={jobAddress} onChange={e => setJobAddress(e.target.value)} placeholder="e.g. 1450 Lake Nona Blvd, Lot 12" />

        <label htmlFor="date">Delivery date</label>
        <input id="date" type="date" value={requestedDate} onChange={e => setRequestedDate(e.target.value)} />

        <div className="lines-head">Items</div>
        {lines.map((l, i) => (
          <div className="line" key={i}>
            <select id={`product-${i}`} aria-label="Material" value={l.productId} onChange={e => updateLine(i, 'productId', e.target.value)}>
              <option value="">Choose material…</option>
              {products.map(p => <option key={p.id} value={p.id}>{p.name} ({p.quantityOnHand.toLocaleString()} {p.unit} in yard)</option>)}
            </select>
            <input id={`qty-${i}`} aria-label="Quantity" type="number" min="1" value={l.quantity} onChange={e => updateLine(i, 'quantity', e.target.value)} placeholder="Qty" />
            {lines.length > 1 && <button type="button" className="plain" onClick={() => setLines(lines.filter((_, j) => j !== i))} aria-label="Remove item">✕</button>}
          </div>
        ))}
        <button type="button" className="plain add" onClick={() => setLines([...lines, emptyLine()])}>+ Add item</button>

        <div className="total">Estimated weight: <strong>{weight.toLocaleString()} lbs</strong></div>
        {error && <p className="error">{error}</p>}
        <button type="submit" disabled={saving}>{saving ? 'Scheduling…' : 'Schedule delivery'}</button>
        <p className="hint">The order goes on the first truck with room on {prettyDate(requestedDate || nextDeliveryDay())}, or the next weekday that has space. Trucks run Monday to Friday.</p>
      </form>
    </section>
  )
}
