import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE = __ENV.BASE_URL || 'http://localhost:5080';
const params = { headers: { Authorization: `Bearer ${__ENV.TOKEN}` } };

export const options = {
  stages: [
    { duration: '20s', target: 20 },
    { duration: '1m', target: 50 },
    { duration: '20s', target: 0 }
  ],
  thresholds: {
    http_req_duration: ['p(95)<300'],
    http_req_failed: ['rate<0.01']
  },
  summaryTrendStats: ['avg', 'min', 'med', 'p(95)', 'p(99)', 'max']
};

export default function () {
  const shifts = http.get(`${BASE}/api/v1/shifts?page=1&pageSize=20&sortBy=startsAt`, params);
  check(shifts, { 'shifts: статус 200': r => r.status === 200 });

  const employees = http.get(`${BASE}/api/v1/employees?page=1&pageSize=10&sortBy=fullName`, params);
  check(employees, { 'employees: статус 200': r => r.status === 200 });

  sleep(0.05);
}
