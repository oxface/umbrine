import type { InterviewReportEditor } from './useInterviewReportEditor';

export function selectedReportSources(editor: InterviewReportEditor) {
  const { notes } = editor.record;
  const selection = editor.values.sources;
  return [
    ...(selection.includeGeneralNotes && notes.generalNotes.trim()
      ? [{ key: 'general-notes', text: notes.generalNotes }]
      : []),
    ...notes.evidence
      .filter((note) => selection.evidenceIds.includes(note.id) && note.text.trim())
      .map((note) => ({ key: `note:${note.id}`, text: note.text })),
    ...(selection.transcriptText.trim()
      ? [{ key: 'transcript', text: selection.transcriptText }]
      : []),
  ];
}
