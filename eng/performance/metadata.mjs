import { rename, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';

export async function writeRunMetadata(directory, metadata) {
  const pending = resolve(directory, 'metadata.json.tmp');
  await writeFile(pending, JSON.stringify(metadata, null, 2) + '\n');
  await rename(pending, resolve(directory, 'metadata.json'));
}
