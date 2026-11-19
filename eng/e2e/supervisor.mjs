import { spawn } from 'node:child_process';
import { appendFileSync } from 'node:fs';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';

const endpoints = [
  'IDENTITY',
  'ORGANIZATION',
  'PERSONNEL',
  'MAIL',
  'HIRING',
  'OPERATOR',
  'GROWTH',
  'HELP',
];

function start({ command, args }, cwd, env) {
  const process = spawn(command, args, {
    cwd,
    env,
    detached: true,
    stdio: ['ignore', 'inherit', 'inherit'],
  });
  const done = new Promise((resolve) => {
    process.once('error', (error) => resolve({ error }));
    process.once('exit', (code, signal) => resolve({ code, signal }));
  });
  return { pid: process.pid, done };
}

function describe(result) {
  return result.error?.message ?? result.signal ?? `exit ${result.code}`;
}

async function bounded(work, milliseconds, name, signal) {
  const timer = new AbortController();
  try {
    return await Promise.race([
      work,
      delay(milliseconds, null, { signal: timer.signal, ref: false }).then(() => {
        throw new Error(`${name} exceeded ${milliseconds / 1000}s`);
      }),
      ...(signal
        ? [
            delay(2 ** 31 - 1, null, {
              signal: AbortSignal.any([signal, timer.signal]),
              ref: false,
            }),
          ]
        : []),
    ]);
  } finally {
    timer.abort();
  }
}

function signalOwnedGroup(child, signal) {
  if (!child?.pid) return;
  try {
    process.kill(-child.pid, signal);
  } catch (error) {
    if (error.code !== 'ESRCH') throw error;
  }
}

async function readOrigins(file, signal) {
  while (!signal.aborted) {
    const contents = await readFile(file, 'utf8').catch((error) => {
      if (error.code !== 'ENOENT') throw error;
    });
    if (contents) {
      const values = JSON.parse(contents);
      return Object.fromEntries(
        endpoints.map((key) => {
          const name = `UMBRINE_E2E_${key}_ORIGIN`;
          const url = new URL(values[name]);
          if (
            !['http:', 'https:'].includes(url.protocol) ||
            !['127.0.0.1', 'localhost'].includes(url.hostname) ||
            url.username ||
            url.password ||
            url.href !== url.origin + '/'
          )
            throw new Error(`Invalid disposable endpoint: ${name}`);
          return [name, url.origin];
        }),
      );
    }
    await delay(100, null, { signal });
  }
  signal.throwIfAborted();
}

/** Each stage has its own deadline. Restarting or selecting a different runtime is a caller decision. */
export async function runBrowserBatch({
  cwd,
  artifacts,
  runtime,
  browser,
  signal,
  startupMs,
  browserMs,
  shutdownMs,
}) {
  await mkdir(artifacts, { recursive: true });
  const timeline = join(artifacts, 'phases.jsonl');
  await writeFile(timeline, '');
  const state = await mkdtemp(join(tmpdir(), 'umbrine-e2e-'));
  const originsFile = join(state, 'origins.json');
  const stopFile = join(state, 'stop');
  const record = (phase, detail) => {
    appendFileSync(
      timeline,
      JSON.stringify({ phase, detail, timestamp: new Date().toISOString() }) + '\n',
    );
    process.stdout.write(`[e2e] ${phase}${detail ? ` — ${detail}` : ''}\n`);
  };

  let host;
  let runner;
  let phase = 'startup';
  let failure;
  const startup = new AbortController();
  try {
    signal.throwIfAborted();
    record(phase);
    host = start(runtime, cwd, { ...process.env, UmbrineBrowserRunner__EndpointFile: originsFile });
    const hostExited = host.done.then((result) => {
      throw new Error(`Disposable runtime exited early: ${describe(result)}`);
    });
    const origins = await bounded(
      Promise.race([readOrigins(originsFile, startup.signal), hostExited]),
      startupMs,
      phase,
      signal,
    );
    phase = 'playwright';
    record(phase);
    runner = start(browser, cwd, { ...process.env, ...origins });
    const result = await bounded(Promise.race([runner.done, hostExited]), browserMs, phase, signal);
    if (result.code !== 0) throw new Error(`Playwright ended with ${describe(result)}`);
  } catch (error) {
    failure = error;
    record('failed', `${phase}: ${error.message}`);
  } finally {
    startup.abort();
    record('cleanup');
    try {
      if (failure && runner) {
        // Give Playwright a short opportunity to flush partial reports on interruption.
        signalOwnedGroup(runner, 'SIGINT');
        await bounded(runner.done, 5000, 'Playwright cleanup').catch(() => {});
      }
      signalOwnedGroup(runner, 'SIGKILL');

      if (host) {
        await writeFile(stopFile, '');
        const result = await bounded(host.done, shutdownMs, 'Runtime cleanup');
        if (!failure && result.code !== 0) {
          failure = new Error(`Runtime cleanup ended with ${describe(result)}`);
          record('failed', `cleanup: ${failure.message}`);
        }
      }
    } catch (error) {
      record('failed', `cleanup: ${error.message}`);
      failure ??= error;
    } finally {
      signalOwnedGroup(host, 'SIGKILL');
      await rm(state, { recursive: true, force: true });
    }
  }

  if (failure) throw failure;
  record('passed');
}
