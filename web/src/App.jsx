import Inventory from './Inventory.jsx'
import './App.css'

export default function App() {
  return (
    <div className="app">
      <header className="top">
        <h1>Dispatch Desk</h1>
        <span className="sub">Orders, trucks and yard inventory</span>
      </header>
      <main>
        <Inventory />
      </main>
    </div>
  )
}
