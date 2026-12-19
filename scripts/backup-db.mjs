#!/usr/bin/env node
import fs from 'node:fs';
import path from 'node:path';
import { DatabaseSync } from 'node:sqlite';

function args() {
  const out = { db: 'data/hienxanh.db', outDir: 'backups' };
  const argv = process.argv.slice(2);
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--db' && argv[i + 1]) out.db = argv[++i];
    else if (argv[i] === '--out-dir' && argv[i + 1]) out.outDir = argv[++i];
  }
  return out;
}

const { db, outDir } = args();
if (!fs.existsSync(db)) {
  console.error(`Database not found: ${db}`);
  process.exit(1);
}
fs.mkdirSync(outDir, { recursive: true, mode: 0o700 });
const stamp = new Date().toISOString().replace(/[-:T]/g, '').slice(0, 15);
const target = path.join(outDir, `hienxanh-${stamp}.db`);
if (fs.existsSync(target)) {
  console.error(`Backup target already exists: ${target}`);
  process.exit(1);
}
const source = new DatabaseSync(db);
try {
  source.exec('PRAGMA wal_checkpoint(TRUNCATE);');
  const escaped = target.replace(/'/g, "''");
  source.exec(`VACUUM INTO '${escaped}';`);
} finally {
  source.close();
}
try { fs.chmodSync(target, 0o600); } catch { /* best effort on Windows */ }
console.log(target);
