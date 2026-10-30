import type { QueryClient } from '@tanstack/react-query';
import { redirect } from '@tanstack/react-router';
import { ApiError } from '@umbrine/api-client';
import { sessionQueryOptions } from './customer-session';
import { staffSessionQueryOptions } from './staff-session';

export type SessionRouterContext = { queryClient: QueryClient };

async function requireSession<T>(load: () => Promise<T>, returnUrl: string, preload: boolean) {
  try {
    return { session: await load() };
  } catch (error) {
    // Speculative route loading must never navigate the browser to the identity provider.
    if (!preload && error instanceof ApiError && error.status === 401) {
      throw redirect({
        href: `/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`,
        reloadDocument: true,
      });
    }

    throw error;
  }
}

export function requireCustomerSession(
  queryClient: QueryClient,
  returnUrl: string,
  preload = false,
) {
  return requireSession(() => queryClient.query(sessionQueryOptions()), returnUrl, preload);
}

export function requireStaffSession(queryClient: QueryClient, returnUrl: string, preload = false) {
  return requireSession(() => queryClient.query(staffSessionQueryOptions()), returnUrl, preload);
}
