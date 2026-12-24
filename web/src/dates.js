// Dates as the API wants them: "2026-12-19", in the local time zone.
// (Don't use toISOString() for this: it converts to UTC and can land on the wrong day in the evening.)
export function toIsoDate(d) {
  const pad = n => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}

function isWeekend(d) {
  return d.getDay() === 0 || d.getDay() === 6
}

// The next day trucks run (Monday to Friday), starting from tomorrow.
export function nextDeliveryDay() {
  const d = new Date()
  do { d.setDate(d.getDate() + 1) } while (isWeekend(d))
  return toIsoDate(d)
}

export function addDays(iso, days) {
  const [y, m, d] = iso.split('-').map(Number)
  return toIsoDate(new Date(y, m - 1, d + days))
}

// Step forward or back through delivery days only, skipping weekends.
export function addDeliveryDays(iso, step) {
  let next = addDays(iso, step)
  while (isWeekend(parseIso(next))) next = addDays(next, step)
  return next
}

export function parseIso(iso) {
  const [y, m, d] = iso.split('-').map(Number)
  return new Date(y, m - 1, d)
}

// "2026-12-19" -> "Sat, Dec 19"
export function prettyDate(iso) {
  return parseIso(iso).toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric' })
}

// "2026-12-21" -> "Monday, December 21, 2026"
export function longDate(iso) {
  return parseIso(iso).toLocaleDateString('en-US', { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' })
}
