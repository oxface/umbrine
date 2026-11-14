import { unified } from 'unified';
import remarkParse from 'remark-parse';
import remarkGfm from 'remark-gfm';
import { toString } from 'mdast-util-to-string';
import { visit } from 'unist-util-visit';
import type { Root } from 'mdast';

export type HelpHeading = { id: string; text: string; depth: number };
export type HelpArticle = {
  id: string;
  title: string;
  description: string;
  source: string;
  headings: HelpHeading[];
};

function assignHeadings(tree: Root) {
  const headings: HelpHeading[] = [];
  const used = new Set<string>();
  visit(tree, 'heading', (node) => {
    const last = node.children.at(-1);
    const explicit =
      last?.type === 'text' ? /\s*\{#([\p{L}\p{N}_-]+)\}\s*$/u.exec(last.value) : null;
    if (explicit && last?.type === 'text') last.value = last.value.slice(0, explicit.index);
    const text = toString(node);
    const base =
      explicit?.[1] ??
      (text
        .normalize('NFKD')
        .replace(/\p{M}/gu, '')
        .toLowerCase()
        .replace(/[^\p{L}\p{N}]+/gu, '-')
        .replace(/^-|-$/g, '') ||
        'section');
    let id = `help-${base}`;
    if (explicit && used.has(id)) throw new Error(`Duplicate help section: ${explicit[1]}`);
    for (let suffix = 2; used.has(id); suffix++) id = `help-${base}-${suffix}`;
    used.add(id);
    node.data = { ...node.data, hProperties: { id } };
    headings.push({ id, text, depth: node.depth });
  });
  return headings;
}

/** Help-only heading IDs; explicit {#section} markers survive wording changes. */
export function remarkHelpDocument() {
  return (tree: Root) => {
    assignHeadings(tree);
    const title = tree.children.findIndex((node) => node.type === 'heading' && node.depth === 1);
    if (title !== -1) tree.children.splice(title, 1);
  };
}

export function createHelpArticles(sources: Record<string, string>): HelpArticle[] {
  return Object.entries(sources)
    .map(([id, source]) => {
      const tree = unified().use(remarkParse).use(remarkGfm).parse(source);
      const headings = assignHeadings(tree);
      const description = tree.children.find((node) => node.type === 'paragraph');
      return {
        id,
        title: headings.find((heading) => heading.depth === 1)?.text ?? id,
        description: description ? toString(description) : '',
        source,
        headings: headings.filter((heading) => heading.depth > 1),
      };
    })
    .sort((left, right) => left.title.localeCompare(right.title, 'en'));
}
