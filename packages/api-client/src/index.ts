import createClient from 'openapi-fetch';
import type { components, paths } from './generated/api';

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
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
  if (!response.ok)
    throw new ApiError(
      response.status,
      error?.title ?? 'We could not complete this request. Please try again.',
    );
  // The generated endpoint response determines T, including undefined for a 204 response.
  return data!;
}

export const parameters = (organizationSlug: string) => ({ path: { organizationSlug } });
export const csrf = (token: string) => ({ 'X-CSRF-TOKEN': token });
