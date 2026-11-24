import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, readFileSync } from 'node:fs';

const ownerLabel = 'io.umbrine.aspire.test-owner';
const dcpLabel = 'com.microsoft.developer.usvc-dev';
const processId = /^[1-9][0-9]{0,6}$/;
const bootId = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;
const containerId = /^[0-9a-f]{64}$/;

export function findAbandonedContainers(containers, machine, boot, isAlive) {
  const sessions = new Map();
  for (const container of containers) {
    const { id, owner, creator, started, persistent } = container;
    if (!containerId.test(id) || !processId.test(creator) || !started || persistent !== 'false')
      continue;

    const key = `${creator}/${started}`;
    const session = sessions.get(key) ?? { creator, members: [], owners: new Set() };
    session.members.push(id);
    if (owner) session.owners.add(owner);
    sessions.set(key, session);
  }

  const abandoned = [];
  for (const { creator, members, owners } of sessions.values()) {
    if (owners.size !== 1) continue;

    const [owner] = owners;
    const [ownerMachine, ownerBoot, pid, extra] = owner.split('/');
    if (
      ownerMachine !== machine ||
      !bootId.test(ownerBoot) ||
      !processId.test(pid) ||
      extra !== undefined
    )
      continue;

    if (ownerBoot === boot && (isAlive(Number(pid)) || isAlive(Number(creator)))) continue;

    abandoned.push(...members);
  }

  return abandoned;
}

function isAlive(pid) {
  try {
    process.kill(pid, 0);
    return true;
  } catch (error) {
    if (error.code === 'ESRCH') return false;
    if (error.code === 'EPERM') return true;
    throw error;
  }
}

function runPodman(args, allowMissing = false) {
  const result = spawnSync('podman', ['--remote=false', ...args], {
    encoding: 'utf8',
    timeout: 45_000,
  });
  if (allowMissing && result.error?.code === 'ENOENT') return '';
  if (result.error || result.status !== 0)
    throw new Error(
      `Podman ${args[0]} failed during Aspire cleanup: ${result.stderr?.trim() ?? ''}`,
      {
        cause: result.error,
      },
    );

  return result.stdout.trim();
}

const runtime = process.env.ASPIRE_CONTAINER_RUNTIME;
const usesPodman = runtime
  ? runtime === 'podman'
  : /^unix:\/\/.*\/podman\.sock$/.test(process.env.DOCKER_HOST ?? '');

if (
  import.meta.main &&
  process.platform === 'linux' &&
  usesPodman &&
  existsSync('/etc/machine-id') &&
  existsSync('/proc/sys/kernel/random/boot_id')
) {
  // Only inspect local Podman storage, where the Linux process IDs are meaningful.
  const machine = createHash('sha256')
    .update(readFileSync('/etc/machine-id', 'utf8').trim())
    .digest('hex');
  const boot = readFileSync('/proc/sys/kernel/random/boot_id', 'utf8').trim();
  const fields = [
    ownerLabel,
    `${dcpLabel}.creatorProcessId`,
    `${dcpLabel}.creatorProcessStartTime`,
    `${dcpLabel}.persistent`,
  ];
  const template = ['{{.ID}}', ...fields.map((label) => `{{index .Labels "${label}"}}`)].join('\t');
  const output = runPodman(['ps', '--all', '--no-trunc', '--format', template], true);
  const containers = output
    ? output.split('\n').map((line) => {
        const [id, owner, creator, started, persistent] = line.split('\t');
        return { id, owner, creator, started, persistent };
      })
    : [];
  const abandoned = findAbandonedContainers(containers, machine, boot, isAlive);
  if (abandoned.length > 0) {
    runPodman(['rm', '--ignore', '--force', '--volumes', ...abandoned]);
    console.log(
      `Removed ${abandoned.length} abandoned Umbrine Aspire containers and their anonymous volumes.`,
    );
  }
}
