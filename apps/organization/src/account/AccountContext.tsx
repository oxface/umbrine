import { createContext, useContext } from 'react';
import type { Session } from '../api';

export const Account = createContext<Session | null>(null);

export function useAccount() {
  const account = useContext(Account);

  if (!account) throw new Error('Account context requires an authenticated application shell.');

  return account;
}
