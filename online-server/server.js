'use strict';

const http = require('http');
const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const cfgPath = path.join(__dirname, 'firebase-applet-config.json');
const firebaseConfig = fs.existsSync(cfgPath) ? JSON.parse(fs.readFileSync(cfgPath, 'utf8')) : {};

const PROJECT_ID = process.env.GOOGLE_CLOUD_PROJECT || process.env.GCLOUD_PROJECT || firebaseConfig.projectId || 'total-justice-8v0ns';
const DATABASE_ID = process.env.FIRESTORE_DATABASE_ID || firebaseConfig.firestoreDatabaseId || 'gridforge-online-db';
const FIREBASE_API_KEY = process.env.FIREBASE_API_KEY || firebaseConfig.apiKey || '';
const MIN_APP_VERSION = process.env.MIN_APP_VERSION || '0.6.35';
const EXPECTED_APK_CERT_SHA256 = (process.env.EXPECTED_APK_CERT_SHA256 || '').toLowerCase();

const GRID_TEAMS = [
  { id: 0, code: 'MCL', name: 'McLaren' },
  { id: 1, code: 'FER', name: 'Ferrari' },
  { id: 2, code: 'RBR', name: 'Red Bull Racing' },
  { id: 3, code: 'MER', name: 'Mercedes' },
  { id: 4, code: 'AST', name: 'Aston Martin' },
  { id: 5, code: 'ALP', name: 'Alpine' },
  { id: 6, code: 'HAA', name: 'Haas' },
  { id: 7, code: 'RCB', name: 'Racing Bulls' },
  { id: 8, code: 'WIL', name: 'Williams' },
  { id: 9, code: 'AUD', name: 'Audi' },
  { id: 10, code: 'CAD', name: 'Cadillac' },
  { id: 11, code: 'APX', name: 'Apex GP' },
];
const F1_POINTS = [25, 18, 15, 12, 10, 8, 6, 4, 2, 1];

// ── GCP Metadata Server OAuth2 Access Token (Cloud Run -> Firestore Enterprise) ──
let cachedToken = { token: '', exp: 0 };
async function getGcpAccessToken() {
  if (cachedToken.token && Date.now() < cachedToken.exp - 60000) return cachedToken.token;
  const res = await fetch(
    'http://metadata.google.internal/computeMetadata/v1/instance/service-accounts/default/token',
    { headers: { 'Metadata-Flavor': 'Google' } }
  );
  if (!res.ok) throw new Error(`Metadata token error (${res.status})`);
  const data = await res.json();
  cachedToken = { token: data.access_token, exp: Date.now() + (data.expires_in || 300) * 1000 };
  return cachedToken.token;
}

// ── Minimal Firestore REST v1 Value Codec ──
function toFsVal(v) {
  if (v === null || v === undefined) return { nullValue: null };
  if (typeof v === 'boolean') return { booleanValue: v };
  if (typeof v === 'number') return Number.isInteger(v) ? { integerValue: String(v) } : { doubleValue: v };
  if (typeof v === 'string') return { stringValue: v };
  if (Array.isArray(v)) return { arrayValue: { values: v.map(toFsVal) } };
  if (typeof v === 'object') {
    const fields = {};
    for (const [k, val] of Object.entries(v)) {
      if (val !== undefined) fields[k] = toFsVal(val);
    }
    return { mapValue: { fields } };
  }
  return { stringValue: String(v) };
}

function fromFsVal(v) {
  if (!v || typeof v !== 'object') return null;
  if ('nullValue' in v) return null;
  if ('booleanValue' in v) return Boolean(v.booleanValue);
  if ('integerValue' in v) return Number(v.integerValue);
  if ('doubleValue' in v) return Number(v.doubleValue);
  if ('stringValue' in v) return v.stringValue;
  if ('timestampValue' in v) return v.timestampValue;
  if ('arrayValue' in v) return (v.arrayValue.values || []).map(fromFsVal);
  if ('mapValue' in v) {
    const out = {};
    for (const [k, val] of Object.entries(v.mapValue.fields || {})) out[k] = fromFsVal(val);
    return out;
  }
  return null;
}

function fromFsDoc(doc) {
  if (!doc || !doc.fields) return null;
  const out = {};
  for (const [k, v] of Object.entries(doc.fields)) out[k] = fromFsVal(v);
  return out;
}

const FS_BASE = `https://firestore.googleapis.com/v1/projects/${PROJECT_ID}/databases/${DATABASE_ID}/documents`;

