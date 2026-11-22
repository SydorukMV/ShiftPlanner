import crypto from 'node:crypto';

const [, , username, password = 'Passw0rd!'] = process.argv;
const base = 'http://localhost:8080/realms/shift-planner/protocol/openid-connect';
const clientId = 'shift-planner-spa';
const redirectUri = 'http://localhost:4200/';

const verifier = crypto.randomBytes(32).toString('base64url');
const challenge = crypto.createHash('sha256').update(verifier).digest('base64url');

const authorize = await fetch(`${base}/auth?${new URLSearchParams({
  client_id: clientId,
  redirect_uri: redirectUri,
  response_type: 'code',
  scope: 'openid profile email',
  code_challenge: challenge,
  code_challenge_method: 'S256',
  state: crypto.randomUUID()
})}`, { redirect: 'manual' });

const cookies = authorize.headers.getSetCookie().map(c => c.split(';')[0]).join('; ');
const page = await authorize.text();
const action = page.match(/action="([^"]*login-actions\/authenticate[^"]*)"/)[1].replaceAll('&amp;', '&');

const login = await fetch(action, {
  method: 'POST',
  redirect: 'manual',
  headers: { 'Content-Type': 'application/x-www-form-urlencoded', Cookie: cookies },
  body: new URLSearchParams({ username, password, credentialId: '' })
});
const code = new URL(login.headers.get('location')).searchParams.get('code');

const token = await fetch(`${base}/token`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
  body: new URLSearchParams({
    grant_type: 'authorization_code',
    client_id: clientId,
    code,
    redirect_uri: redirectUri,
    code_verifier: verifier
  })
});

process.stdout.write((await token.json()).access_token);
