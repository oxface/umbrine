import { useMutation } from '@tanstack/react-query';
import { client, unwrap } from '@umbrine/api-client';
import type { FormatText, TextFormattingInput } from '@umbrine/assistant';

function useFormattingMutation(format: FormatText): FormatText {
  const request = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: ({ input, signal }: { input: TextFormattingInput; signal: AbortSignal }) =>
      format(input, signal),
  });
  return (input, signal) => request.mutateAsync({ input, signal });
}

export function useCandidateTextFormatting(organizationSlug: string, candidateSlug: string) {
  return useFormattingMutation((body, signal) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}/text-formatting',
        { params: { path: { organizationSlug, candidateSlug } }, body, signal },
      ),
    ),
  );
}

export function useConsiderationTextFormatting(
  organizationSlug: string,
  considerationSlug: string,
) {
  return useFormattingMutation((body, signal) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/text-formatting',
        { params: { path: { organizationSlug, considerationSlug } }, body, signal },
      ),
    ),
  );
}

export function useOpeningTextFormatting(organizationSlug: string, openingSlug: string) {
  return useFormattingMutation((body, signal) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/text-formatting',
        { params: { path: { organizationSlug, openingSlug } }, body, signal },
      ),
    ),
  );
}