async function fsGet(docPath) {
  const token = await getGcpAccessToken();
  const res = await fetch(`${FS_BASE}/${docPath}`, { headers: { Authorization: `Bearer ${token}` } });
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`Firestore GET ${res.status}: ${await res.text()}`);
  return fromFsDoc(await res.json());
}

async function fsSet(docPath, obj) {
  const token = await getGcpAccessToken();
  const body = toFsVal(obj).mapValue;
  const res = await fetch(`${FS_BASE}/${docPath}`, {
    method: 'PATCH',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!res.ok) throw new Error(`Firestore SET ${res.status}: ${await res.text()}`);
  return obj;
}

async function fsAdd(collection, obj) {
  const token = await getGcpAccessToken();
  const body = toFsVal(obj).mapValue;
  const res = await fetch(`${FS_BASE}/${collection}`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });
  if (!res.ok) throw new Error(`Firestore ADD ${res.status}: ${await res.text()}`);
  return res.json();
}

async function fsQueryLeaguesByMember(uid) {
  const token = await getGcpAccessToken();
  const res = await fetch(`${FS_BASE}:runQuery`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify({
      structuredQuery: {
        from: [{ collectionId: 'leagues' }],
        where: {
          fieldFilter: {
            field: { fieldPath: 'memberIds' },
            op: 'ARRAY_CONTAINS',
            value: { stringValue: uid },
          },
        },
        limit: 20,
      },
    }),
  });
  if (!res.ok) throw new Error(`Firestore QUERY ${res.status}: ${await res.text()}`);
  const rows = await res.json();
  return rows.filter((r) => r.document).map((r) => fromFsDoc(r.document));
}

async function fsQueryOpenLobbies() {
  const token = await getGcpAccessToken();
  const res = await fetch(`${FS_BASE}:runQuery`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body: JSON.stringify({
      structuredQuery: {
        from: [{ collectionId: 'leagues' }],
        where: {
          fieldFilter: {
            field: { fieldPath: 'status' },
            op: 'EQUAL',
            value: { stringValue: 'WAITING_FOR_RIVAL' },
          },
        },
        limit: 24,
      },
    }),
  });
  if (!res.ok) throw new Error(`Firestore LOBBIES ${res.status}: ${await res.text()}`);
  const rows = await res.json();
  const cutoff = Date.now() - 48 * 3600 * 1000;
  return rows
    .filter((r) => r.document)
    .map((r) => fromFsDoc(r.document))
    .filter((l) => l && l.isPublic !== false && (!l.updatedAtMs || l.updatedAtMs > cutoff))
    .sort((a, b) => (b.updatedAtMs || 0) - (a.updatedAtMs || 0))
    .slice(0, 10);
}

// ── Server-Persisted Session Secret for Seamless In-Game Sessions ──
let cachedSessionSecret = '';
async function getSessionSecret() {
  if (cachedSessionSecret) return cachedSessionSecret;
  const doc = await fsGet('server_meta/session_secret');
  if (doc && typeof doc.secret === 'string' && doc.secret.length >= 32) {
    cachedSessionSecret = doc.secret;
    return cachedSessionSecret;
  }
  const fresh = crypto.randomBytes(32).toString('hex');
  await fsSet('server_meta/session_secret', { secret: fresh, createdAtMs: Date.now() });
  cachedSessionSecret = fresh;
  return cachedSessionSecret;
}

async function signGameSession(uid, name) {
  const secret = await getSessionSecret();
  const payload = Buffer.from(
    JSON.stringify({ uid, name, iat: Date.now(), exp: Date.now() + 30 * 24 * 3600 * 1000 })
  ).toString('base64url');
  const sig = crypto.createHmac('sha256', secret).update(payload).digest('base64url');
  return `gf1.${payload}.${sig}`;
}

async function verifyGameSession(token) {
  const parts = token.split('.');
  if (parts.length !== 3 || parts[0] !== 'gf1') throw new Error('Malformed session token');
  const secret = await getSessionSecret();
  const expected = crypto.createHmac('sha256', secret).update(parts[1]).digest('base64url');
  const a = Buffer.from(parts[2]);
  const b = Buffer.from(expected);
  if (a.length !== b.length || !crypto.timingSafeEqual(a, b)) throw new Error('Invalid session signature');
  const payload = JSON.parse(Buffer.from(parts[1], 'base64url').toString('utf8'));
  if (!payload.uid || (payload.exp && Date.now() > payload.exp)) throw new Error('Session expired');
  return { uid: payload.uid, name: payload.name || 'Team Principal', email: '' };
}

