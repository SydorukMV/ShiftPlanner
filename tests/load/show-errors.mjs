import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const tokenScript = fileURLToPath(new URL('./get-token.mjs', import.meta.url));
const token = user => execFileSync(process.execPath, [tokenScript, user]).toString();
const admin = token('admin');
const manager = token('vasyl.kravets');
const employee = token('olena.koval');
const base = 'http://localhost:5080/api/v1';
const parts = { 1: [], 2: [] };

async function call(part, title, method, url, tok, body, show = true) {
  const res = await fetch(url, {
    method,
    headers: { ...(tok ? { Authorization: `Bearer ${tok}` } : {}), ...(body ? { 'Content-Type': 'application/json' } : {}) },
    body: body ? JSON.stringify(body) : undefined
  });
  const text = await res.text();
  if (show) {
    parts[part].push(`# ${title}`);
    parts[part].push(`> ${method} ${url.replace('http://localhost:5080', '')}`);
    if (body) parts[part].push(JSON.stringify(body));
    parts[part].push(`< ${res.status} ${res.statusText}`);
    if (text) parts[part].push(JSON.stringify(JSON.parse(text), null, 2));
    parts[part].push('');
  }
  return text ? JSON.parse(text) : null;
}

const monday = new Date();
monday.setDate(monday.getDate() - ((monday.getDay() + 6) % 7));
const at = (days, h) => {
  const d = new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + days);
  const p = n => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(h)}:00:00`;
};

await call(1, '401: запит без токена', 'GET', `${base}/shifts`, null);
await call(1, '400: некоректні дані працівника (admin)', 'POST', `${base}/employees`, admin,
  { personnelNumber: 'X1', fullName: 'A', email: 'bad', roleId: 0, hourlyRate: -5, maxWeeklyHours: 100 });
await call(1, '403: працівник запитує список працівників', 'GET', `${base}/employees`, employee);
await call(1, '404: неіснуюча зміна (manager)', 'GET', `${base}/shifts/9999`, manager);

await call(2, '409: дубльований табельний номер (admin)', 'POST', `${base}/employees`, admin,
  { personnelNumber: 'E-001', fullName: 'Тест Тестенко', email: 'test@shift.local', roleId: 1, hourlyRate: 150, maxWeeklyHours: 40 });
const morning = await call(2, '', 'POST', `${base}/shifts`, manager, { workZoneId: 3, shiftTypeId: 1, startsAt: at(28, 6), requiredEmployees: 1, status: 'Draft' }, false);
const day = await call(2, '', 'POST', `${base}/shifts`, manager, { workZoneId: 3, shiftTypeId: 2, startsAt: at(28, 14), requiredEmployees: 1, status: 'Draft' }, false);
await call(2, '', 'POST', `${base}/shifts/${morning.id}/assignments`, manager, { employeeId: 11 }, false);
await call(2, `422: призначення на зміну ${day.id} (14:00) після зміни ${morning.id} (06:00–14:00)`, 'POST', `${base}/shifts/${day.id}/assignments`, manager, { employeeId: 11 });
await call(2, '', 'DELETE', `${base}/shifts/${day.id}`, manager, null, false);
await call(2, '', 'DELETE', `${base}/shifts/${morning.id}`, manager, null, false);
await call(2, '500 у Production: недоступна БД, деталі винятку не повертаються', 'GET', 'http://localhost:5090/api/v1/reference/roles', manager);

console.log([...parts[1], ...parts[2]].join('\n').trim());
