import { createHash } from 'node:crypto';
import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const lock = JSON.parse(readFileSync(join(root, 'eng/gloaming.json'), 'utf8'));
const bundle = join(root, lock.bundle);
const hash = (path) => createHash('sha256').update(readFileSync(path)).digest('hex');
if (hash(join(bundle, 'manifest.json')) !== lock.manifestSha256)
  throw new Error('The retained Gloaming manifest differs from eng/gloaming.json.');

const manifest = JSON.parse(readFileSync(join(bundle, 'manifest.json'), 'utf8'));
if (manifest.version !== lock.version || manifest.packages.length === 0)
  throw new Error('Unexpected Gloaming package delivery.');

const feed = join(bundle, 'feed');
const archives = readdirSync(feed).filter((file) => file.endsWith('.nupkg'));
for (const item of manifest.packages) {
  const filename = `${item.id}.${lock.version}.nupkg`;
  if (item.version !== lock.version || hash(join(feed, filename)) !== item.sha256)
    throw new Error(`The retained archive differs from the manifest: ${filename}`);
}
if (archives.length !== manifest.packages.length)
  throw new Error('Unexpected files in the retained Gloaming feed.');

console.log(`Verified ${archives.length} immutable Gloaming packages: ${lock.version}`);
