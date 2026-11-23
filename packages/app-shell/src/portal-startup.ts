import { themeInitializationScript } from '@umbrine/ui/lib/theme';

// The destination document supplies feedback before the portal bundle or session has loaded.
const startupStyle = `
  html { scrollbar-gutter: stable; background: var(--background, light-dark(#f0f4fa, #0f172a)); }
  body { margin: 0; }
  #portal-startup {
    position: fixed;
    inset: 0;
    z-index: 1000;
    background: var(--background, light-dark(#f0f4fa, #0f172a));
    display: grid;
    place-content: center;
    justify-items: center;
    gap: 1rem;
    color: var(--foreground, light-dark(#182748, #e0ebfc));
    font: 500 0.875rem system-ui, sans-serif;
  }
  #root:has([data-portal-opening]) { visibility: hidden; }
  #root:not(:empty):not(:has([data-portal-opening])) + #portal-startup { display: none; }
  #portal-startup span {
    box-sizing: border-box;
    width: 1.5rem;
    height: 1.5rem;
    border: 2px solid light-dark(#bdcbe3, #45618c);
    border-top-color: currentColor;
    border-radius: 50%;
    animation: portal-startup-spin 0.8s linear infinite;
  }
  @keyframes portal-startup-spin { to { transform: rotate(1turn); } }
  @media (prefers-reduced-motion: reduce) { #portal-startup span { animation: none; } }
`;

export const portalStartup = {
  name: 'umbrine-portal-startup',
  transformIndexHtml(html: string) {
    return {
      html: html.replace(
        '<div id="root"></div>',
        '<div id="root"></div><div id="portal-startup" role="status"><span aria-hidden="true"></span>Opening your workspace…</div>',
      ),
      tags: [
        { tag: 'script', children: themeInitializationScript, injectTo: 'head-prepend' as const },
        { tag: 'style', children: startupStyle, injectTo: 'head' as const },
      ],
    };
  },
};
