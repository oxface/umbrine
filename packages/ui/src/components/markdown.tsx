import ReactMarkdown, { type Options } from 'react-markdown';
import remarkGfm from 'remark-gfm';
import { cn } from 'cn';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from './table';
import { isValidElement, type ReactNode } from 'react';
import { CodeBlock } from './code-block';

const allowedElements = [
  'p',
  'br',
  'strong',
  'em',
  'del',
  'a',
  'ul',
  'ol',
  'li',
  'blockquote',
  'pre',
  'code',
  'table',
  'thead',
  'tbody',
  'tr',
  'th',
  'td',
  'hr',
  'h1',
  'h2',
  'h3',
  'h4',
  'h5',
  'h6',
];

// Source text never becomes raw HTML; the library retains its safe URL transformation.
export function Markdown({
  children,
  className,
  remarkPlugins = [],
}: {
  children: string;
  className?: string;
  remarkPlugins?: NonNullable<Options['remarkPlugins']>;
}) {
  return (
    <div
      className={cn('markdown-content min-w-0 text-sm leading-relaxed wrap-break-word', className)}
    >
      <ReactMarkdown
        skipHtml
        allowedElements={allowedElements}
        remarkPlugins={[remarkGfm, ...remarkPlugins]}
        components={{
          pre: ({ children }) => {
            const child = isValidElement<{ className?: string; children?: ReactNode }>(children)
              ? children
              : null;
            return child && typeof child.props.children === 'string' ? (
              <CodeBlock
                code={child.props.children}
                language={/language-([^\s]+)/.exec(child.props.className ?? '')?.[1]}
              />
            ) : (
              <pre>{children}</pre>
            );
          },
          table: ({ children }) => <Table>{children}</Table>,
          thead: ({ children }) => <TableHeader>{children}</TableHeader>,
          tbody: ({ children }) => <TableBody>{children}</TableBody>,
          tr: ({ children }) => <TableRow>{children}</TableRow>,
          th: ({ children }) => <TableHead className="whitespace-normal">{children}</TableHead>,
          td: ({ children }) => <TableCell className="whitespace-normal">{children}</TableCell>,
        }}
      >
        {children}
      </ReactMarkdown>
    </div>
  );
}
