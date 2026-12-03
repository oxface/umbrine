import { chromium, expect, type FullConfig } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { arch, platform, release } from 'node:os';
import { join } from 'node:path';
import { transitionTimeout } from './timeouts';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  employeeOrigin,
  projectsOrigin,
  operatorOrigin,
  servedPortals,
} from './environment';

export async function recordBrowserEnvironment(config: FullConfig) {
  const project = config.projects[0]!;
  const { launchOptions, viewport, locale, timezoneId, colorScheme, userAgent, deviceScaleFactor } =
    project.use;
  const browser = await chromium.launch(launchOptions);
  const portals: Record<string, unknown>[] = [];
  const stages: { portal: string; phase: string; elapsedMs: number; passed: boolean }[] = [];
  const environment = {
    os: {
      platform: platform(),
      release: release(),
      arch: arch(),
      distribution: platform() === 'linux' ? await readFile('/etc/os-release', 'utf8') : undefined,
    },
    runner: { image: process.env.ImageOS, version: process.env.ImageVersion },
    revision: execFileSync('git', ['rev-parse', 'HEAD'], { encoding: 'utf8' }).trim(),
    workingTreeDirty:
      execFileSync('git', ['status', '--porcelain'], { encoding: 'utf8' }).trim().length > 0,
    node: process.version,
    packageManager: process.env.npm_config_user_agent,
    playwright: config.version,
    chromium: browser.version(),
    selection: {
      ciPlan: process.env.UMBRINE_E2E_CI_PLAN,
      arguments: config.argv.slice(2),
      defaultTestTimeout: project.timeout,
      retries: project.retries,
      workers: config.workers,
      maxFailures: config.maxFailures,
      globalTimeout: config.globalTimeout,
    },
    portals,
    stages,
  };
  try {
    const context = await browser.newContext({
      viewport,
      locale,
      timezoneId,
      colorScheme,
      userAgent,
      deviceScaleFactor,
    });
    context.setDefaultNavigationTimeout(transitionTimeout);
    context.setDefaultTimeout(transitionTimeout);
    await context.tracing.start({ screenshots: true, snapshots: true });
    let completed = false;
    try {
      const page = await context.newPage();
      const cdp = await context.newCDPSession(page);
      await cdp.send('DOM.enable');
      await cdp.send('CSS.enable');
      for (const [portal, origin] of Object.entries({
        organization: organizationOrigin,
        personnel: personnelOrigin,
        hiring: hiringOrigin,
        growth: growthOrigin,
        employee: employeeOrigin,
        projects: projectsOrigin,
        operator: operatorOrigin,
      })) {
        if (!servedPortals.has(portal)) continue;
        console.log(`[e2e setup] Checking bundled fonts for ${portal}`);
        const started = performance.now();
        // The proof is actual font rendering, not the document's load event.
        await probe(portal, 'document response', () => page.goto(origin, { waitUntil: 'commit' }));
        await probe(portal, 'portal stylesheet', () =>
          expect(page.locator('body')).toHaveCSS('font-family', /Inter Variable/, {
            timeout: transitionTimeout,
          }),
        );
        const rendering = await probe(portal, 'bundled font rendering', () =>
          page.evaluate(async (timeout) => {
            const sample = 'Umbrine ÅßЇЄҐ · Selected: 0 min known · 0 unknown estimates';
            const font = '400 16px "Inter Variable"';
            const probe = document.createElement('span');
            probe.id = 'e2e-font-probe';
            probe.textContent = sample;
            document.body.append(probe);
            const faces = await new Promise<FontFace[]>((resolve, reject) => {
              const timer = setTimeout(
                () => reject(new Error('Bundled font rendering timed out')),
                timeout,
              );
              void document.fonts
                .load(font, sample)
                .then(resolve)
                .catch(reject)
                .finally(() => clearTimeout(timer));
            });
            return {
              fontFamily: getComputedStyle(probe).fontFamily,
              loadedFaces: faces.map((face) => ({ family: face.family, status: face.status })),
              language: navigator.language,
              timezone: Intl.DateTimeFormat().resolvedOptions().timeZone,
              viewport: { width: innerWidth, height: innerHeight, scale: devicePixelRatio },
              scrollbarWidth: innerWidth - document.documentElement.clientWidth,
              userAgent: navigator.userAgent,
            };
          }, transitionTimeout),
        );
        const { root } = await cdp.send('DOM.getDocument');
        const { nodeId } = await cdp.send('DOM.querySelector', {
          nodeId: root.nodeId,
          selector: '#e2e-font-probe',
        });
        const { fonts } = await cdp.send('CSS.getPlatformFontsForNode', { nodeId });
        const evidence = {
          portal,
          renderingMs: Math.round(performance.now() - started),
          ...rendering,
          fonts,
        };
        portals.push(evidence);
        expect(evidence.fontFamily, `${portal} must use bundled Inter`).toContain('Inter Variable');
        expect(evidence.loadedFaces.length, `${portal} must load bundled Inter`).toBeGreaterThan(0);
        expect(evidence.fonts.length, `${portal} must render the font probe`).toBeGreaterThan(0);
        expect(
          evidence.fonts.every((font) => font.isCustomFont),
          `${portal} must not fall back to system fonts`,
        ).toBe(true);
      }
      completed = true;
    } finally {
      if (completed) {
        await context.tracing.stop();
      } else {
        const path = join(project.outputDir, 'browser-environment-trace.zip');
        await mkdir(project.outputDir, { recursive: true })
          .then(() => context.tracing.stop({ path }))
          .catch(() => console.error('[e2e setup] Failed to write the font probe trace'));
      }
    }
  } finally {
    try {
      config.metadata.environment = environment;
      await mkdir(project.outputDir, { recursive: true });
      await writeFile(
        join(project.outputDir, 'environment.json'),
        JSON.stringify(environment, null, 2),
      );
      console.log(
        `Browser environment: Chromium ${environment.chromium}, Playwright ${config.version}; ${join(project.outputDir, 'environment.json')}`,
      );
    } finally {
      await browser.close();
    }
  }

  async function probe<T>(portal: string, phase: string, run: () => Promise<T>): Promise<T> {
    const started = performance.now();
    let passed = false;
    try {
      const result = await run();
      passed = true;
      return result;
    } catch (cause) {
      throw new Error(`[e2e setup] ${portal}: ${phase} failed`, { cause });
    } finally {
      stages.push({ portal, phase, elapsedMs: Math.round(performance.now() - started), passed });
    }
  }
}
