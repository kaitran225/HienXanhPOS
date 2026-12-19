#!/usr/bin/env node
import fs from 'node:fs';
import path from 'node:path';

const ROOT = process.cwd();
const MAX_LINES = 500;
const ROOTS = ['POS.Core', 'POS.Data', 'POS.Application', 'POS.Web', 'tests'];
const SKIP_DIRS = new Set(['bin', 'obj', 'node_modules']);
const EXTENSIONS = new Set(['.cs', '.cshtml', '.js', '.css', '.sql']);
const ALLOWLIST_PATH = path.join(ROOT, 'scripts', 'legacy-large-files.json');

function posixRelative(file) {
  return path.relative(ROOT, file).split(path.sep).join('/').toLowerCase();
}

function countLines(file) {
  let text = fs.readFileSync(file, 'utf8');
  if (text.charCodeAt(0) === 0xfeff) text = text.slice(1);
  text = text.replace(/\r\n/g, '\n').replace(/\r/g, '\n');
  if (text.length === 0) return 0;
  const lines = text.split('\n');
  if (lines.length > 0 && lines[lines.length - 1] === '') lines.pop();
  return lines.length;
}

function collect(dir, out) {
  if (!fs.existsSync(dir)) return;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      if (SKIP_DIRS.has(entry.name)) continue;
      if (posixRelative(full) === 'pos.web/wwwroot/tools') continue;
      collect(full, out);
    } else if (entry.isFile() && EXTENSIONS.has(path.extname(entry.name).toLowerCase())) {
      out.push(full);
    }
  }
}

const files = [];
for (const root of ROOTS) collect(path.join(ROOT, root), files);
files.sort((a, b) => posixRelative(a).localeCompare(posixRelative(b)));

let allowlist = {};
if (fs.existsSync(ALLOWLIST_PATH)) {
  allowlist = JSON.parse(fs.readFileSync(ALLOWLIST_PATH, 'utf8'));
}
const normalizedAllow = new Map(Object.entries(allowlist).map(([k, v]) => [k.toLowerCase(), v]));
const seen = new Set();
const violations = [];
let allowedCount = 0;

for (const file of files) {
  const rel = posixRelative(file);
  const lines = countLines(file);
  if (normalizedAllow.has(rel)) {
    seen.add(rel);
    const baseline = normalizedAllow.get(rel);
    if (lines > baseline) violations.push(`${rel}: ${lines} lines (exceeds allowlisted baseline ${baseline})`);
    else if (lines < baseline) {
      allowedCount++;
      console.log(`note: ${rel} shrank to ${lines} (baseline ${baseline}); lower baseline in scripts/legacy-large-files.json`);
    } else allowedCount++;
  } else if (lines > MAX_LINES) {
    violations.push(`${rel}: ${lines} lines (max ${MAX_LINES})`);
  }
}
for (const key of normalizedAllow.keys()) {
  if (!seen.has(key)) violations.push(`${key}: allowlisted file is missing; prune scripts/legacy-large-files.json`);
}

if (violations.length > 0) {
  console.error('File-size violations:');
  for (const v of violations) console.error(`  ${v}`);
  process.exit(1);
}
console.log(`File-size check passed (${files.length} files scanned, ${allowedCount} allowlisted legacy file(s), max ${MAX_LINES}).`);
