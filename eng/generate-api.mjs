import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import openapiTS, { astToString, COMMENT_HEADER } from 'openapi-typescript';
import prettier from 'prettier';

for (const [document, filename] of [
  ['umbrine', 'api'],
  ['operator', 'operator'],
]) {
  const input = new URL(`../.artifacts/openapi/${document}.json`, import.meta.url);
  const output = new URL(`../packages/api-client/src/generated/${filename}.d.ts`, import.meta.url);
  const source = COMMENT_HEADER + astToString(await openapiTS(input));
  const formatted = await prettier.format(source, {
    ...(await prettier.resolveConfig(fileURLToPath(output))),
    filepath: fileURLToPath(output),
  });
  if (process.argv.includes('--check')) {
    if ((await readFile(output, 'utf8')) !== formatted)
      throw new Error('Generated API types changed. Run pnpm generate:api and review the result.');
    console.log('Generated API types match the backend contract.');
  } else {
    await mkdir(new URL('./', output), { recursive: true });
    await writeFile(output, formatted);
    console.log('Generated frontend API types from native .NET OpenAPI.');
  }
}
