import createClient from 'openapi-fetch';
import type { paths } from './generated/operator';
export const operatorClient = createClient<paths>({ credentials: 'same-origin' });
