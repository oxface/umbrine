import { createContext, useContext, type ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type Session = components['schemas']['SessionResponse'];
const Account = createContext<Session | null>(null);

// Query state belongs to the consuming portal's QueryClient, never a package singleton.
export function useSession() {
  return useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['session'],
    queryFn: () => unwrap(client.GET('/api/session')),
    staleTime: 60_000,
  });
}

export function AccountProvider({ session, children }: { session: Session; children: ReactNode }) {
  return (
    <Account.Provider key={session.user.id} value={session}>
      {children}
    </Account.Provider>
  );
}

export function useAccount() {
  const account = useContext(Account);
  if (!account) throw new Error('Account context requires an authenticated application shell.');

  return account;
}
