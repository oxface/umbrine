import { createHelpArticles } from '@umbrine/ui/lib/help-document';

const sources = import.meta.glob<string>('./content/en/**/*.md', {
  query: '?raw',
  import: 'default',
  eager: true,
});
export const articles = createHelpArticles(
  Object.fromEntries(
    Object.entries(sources).map(([path, source]) => [
      path.slice('./content/en/'.length, -'.md'.length),
      source,
    ]),
  ),
);
