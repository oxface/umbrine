import type { components } from '@umbrine/api-client/schema';

type Exclusion = components['schemas']['InterviewContentExclusionEntry'];

export type ExclusionDisplay = { name: string; prompt: string; isHidden: boolean };

/**
 * Presents one of the author's exclusions. The server withholds the retained snapshot when it
 * links criteria the author can no longer view; the entry stays restorable with its reason.
 */
export function exclusionDisplay(
  exclusion: Pick<Exclusion, 'content'>,
  labels: { untitled: string; hidden: string },
): ExclusionDisplay {
  if (!exclusion.content) return { name: labels.hidden, prompt: '', isHidden: true };

  return {
    name: exclusion.content.text.name || labels.untitled,
    prompt: exclusion.content.text.prompt,
    isHidden: false,
  };
}
