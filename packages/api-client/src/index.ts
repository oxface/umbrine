import createClient from 'openapi-fetch';
import { problemMessage } from './messages';
export { permissionLabel } from './messages';
import type { components, paths } from './generated/api';

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public code?: string,
  ) {
    super(message);
  }
}

export const client = createClient<paths>({ credentials: 'same-origin' });

export async function unwrap<T>(
  request: Promise<{
    data?: T;
    error?: components['schemas']['ProblemDetails'];
    response: Response;
  }>,
): Promise<T> {
  const { data, error, response } = await request;
  if (!response.ok) {
    const prefix = 'urn:umbrine:problem:';
    const code = error?.type?.startsWith(prefix) ? error.type.slice(prefix.length) : undefined;
    throw new ApiError(response.status, problemMessage(code), code);
  }
  // The generated endpoint response determines T, including undefined for a 204 response.
  return data!;
}

export const parameters = (organizationSlug: string) => ({ path: { organizationSlug } });
export const csrf = (token: string) => ({ 'X-CSRF-TOKEN': token });
