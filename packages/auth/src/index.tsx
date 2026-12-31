import { createContext, useContext, type ReactNode } from 'react';
import type { components } from '@umbrine/api-client/schema';

export type Session = components['schemas']['SessionResponse'];
const Account = createContext<Session | null>(null);

export { useSession, sessionQueryOptions, configureCustomerSession } from './customer-session';
export { useSessionLifecycle } from './session-lifecycle';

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
