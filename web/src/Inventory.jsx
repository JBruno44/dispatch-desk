import { useEffect, useState } from 'react'

// Shows yard stock from the C# API and lets you correct a count.
export default function Inventory() {
  const [products, setProducts] = useState([])
  const [error, setError] = useState('')
  const [editing, setEditing] = useState(null)   // id of the row being edited
  const [draft, setDraft] = useState('')

  async function load() {
    try {
      const res = await fetch('/api/products')
      if (!res.ok) throw new Error(`Server said ${res.status}`)
      setProducts(await res.json())
      setError('')
    } catch (e) {
      setError(`Couldn't load inventory: ${e.message}. Is the C# API running?`)
    }
  }

  useEffect(() => { load() }, [])   // runs once when the page opens

  async function save(id) {
    const res = await fetch(`/api/products/${id}/quantity`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ quantityOnHand: Number(draft) }),
    })
    if (!res.ok) { setError(await res.text()); return }
    setEditing(null)
    load()
  }

  const low = products.filter(p => p.needsReorder).length

  return (
    <section className="panel">
      <div className="panel-head">
        <h2>Yard inventory</h2>
        {low > 0 && <span className="badge warn">{low} to reorder</span>}
      </div>
      {error && <p className="error">{error}</p>}
      <table>
        <thead>
          <tr><th>Material</th><th className="num">On hand</th><th className="num">Reorder at</th><th>Status</th><th>Supplier</th><th></th></tr>
        </thead>
        <tbody>
          {products.map(p => (
            <tr key={p.id} className={p.needsReorder ? 'low' : ''}>
              <td>{p.name}</td>
              <td className="num">
                {editing === p.id
                  ? <input id={`qty-${p.id}`} type="number" min="0" value={draft}
                      onChange={e => setDraft(e.target.value)}
                      onKeyDown={e => e.key === 'Enter' && save(p.id)} autoFocus />
                  : <>{p.quantityOnHand.toLocaleString()} {p.unit}</>}
              </td>
              <td className="num">{p.reorderLevel.toLocaleString()} {p.unit}</td>
              <td>{p.needsReorder ? <span className="badge warn">Reorder</span> : <span className="badge ok">OK</span>}</td>
              <td>{p.supplier}</td>
              <td className="actions">
                {editing === p.id
                  ? <><button onClick={() => save(p.id)}>Save</button><button className="plain" onClick={() => setEditing(null)}>Cancel</button></>
                  : <button className="plain" onClick={() => { setEditing(p.id); setDraft(String(p.quantityOnHand)) }}>Update count</button>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
