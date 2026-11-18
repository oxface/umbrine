import { createHash } from 'node:crypto';

export function fingerprint(environment, platform = process.platform, architecture = process.arch) {
  const variables = Object.keys(environment)
    .filter(
      (key) =>
        key.startsWith('VITE_') ||
        [
          'API_HTTPS',
          'NODE_ENV',
          'NODE_OPTIONS',
          'CI',
          'BROWSERSLIST_ENV',
          'TZ',
          'LANG',
          'LC_ALL',
          'SOURCE_DATE_EPOCH',
        ].includes(key),
    )
    .sort()
    .map((key) => [key, environment[key]]);
  return createHash('sha256')
    .update(JSON.stringify([platform, architecture, variables]))
    .digest('hex');
}

if (process.argv[1] === import.meta.filename) console.log(fingerprint(process.env));
