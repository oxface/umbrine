import { createDataClient } from './data-client';
import { problemMessage } from './messages';
import type { paths } from './generated/operator';

export const operatorClient = createDataClient<paths>(
  { credentials: 'same-origin' },
  problemMessage,
);
