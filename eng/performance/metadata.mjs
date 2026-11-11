import { writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';

export async function writeRunMetadata(directory, metadata) {
  await writeFile(resolve(directory, 'metadata.json'), JSON.stringify(metadata, null, 2) + '\n');
}
