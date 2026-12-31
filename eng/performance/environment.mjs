import assert from 'node:assert/strict';
import { readdir, readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { arch, release, cpus } from 'node:os';

export async function signIn(browser, base, identity, username) {
  const context = await browser.newContext();
  const page = await context.newPage();
  await page.goto(`${base}/auth/login`);
  await page.locator('#username').waitFor();
  assert.equal(new URL(page.url()).origin, identity);
  await page.locator('#username').fill(username);
  await page.locator('#password').fill('Disposable-local-browser-test-2026!');
  await page.locator('#kc-login').click();
  await page.waitForURL((url) => url.origin === base && url.pathname === '/', { timeout: 30_000 });
  const response = await context.request.get(`${base}/api/session`);
  assert(response.ok(), 'OIDC login must establish a real application session.');
  return { context, session: await response.json(), username };
}

export async function credentials(actor, base) {
  const cookies = (await actor.context.cookies(base)).filter((item) =>
    item.name.startsWith('__Host-umbrine'),
  );
  return {
    cookie: cookies.map((item) => `${item.name}=${item.value}`).join('; '),
    csrfToken: actor.session.csrfToken,
  };
}

export async function findServer(runId) {
  // Exact run ownership avoids sampling the developer API. Never log process environments.
  const matches = [];
  for (const name of await readdir('/proc')) {
    if (!/^\d+$/.test(name)) continue;
    try {
      const command = await readFile(`/proc/${name}/cmdline`, 'utf8');
      if (!command.split('\0').some((arg) => /\/Umbrine\.Server(?:\.dll)?$/.test(arg))) continue;
      const environment = await readFile(`/proc/${name}/environ`, 'utf8');
      if (!environment.split('\0').includes(`UMBRINE_PERFORMANCE_RUN_ID=${runId}`)) continue;
      assert(command.includes('/bin/Release/'), 'Performance API must run the Release build.');
      matches.push(Number(name));
    } catch (error) {
      if (!['ENOENT', 'EACCES', 'ESRCH'].includes(error.code)) throw error;
    }
  }
  assert.equal(matches.length, 1, 'Exactly one API process must belong to this performance run.');
  return matches[0];
}

export async function readCgroupLimits(directory) {
  const limits = {};
  for (const name of ['memory.max', 'memory.swap.max', 'pids.max', 'cpu.max']) {
    try {
      limits[name] = (await readFile(resolve(directory, name), 'utf8')).trim();
    } catch (error) {
      if (error.code !== 'ENOENT') throw error;
      limits[name] = null;
    }
  }

  return limits;
}

export async function describeServer(pid) {
  const [status, cgroup, memory, environment] = await Promise.all([
    readFile(`/proc/${pid}/status`, 'utf8'),
    readFile(`/proc/${pid}/cgroup`, 'utf8'),
    readFile('/proc/meminfo', 'utf8'),
    readFile(`/proc/${pid}/environ`, 'utf8'),
  ]);
  const group = cgroup
    .split('\n')
    .find((line) => line.startsWith('0::'))
    ?.slice(3);
  const limits = group ? await readCgroupLimits(resolve('/sys/fs/cgroup', group.slice(1))) : {};

  return {
    os: process.platform,
    kernel: release(),
    architecture: arch(),
    cpuModel: cpus()[0]?.model,
    machineMemoryKiB: Number(memory.match(/^MemTotal:\s+(\d+)/m)?.[1]),
    cpuAffinity: status.match(/^Cpus_allowed_list:\s+(.+)/m)?.[1],
    dotnetProcessorCount:
      environment
        .split('\0')
        .find((value) => value.startsWith('DOTNET_PROCESSOR_COUNT='))
        ?.split('=')[1] ?? 'runtime default',
    nativeCgroupLimits: limits,
    note: "Limits of the API process's own cgroup; null means the file was not found. A parent cgroup can be stricter. Infrastructure containers may use separate cgroups.",
  };
}