// ── Firebase Auth ID Token Verification via Google Identity Toolkit ──
async function verifyFirebaseIdToken(idToken) {
  if (!idToken || idToken.length < 40) throw new Error('Missing Firebase ID token');
  const parts = idToken.split('.');
  if (parts.length !== 3) throw new Error('Malformed JWT');
  const payload = JSON.parse(Buffer.from(parts[1], 'base64url').toString('utf8'));
  if (payload.aud !== PROJECT_ID || payload.iss !== `https://securetoken.google.com/${PROJECT_ID}`) {
    throw new Error('Token project mismatch');
  }
  const res = await fetch(`https://identitytoolkit.googleapis.com/v1/accounts:lookup?key=${encodeURIComponent(FIREBASE_API_KEY)}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ idToken }),
  });
  if (!res.ok) throw new Error('Invalid or expired Firebase ID token');
  const data = await res.json();
  const user = data.users && data.users[0];
  if (!user || !user.localId) throw new Error('Account not found');
  return {
    uid: user.localId,
    name: user.displayName || (user.email ? user.email.split('@')[0] : 'Team Principal'),
    email: user.email || '',
  };
}

async function requireUser(req) {
  const authHeader = req.headers.authorization || '';
  const m = authHeader.match(/^Bearer\s+(.+)$/i);
  if (!m) throw new Error('Missing authorization token');
  const tok = m[1].trim();
  if (tok.startsWith('gf1.')) return verifyGameSession(tok);
  return verifyFirebaseIdToken(tok);
}

// ── Profile Helpers ──
function rankForRating(rating) {
  if (rating >= 1800) return 'WORLD CHAMPION';
  if (rating >= 1450) return 'ELITE PRINCIPAL';
  if (rating >= 1200) return 'PRO STRATEGIST';
  if (rating >= 1050) return 'CHALLENGER';
  return 'ROOKIE PRINCIPAL';
}

function cleanName(raw) {
  const s = String(raw || '').replace(/[^\w\s.-]/g, '').trim().slice(0, 22);
  return s.length >= 2 ? s : 'Team Principal';
}

function cleanNat(raw) {
  const s = String(raw || 'INA').toUpperCase().replace(/[^A-Z]/g, '').slice(0, 3);
  return s.length === 3 ? s : 'INA';
}

function cleanHex(raw) {
  const s = String(raw || 'E10600').toUpperCase().replace(/[^0-9A-F]/g, '').slice(0, 6);
  return s.length === 6 ? s : 'E10600';
}

async function getOrCreateProfile(uid, defaults = {}) {
  const existing = await fsGet(`profiles/${uid}`);
  if (existing) {
    existing.rankTitle = rankForRating(Number(existing.rating) || 1000);
    return existing;
  }
  const now = Date.now();
  const created = {
    uid,
    displayName: cleanName(defaults.displayName || 'Team Principal'),
    nationality: cleanNat(defaults.nationality || 'INA'),
    helmetHex: cleanHex(defaults.helmetHex || 'E10600'),
    favoriteTeamId: Math.min(11, Math.max(0, Number(defaults.favoriteTeamId) || 0)),
    wins: 0,
    podiums: 0,
    races: 0,
    points: 0,
    rating: 1000,
    antiCheatStatus: 'VERIFIED',
    createdAtMs: now,
    updatedAtMs: now,
  };
  await fsSet(`profiles/${uid}`, created);
  created.rankTitle = rankForRating(created.rating);
  return created;
}

async function awardProfileRaceStats(uid, teamId, finalOrder) {
  if (!uid) return;
  try {
    const prof = await getOrCreateProfile(uid);
    const d1 = teamId * 2;
    const d2 = teamId * 2 + 1;
    const pos1 = finalOrder.indexOf(d1);
    const pos2 = finalOrder.indexOf(d2);
    const bestPos = Math.min(pos1 >= 0 ? pos1 : 24, pos2 >= 0 ? pos2 : 24);
    const pts = (pos1 >= 0 && pos1 < 10 ? F1_POINTS[pos1] : 0) + (pos2 >= 0 && pos2 < 10 ? F1_POINTS[pos2] : 0);
    const next = {
      ...prof,
      races: (Number(prof.races) || 0) + 1,
      wins: (Number(prof.wins) || 0) + (bestPos === 0 ? 1 : 0),
      podiums: (Number(prof.podiums) || 0) + (bestPos < 3 ? 1 : 0),
      points: (Number(prof.points) || 0) + pts,
      rating: Math.max(800, (Number(prof.rating) || 1000) + Math.round(pts * 1.8) + (bestPos === 0 ? 25 : bestPos < 3 ? 12 : 4)),
      updatedAtMs: Date.now(),
    };
    delete next.rankTitle;
    await fsSet(`profiles/${uid}`, next);
  } catch (e) {
    console.error('awardProfileRaceStats failed:', e.message);
  }
}

// ── Anti-Cheat Validators ──
function parseSemver(v) {
  const m = String(v || '').trim().match(/^(\d+)\.(\d+)\.(\d+)$/);
  return m ? [Number(m[1]), Number(m[2]), Number(m[3])] : null;
}

function versionAtLeast(actual, minimum) {
  const a = parseSemver(actual);
  const b = parseSemver(minimum);
  if (!a || !b) return false;
  for (let i = 0; i < 3; i++) {
    if (a[i] !== b[i]) return a[i] > b[i];
  }
  return true;
}

function makeRoomCode() {
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  let out = 'GF-';
  for (let i = 0; i < 4; i++) out += chars[crypto.randomInt(0, chars.length)];
  return out;
}

function makeSeed() { return crypto.randomInt(100000, 999999999); }
function makeNonce() { return crypto.randomBytes(16).toString('hex'); }

function validateIntegrityPayload(integrity) {
  const reasons = [];
  if (!integrity || typeof integrity !== 'object') {
    reasons.push('Missing client integrity metadata');
    return reasons;
  }
  if (!versionAtLeast(integrity.appVersion, MIN_APP_VERSION)) {
    reasons.push(`Client version ${integrity.appVersion || 'unknown'} below minimum ${MIN_APP_VERSION}`);
  }
  if (EXPECTED_APK_CERT_SHA256) {
    const cert = String(integrity.certSha256 || '').toLowerCase();
    if (!cert || cert !== EXPECTED_APK_CERT_SHA256) {
      reasons.push('APK signing certificate mismatch (modified build rejected)');
    }
  }
  if (integrity.costCapSpent !== undefined) {
    const spent = Number(integrity.costCapSpent);
    if (!Number.isFinite(spent) || spent < 0 || spent > 95.01) {
      reasons.push('Cost cap limit exceeded (> $95M)');
    }
  }
  if (Array.isArray(integrity.partLevels)) {
    if (integrity.partLevels.length !== 4 || integrity.partLevels.some((v) => !Number.isInteger(v) || v < 0 || v > 5)) {
      reasons.push('Invalid car part upgrade levels detected');
    }
  }
  return reasons;
}

function validateRaceSubmission(league, payload) {
  const violations = validateIntegrityPayload(payload.integrity);
  if (Number(payload.round) !== Number(league.round)) {
    violations.push(`Round mismatch (submitted ${payload.round}, expected ${league.round})`);
  }
  if (!payload.roundNonce || payload.roundNonce !== league.roundNonce) {
    violations.push('Invalid or replayed roundNonce');
  }
  if (!Array.isArray(payload.order) || payload.order.length !== 24) {
    violations.push('Classification must contain all 24 cars (12 teams)');
  } else {
    const seen = new Set(payload.order);
    if (seen.size !== 24 || payload.order.some((id) => !Number.isInteger(id) || id < 0 || id >= 24)) {
      violations.push('Invalid or duplicate car IDs in classification');
    }
  }
  if (payload.fastestLapSec !== undefined && payload.fastestLapSec !== null && Number(payload.fastestLapSec) > 0) {
    const fl = Number(payload.fastestLapSec);
    if (!Number.isFinite(fl) || fl < 52.0 || fl > 260.0) {
      violations.push(`Physically impossible fastest lap (${fl}s)`);
    }
  }
  if (league.raceStartedAtMs) {
    const elapsedMs = Date.now() - Number(league.raceStartedAtMs);
    const minPhysicalMs = Math.max(8000, (Number(league.laps) || 12) * 1800);
    if (elapsedMs < minPhysicalMs) {
      violations.push(`Speedhack suspected: finished in ${elapsedMs}ms (min ${minPhysicalMs}ms)`);
    }
  }
  const expectedDigest = crypto
    .createHash('sha256')
    .update(`${league.roundNonce}:${league.roundSeed}:${(payload.order || []).join(',')}`)
    .digest('hex');
  if (payload.resultDigest && payload.resultDigest !== expectedDigest) {
    violations.push('Result integrity digest mismatch');
  }
  return { violations, expectedDigest };
}

async function logAntiCheat(leagueCode, uid, severity, reasons, meta = {}) {
  try {
    await fsAdd('audit_logs', {
      leagueCode: leagueCode || 'GLOBAL',
      uid: uid || 'anonymous',
      severity,
      reasons,
      meta,
      createdAtMs: Date.now(),
    });
  } catch (e) {
    console.error('audit log failed:', e.message);
  }
}

// ── HTTP Helpers ──
function sendJson(res, status, data) {
  const body = JSON.stringify(data);
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Access-Control-Allow-Origin': '*',
    'Access-Control-Allow-Headers': 'Content-Type, Authorization',
    'Access-Control-Allow-Methods': 'GET, POST, OPTIONS',
  });
  res.end(body);
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    let raw = '';
    req.on('data', (chunk) => {
      raw += chunk;
      if (raw.length > 256 * 1024) {
        reject(new Error('Body too large'));
        req.destroy();
      }
    });
    req.on('end', () => {
      if (!raw) return resolve({});
      try { resolve(JSON.parse(raw)); } catch { reject(new Error('Invalid JSON')); }
    });
    req.on('error', reject);
  });
}

function makeLeagueDoc(user, teamId, laps, venueKey, isPublic) {
  const code = makeRoomCode();
  const now = Date.now();
  return {
    code,
    status: 'WAITING_FOR_RIVAL',
    isPublic: isPublic !== false,
    seasonSeed: makeSeed(),
    round: 1,
    laps,
    venueKey,
    roundSeed: makeSeed(),
    roundNonce: makeNonce(),
    raceStartedAtMs: 0,
    hostUid: user.uid,
    hostName: user.name,
    hostTeamId: teamId,
    hostReady: false,
    rivalUid: '',
    rivalName: '',
    rivalTeamId: -1,
    rivalReady: false,
    memberIds: [user.uid],
    aiTeamIds: GRID_TEAMS.map((t) => t.id).filter((id) => id !== teamId),
    standings: Array(24).fill(0),
    submissions: {},
    lastVerifiedOrder: [],
    antiCheatFlags: 0,
    createdAtMs: now,
    updatedAtMs: now,
  };
}

const indexHtml = fs.readFileSync(path.join(__dirname, 'public', 'index.html'), 'utf8');

const server = http.createServer(async (req, res) => {
  if (req.method === 'OPTIONS') {
    res.writeHead(204, {
      'Access-Control-Allow-Origin': '*',
      'Access-Control-Allow-Headers': 'Content-Type, Authorization',
      'Access-Control-Allow-Methods': 'GET, POST, OPTIONS',
    });
    return res.end();
  }

  const url = new URL(req.url, `http://${req.headers.host || 'localhost'}`);
  const p = url.pathname;

  try {
    if (req.method === 'GET' && (p === '/' || p === '/index.html')) {
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
      return res.end(indexHtml);
    }

    if (req.method === 'GET' && p === '/api/health') {
      return sendJson(res, 200, {
        ok: true,
        service: 'gridforge-online-server',
        database: DATABASE_ID,
        minAppVersion: MIN_APP_VERSION,
        antiCheat: 'server-authoritative-v2',
        gridSize: 12,
        humanSlots: 2,
        aiSlots: 10,
      });
    }

    if (req.method === 'GET' && p === '/api/firebase-config') {
      return sendJson(res, 200, firebaseConfig);
    }

    if (req.method === 'GET' && p === '/api/teams') {
      return sendJson(res, 200, { teams: GRID_TEAMS });
    }

    // Direct 1-tap In-Game Session & Cloud Profile creation (no external browser needed)
    if (req.method === 'POST' && p === '/api/auth/session') {
      const body = await readJsonBody(req);
      const deviceKey = String(body.deviceKey || '').trim();
      if (deviceKey.length < 16 || deviceKey.length > 128) {
        return sendJson(res, 400, { error: 'Invalid deviceKey' });
      }
      const integrityErrors = validateIntegrityPayload(body.integrity);
      if (integrityErrors.length > 0) {
        await logAntiCheat('AUTH', 'device', 'REJECTED', integrityErrors);
        return sendJson(res, 403, { error: 'Anti-cheat check failed', reasons: integrityErrors });
      }
      const uid = 'mgr_' + crypto.createHash('sha256').update('gridforge-v1:' + deviceKey).digest('hex').slice(0, 20);
      let profile = await getOrCreateProfile(uid, {
        displayName: body.displayName,
        nationality: body.nationality,
        helmetHex: body.helmetHex,
        favoriteTeamId: body.favoriteTeamId,
      });
      if (body.displayName || body.nationality || body.helmetHex || body.favoriteTeamId !== undefined) {
        const updated = {
          ...profile,
          displayName: body.displayName ? cleanName(body.displayName) : profile.displayName,
          nationality: body.nationality ? cleanNat(body.nationality) : profile.nationality,
          helmetHex: body.helmetHex ? cleanHex(body.helmetHex) : profile.helmetHex,
          favoriteTeamId: body.favoriteTeamId !== undefined ? Math.min(11, Math.max(0, Number(body.favoriteTeamId) || 0)) : profile.favoriteTeamId,
          updatedAtMs: Date.now(),
        };
        delete updated.rankTitle;
        await fsSet(`profiles/${uid}`, updated);
        profile = { ...updated, rankTitle: rankForRating(Number(updated.rating) || 1000) };
      }
      const token = await signGameSession(uid, profile.displayName);
      return sendJson(res, 200, { token, profile });
    }

    // Authenticated routes below (supports BOTH direct in-game session AND Firebase Google ID token)
    let user;
    try {
      user = await requireUser(req);
    } catch (authErr) {
      return sendJson(res, 401, { error: authErr.message });
    }

    if (req.method === 'GET' && p === '/api/profile') {
      const profile = await getOrCreateProfile(user.uid, { displayName: user.name });
      return sendJson(res, 200, { profile });
    }

    if (req.method === 'POST' && p === '/api/profile') {
      const body = await readJsonBody(req);
      const current = await getOrCreateProfile(user.uid, { displayName: user.name });
      const updated = {
        ...current,
        displayName: body.displayName ? cleanName(body.displayName) : current.displayName,
        nationality: body.nationality ? cleanNat(body.nationality) : current.nationality,
        helmetHex: body.helmetHex ? cleanHex(body.helmetHex) : current.helmetHex,
        favoriteTeamId: body.favoriteTeamId !== undefined ? Math.min(11, Math.max(0, Number(body.favoriteTeamId) || 0)) : current.favoriteTeamId,
        updatedAtMs: Date.now(),
      };
      delete updated.rankTitle;
      await fsSet(`profiles/${user.uid}`, updated);
      const token = await signGameSession(user.uid, updated.displayName);
      return sendJson(res, 200, { token, profile: { ...updated, rankTitle: rankForRating(Number(updated.rating) || 1000) } });
    }

    if (req.method === 'GET' && p === '/api/lobbies') {
      const open = await fsQueryOpenLobbies();
      const lobbies = open.map((l) => ({
        code: l.code,
        hostName: l.hostName || 'Host',
        hostTeamId: Number(l.hostTeamId) || 0,
        venueKey: l.venueKey || 'bahrain',
        laps: Number(l.laps) || 12,
        round: Number(l.round) || 1,
      }));
      return sendJson(res, 200, { lobbies });
    }

    if (req.method === 'GET' && p === '/api/my-leagues') {
      const leagues = await fsQueryLeaguesByMember(user.uid);
      return sendJson(res, 200, { leagues });
    }

    if (req.method === 'POST' && p === '/api/quick-match') {
      const body = await readJsonBody(req);
      let teamId = Math.min(11, Math.max(0, Number(body.teamId) || 0));
      const laps = Math.min(78, Math.max(6, Number(body.laps) || 12));
      const venueKey = String(body.venueKey || 'bahrain').slice(0, 40);
      const integrityErrors = validateIntegrityPayload(body.integrity);
      if (integrityErrors.length > 0) {
        await logAntiCheat('QUICK_MATCH', user.uid, 'REJECTED', integrityErrors);
        return sendJson(res, 403, { error: 'Anti-cheat check failed', reasons: integrityErrors });
      }
      const prof = await getOrCreateProfile(user.uid, { displayName: user.name });
      user.name = prof.displayName;
      const open = await fsQueryOpenLobbies();
      const candidate = open.find((l) => l.hostUid !== user.uid && !l.rivalUid);
      if (candidate) {
        if (teamId === candidate.hostTeamId) teamId = (teamId + 1) % 12;
        const next = {
          ...candidate,
          status: 'LOBBY_READY',
          rivalUid: user.uid,
          rivalName: user.name,
          rivalTeamId: teamId,
          rivalReady: false,
          memberIds: [candidate.hostUid, user.uid],
          aiTeamIds: GRID_TEAMS.map((t) => t.id).filter((id) => id !== candidate.hostTeamId && id !== teamId),
          updatedAtMs: Date.now(),
        };
        await fsSet(`leagues/${candidate.code}`, next);
        return sendJson(res, 200, { league: next, matched: true, assignedTeamId: teamId });
      }
      const fresh = makeLeagueDoc(user, teamId, laps, venueKey, true);
      await fsSet(`leagues/${fresh.code}`, fresh);
      return sendJson(res, 201, { league: fresh, matched: false, assignedTeamId: teamId });
    }

    if (req.method === 'POST' && p === '/api/leagues') {
      const body = await readJsonBody(req);
      const teamId = Number(body.teamId);
      const laps = Math.min(78, Math.max(6, Number(body.laps) || 12));
      const venueKey = String(body.venueKey || 'bahrain').slice(0, 40);
      const isPublic = body.isPublic !== false;
      if (!Number.isInteger(teamId) || teamId < 0 || teamId >= 12) {
        return sendJson(res, 400, { error: 'teamId must be 0..11' });
      }
      const integrityErrors = validateIntegrityPayload(body.integrity);
      if (integrityErrors.length > 0) {
        await logAntiCheat('CREATE', user.uid, 'REJECTED', integrityErrors);
        return sendJson(res, 403, { error: 'Anti-cheat check failed', reasons: integrityErrors });
      }
      const prof = await getOrCreateProfile(user.uid, { displayName: user.name });
      user.name = prof.displayName;
      const leagueDoc = makeLeagueDoc(user, teamId, laps, venueKey, isPublic);
      await fsSet(`leagues/${leagueDoc.code}`, leagueDoc);
      return sendJson(res, 201, { league: leagueDoc });
    }

    const matchJoin = p.match(/^\/api\/leagues\/([A-Z0-9-]+)\/join$/i);
    if (req.method === 'POST' && matchJoin) {
      const code = matchJoin[1].toUpperCase();
      const body = await readJsonBody(req);
      let teamId = Number(body.teamId);
      if (!Number.isInteger(teamId) || teamId < 0 || teamId >= 12) {
        return sendJson(res, 400, { error: 'teamId must be 0..11' });
      }
      const integrityErrors = validateIntegrityPayload(body.integrity);
      if (integrityErrors.length > 0) {
        await logAntiCheat(code, user.uid, 'REJECTED', integrityErrors);
        return sendJson(res, 403, { error: 'Anti-cheat check failed', reasons: integrityErrors });
      }
      const data = await fsGet(`leagues/${code}`);
      if (!data) return sendJson(res, 404, { error: 'League code not found' });
      if (data.hostUid === user.uid) return sendJson(res, 200, { league: data });
      if (data.rivalUid && data.rivalUid !== user.uid) return sendJson(res, 409, { error: 'League already has 2 human teams' });
      if (teamId === data.hostTeamId) teamId = (teamId + 1) % 12;
      const prof = await getOrCreateProfile(user.uid, { displayName: user.name });
      user.name = prof.displayName;
      const next = {
        ...data,
        status: 'LOBBY_READY',
        rivalUid: user.uid,
        rivalName: user.name,
        rivalTeamId: teamId,
        rivalReady: false,
        memberIds: [data.hostUid, user.uid],
        aiTeamIds: GRID_TEAMS.map((t) => t.id).filter((id) => id !== data.hostTeamId && id !== teamId),
        updatedAtMs: Date.now(),
      };
      await fsSet(`leagues/${code}`, next);
      return sendJson(res, 200, { league: next, assignedTeamId: teamId });
    }

    const matchReady = p.match(/^\/api\/leagues\/([A-Z0-9-]+)\/ready$/i);
    if (req.method === 'POST' && matchReady) {
      const code = matchReady[1].toUpperCase();
      const body = await readJsonBody(req);
      const integrityErrors = validateIntegrityPayload(body.integrity);
      if (integrityErrors.length > 0) {
        await logAntiCheat(code, user.uid, 'REJECTED', integrityErrors);
        return sendJson(res, 403, { error: 'Anti-cheat check failed', reasons: integrityErrors });
      }
      const data = await fsGet(`leagues/${code}`);
      if (!data) return sendJson(res, 404, { error: 'League not found' });
      if (!Array.isArray(data.memberIds) || !data.memberIds.includes(user.uid)) {
        return sendJson(res, 403, { error: 'Not a participant' });
      }
      const isHost = data.hostUid === user.uid;
      const next = { ...data, updatedAtMs: Date.now() };
      if (isHost) next.hostReady = true;
      else next.rivalReady = true;
      if (next.hostReady && next.rivalReady && next.rivalUid) {
        next.status = 'RACING';
        next.roundSeed = makeSeed();
        next.roundNonce = makeNonce();
        next.raceStartedAtMs = Date.now();
        next.submissions = {};
      }
      await fsSet(`leagues/${code}`, next);
      return sendJson(res, 200, { league: next });
    }

    const matchSubmit = p.match(/^\/api\/leagues\/([A-Z0-9-]+)\/submit-race$/i);
    if (req.method === 'POST' && matchSubmit) {
      const code = matchSubmit[1].toUpperCase();
      const body = await readJsonBody(req);
      const data = await fsGet(`leagues/${code}`);
      if (!data) return sendJson(res, 404, { error: 'League not found' });
      if (!Array.isArray(data.memberIds) || !data.memberIds.includes(user.uid)) {
        return sendJson(res, 403, { error: 'Not a participant' });
      }
      if (data.status !== 'RACING') {
        return sendJson(res, 409, { error: 'League is not in RACING state' });
      }
      const check = validateRaceSubmission(data, body);
      if (check.violations.length > 0) {
        await logAntiCheat(code, user.uid, 'VIOLATION', check.violations, { round: data.round });
        data.antiCheatFlags = (Number(data.antiCheatFlags) || 0) + 1;
        data.updatedAtMs = Date.now();
        await fsSet(`leagues/${code}`, data);
        return sendJson(res, 403, { error: 'Race submission rejected by server anti-cheat', violations: check.violations });
      }
      const submissions = { ...(data.submissions || {}) };
      submissions[user.uid] = {
        order: body.order,
        fastestLapSec: Number(body.fastestLapSec || 0),
        digest: check.expectedDigest,
        submittedAtMs: Date.now(),
      };
      const next = { ...data, submissions, updatedAtMs: Date.now() };
      let verificationStatus = 'WAITING_FOR_OPPONENT_RESULT';
      if (submissions[data.hostUid] && submissions[data.rivalUid]) {
        const hostOrder = submissions[data.hostUid].order;
        const rivalOrder = submissions[data.rivalUid].order;
        const exactMatch = hostOrder.every((id, idx) => id === rivalOrder[idx]);
        let finalOrder = hostOrder;
        if (!exactMatch) {
          const hostPos = new Map(hostOrder.map((id, idx) => [id, idx]));
          const rivalPos = new Map(rivalOrder.map((id, idx) => [id, idx]));
          finalOrder = Array.from({ length: 24 }, (_, id) => id).sort((a, b) => {
            const teamA = Math.floor(a / 2);
            const teamB = Math.floor(b / 2);
            const scoreA = teamA === data.hostTeamId ? hostPos.get(a) : teamA === data.rivalTeamId ? rivalPos.get(a) : (hostPos.get(a) + rivalPos.get(a)) / 2;
            const scoreB = teamB === data.hostTeamId ? hostPos.get(b) : teamB === data.rivalTeamId ? rivalPos.get(b) : (hostPos.get(b) + rivalPos.get(b)) / 2;
            if (scoreA !== scoreB) return scoreA - scoreB;
            return ((a * 31 + Number(data.roundSeed)) % 97) - ((b * 31 + Number(data.roundSeed)) % 97) || (a - b);
          });
        }
        verificationStatus = exactMatch ? 'VERIFIED_EXACT_AND_SCORED' : 'VERIFIED_CONSENSUS_AND_SCORED';
        const standings = Array.isArray(data.standings) && data.standings.length === 24 ? [...data.standings] : Array(24).fill(0);
        for (let pos = 0; pos < 10; pos++) standings[finalOrder[pos]] += F1_POINTS[pos];
        next.standings = standings;
        next.lastVerifiedOrder = finalOrder;
        next.round = (Number(data.round) || 1) + 1;
        next.status = 'LOBBY_READY';
        next.hostReady = false;
        next.rivalReady = false;
        next.roundSeed = makeSeed();
        next.roundNonce = makeNonce();
        next.raceStartedAtMs = 0;
        next.submissions = {};
        await Promise.all([
          awardProfileRaceStats(data.hostUid, Number(data.hostTeamId), finalOrder),
          awardProfileRaceStats(data.rivalUid, Number(data.rivalTeamId), finalOrder),
        ]);
      }
      await fsSet(`leagues/${code}`, next);
      return sendJson(res, 200, { league: next, verificationStatus });
    }

    const matchGet = p.match(/^\/api\/leagues\/([A-Z0-9-]+)$/i);
    if (req.method === 'GET' && matchGet) {
      const code = matchGet[1].toUpperCase();
      const data = await fsGet(`leagues/${code}`);
      if (!data) return sendJson(res, 404, { error: 'League not found' });
      if (!Array.isArray(data.memberIds) || !data.memberIds.includes(user.uid)) {
        return sendJson(res, 403, { error: 'Not a participant of this league' });
      }
      return sendJson(res, 200, { league: data });
    }

    return sendJson(res, 404, { error: 'Not found' });
  } catch (err) {
    console.error('Server error:', err);
    return sendJson(res, 500, { error: err.message || 'Internal server error' });
  }
});

const PORT = Number(process.env.PORT) || 8080;
server.listen(PORT, '0.0.0.0', () => {
  console.log(`Gridforge Online + Anti-Cheat API v2 listening on :${PORT} (project=${PROJECT_ID}, db=${DATABASE_ID})`);
});
