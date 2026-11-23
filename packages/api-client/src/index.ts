import { createDataClient } from './data-client';
import { problemMessage } from './messages';
import type { paths } from './generated/api';

export const client = createDataClient<paths>({ credentials: 'same-origin' }, problemMessage);
export const parameters = (organizationSlug: string) => ({ path: { organizationSlug } });

export { ApiError } from './data-client';
export { permissionLabel } from './messages';
export { createCsrfMiddleware } from './csrf';
