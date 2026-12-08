const http = require('node:http');
const mysql = require('mysql2/promise');

const MAX_NAME_LENGTH = 16;
const MAX_SCORE = 10_000_000;
const MAX_BODY_BYTES = 1024;
const MAX_WRITES_PER_MINUTE = 20;

const pool = mysql.createPool({
  host: process.env.DB_HOST,
  port: Number(process.env.DB_PORT || 3306),
  user: process.env.DB_USER,
  password: process.env.DB_PASSWORD,
  database: process.env.DB_NAME,
  ssl: { rejectUnauthorized: false },
  connectionLimit: 5,
});

let writes = new Map();
setInterval(() => { writes = new Map(); }, 60_000).unref();

class HttpError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

function normalizeName(name) {
  const trimmed = String(name ?? '').trim().slice(0, MAX_NAME_LENGTH);
  return trimmed || 'PLAYER';
}

async function readJson(req) {
  let body = '';
  for await (const chunk of req) {
    body += chunk;
    if (body.length > MAX_BODY_BYTES) throw new HttpError(413, 'Requête trop grande');
  }
  try {
    return JSON.parse(body) ?? {};
  } catch {
    throw new HttpError(400, 'JSON invalide');
  }
}

async function saveScore(req) {
  const ip = req.headers['x-real-ip'] || req.socket.remoteAddress;
  const count = (writes.get(ip) || 0) + 1;
  writes.set(ip, count);
  if (count > MAX_WRITES_PER_MINUTE) throw new HttpError(429, 'Trop de requêtes');

  const { name, score } = await readJson(req);
  if (!Number.isInteger(score) || score < 1 || score > MAX_SCORE) throw new HttpError(400, 'Score invalide');
  const player = normalizeName(name);

  const [previous] = await pool.execute('SELECT score FROM scores WHERE player_name = ?', [player]);
  const [result] = await pool.execute(
    `INSERT INTO scores (player_name, score) VALUES (?, ?)
     ON DUPLICATE KEY UPDATE id = LAST_INSERT_ID(id), score = GREATEST(score, VALUES(score))`,
    [player, score]);

  const previousBest = previous[0]?.score;
  return {
    id: result.insertId,
    bestScore: Math.max(score, previousBest ?? score),
    isNewBest: previousBest === undefined || score > previousBest,
  };
}

async function getTop(url) {
  const count = Math.min(Math.max(Math.trunc(Number(url.searchParams.get('count'))) || 10, 1), 100);
  const [rows] = await pool.query(
    'SELECT id, player_name AS playerName, score FROM scores ORDER BY score DESC, id ASC LIMIT ?', [count]);
  return rows;
}

async function getRank(id) {
  const [rows] = await pool.execute(
    `SELECT
       (SELECT COUNT(*) FROM scores s JOIN scores me ON me.id = ?
        WHERE s.score > me.score OR (s.score = me.score AND s.id < me.id)) + 1 AS position,
       (SELECT COUNT(*) FROM scores) AS total`,
    [id]);
  return { position: Number(rows[0].position), total: Number(rows[0].total) };
}

async function getBest() {
  const [rows] = await pool.query('SELECT COALESCE(MAX(score), 0) AS best FROM scores');
  return { best: Number(rows[0].best) };
}

function route(req) {
  const url = new URL(req.url, 'http://localhost');
  const rank = url.pathname.match(/^\/rank\/(\d{1,10})$/);

  if (req.method === 'POST' && url.pathname === '/scores') return saveScore(req);
  if (req.method === 'GET' && url.pathname === '/scores') return getTop(url);
  if (req.method === 'GET' && url.pathname === '/best') return getBest();
  if (req.method === 'GET' && rank) return getRank(Number(rank[1]));
  throw new HttpError(404, 'Introuvable');
}

http.createServer(async (req, res) => {
  let status = 200;
  let payload;
  try {
    payload = await route(req);
  } catch (error) {
    status = error instanceof HttpError ? error.status : 500;
    payload = { error: status === 500 ? 'Erreur interne' : error.message };
    if (status === 500) console.error(error.code || error.message);
  }
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' });
  res.end(JSON.stringify(payload));
}).listen(process.env.PORT || 3000);
