import { chromium, expect, type FullConfig } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { arch, platform, release } from 'node:os';
import { join } from 'node:path';
import { organizationOrigin, personnelOrigin, hiringOrigin, operatorOrigin } from './environment';

export async function recordBrowserEnvironment(config: FullConfig) {
  const project = config.projects[0]!;
  const { launchOptions, viewport, locale, timezoneId, colorScheme, userAgent, deviceScaleFactor } =
    project.use;
  const browser = await chromium.launch(launchOptions);
  const portals: Record<string, unknown>[] = [];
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
  };
  try {
    const context = await browser.newContext({
      ignoreHTTPSErrors: true,
      viewport,
      locale,
      timezoneId,
      colorScheme,
      userAgent,
      deviceScaleFactor,
    });
    const page = await context.newPage();
    const cdp = await context.newCDPSession(page);
    await cdp.send('DOM.enable');
    await cdp.send('CSS.enable');
    for (const [portal, origin] of Object.entries({
      organization: organizationOrigin,
      personnel: personnelOrigin,
      hiring: hiringOrigin,
      operator: operatorOrigin,
    })) {
      await page.goto(origin);
      await expect(page.locator('body')).toHaveCSS('font-family', /Inter Variable/);
      const rendering = await page.evaluate(async () => {
        const sample = 'Umbrine ÅßЇЄҐ · Selected: 0 min known · 0 unknown estimates';
        const faces = await document.fonts.load('400 16px "Inter Variable"', sample);
        const probe = document.createElement('span');
        probe.id = 'e2e-font-probe';
        probe.textContent = sample;
        document.body.append(probe);
        await document.fonts.ready;
        return {
          fontFamily: getComputedStyle(probe).fontFamily,
          loadedFaces: faces.map((face) => ({ family: face.family, status: face.status })),
          language: navigator.language,
          timezone: Intl.DateTimeFormat().resolvedOptions().timeZone,
          viewport: { width: innerWidth, height: innerHeight, scale: devicePixelRatio },
          scrollbarWidth: innerWidth - document.documentElement.clientWidth,
          userAgent: navigator.userAgent,
        };
      });
      const { root } = await cdp.send('DOM.getDocument');
      const { nodeId } = await cdp.send('DOM.querySelector', {
        nodeId: root.nodeId,
        selector: '#e2e-font-probe',
      });
      const { fonts } = await cdp.send('CSS.getPlatformFontsForNode', { nodeId });
      const evidence = { portal, ...rendering, fonts };
      portals.push(evidence);
      expect(evidence.fontFamily, `${portal} must use bundled Inter`).toContain('Inter Variable');
      expect(evidence.loadedFaces.length, `${portal} must load bundled Inter`).toBeGreaterThan(0);
      expect(evidence.fonts.length, `${portal} must render the font probe`).toBeGreaterThan(0);
      expect(
        evidence.fonts.every((font) => font.isCustomFont),
        `${portal} must not fall back to system fonts`,
      ).toBe(true);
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
        `Browser environment: Chromium ${environment.chromium}, Playwright ${config.version}; test-results/environment.json`,
      );
    } finally {
      await browser.close();
    }
  }
}
