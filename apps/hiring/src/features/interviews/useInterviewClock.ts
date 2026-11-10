import { useRef } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { interviewsApi, type InterviewSession } from './api';
import type { InterviewFocus } from './interview-workspace';
import { interviewClockAction, shouldFollowInterviewTopic } from './interview-timing';

type ClockCommand = { action: 1 | 2 | 3; focus?: InterviewFocus; automatic?: boolean };

/** Serialize navigation and controls against the latest acknowledged shared version. */
export function useInterviewClock(
  organizationSlug: string,
  session: InterviewSession,
  onFinish: () => void,
  onResume: () => void,
) {
  const account = useAccount();
  const client = useQueryClient();
  const accepted = useRef(session);
  const queryKey = ['interview', account.user.id, organizationSlug, session.slug];
  const change = useMutation({
    scope: { id: JSON.stringify(queryKey) },
    meta: { errorDisplay: 'inline' },
    mutationFn: async (command: ClockCommand) => {
      const cached = client.getQueryData<InterviewSession>(queryKey) ?? session;
      const latest =
        BigInt(cached.version) >= BigInt(accepted.current.version) ? cached : accepted.current;
      if (
        command.automatic &&
        (!command.focus || !shouldFollowInterviewTopic(latest.timing, command.focus))
      )
        return null;
      return interviewsApi.changeClock(organizationSlug, session.slug, {
        expectedVersion: latest.version,
        action: command.action,
        sectionKey:
          command.action === interviewClockAction.start
            ? (command.focus?.sectionKey ?? null)
            : null,
        materialSlug:
          command.action === interviewClockAction.start
            ? (command.focus?.materialSlug ?? null)
            : null,
      });
    },
    onSuccess: async (result, command) => {
      if (!result) return;
      accepted.current = result;
      await client.cancelQueries({ queryKey });
      client.setQueryData(queryKey, result);
      await client.invalidateQueries({
        queryKey: ['interview-session-history', account.user.id, organizationSlug, session.slug],
      });
      if (command.action === interviewClockAction.finish) onFinish();
      else if (command.action === interviewClockAction.start && !command.automatic) onResume();
    },
    onError: async () => {
      await client.invalidateQueries({ queryKey });
    },
  });
  return {
    pending: change.isPending,
    error: change.error,
    followTopic: (focus: InterviewFocus) => {
      if (session.canManage)
        change.mutate({ action: interviewClockAction.start, focus, automatic: true });
    },
    start: (focus: InterviewFocus) => change.mutate({ action: interviewClockAction.start, focus }),
    pause: () => change.mutate({ action: interviewClockAction.pause }),
    finish: () => change.mutate({ action: interviewClockAction.finish }),
  };
}
