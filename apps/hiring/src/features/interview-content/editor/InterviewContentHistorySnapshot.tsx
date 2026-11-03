import { InterviewContentPreview } from '../InterviewContentPreview';
import type { ContentText } from '../api';
export function InterviewContentHistorySnapshot({ payload }: { payload: unknown }) {
  if (!payload || typeof payload !== 'object' || !('Revision' in payload)) return null;
  const revision = payload.Revision;
  if (!revision || typeof revision !== 'object' || !('Content' in revision)) return null;
  const content = revision.Content;
  if (!content || typeof content !== 'object' || !('Text' in content)) return null;
  const value = content.Text;
  if (!value || typeof value !== 'object') return null;
  const text = value as Record<string, unknown>;
  const keys = ['Name', 'Prompt', 'Concepts', 'PositiveSignals', 'RedFlags', 'FollowUps'];
  if (!keys.every((key) => typeof text[key] === 'string')) return null;
  const proposal: ContentText = {
    name: String(text.Name),
    prompt: String(text.Prompt),
    concepts: String(text.Concepts),
    positiveSignals: String(text.PositiveSignals),
    redFlags: String(text.RedFlags),
    followUps: String(text.FollowUps),
  };
  return <InterviewContentPreview content={proposal} />;
}
