import { problemMessage } from '@umbrine/i18n';

export function describeError(error: unknown, locale?: string): string {
  if (error && typeof error === 'object' && 'status' in error) {
    const code = 'code' in error && typeof error.code === 'string' ? error.code : undefined;
    return problemMessage(code, locale);
  }
  return problemMessage(undefined, locale);
}
