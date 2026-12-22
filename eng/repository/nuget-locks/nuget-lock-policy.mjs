import assert from 'node:assert/strict';

// Reads NuGet lock files and central package versions as data. Nothing here evaluates MSBuild.

const idPattern = /^[A-Za-z0-9_]+(?:[.-][A-Za-z0-9_]+)*$/;
const frameworkPattern = /^[a-z][a-z0-9.]*(?:\/[a-z0-9.-]+)?$/;
const versionPattern =
  /^(\d{1,9})\.(\d{1,9})(?:\.(\d{1,9}))?(?:\.(\d{1,9}))?(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?$/;
// NuGet records the base64 SHA-512 of each package.
const contentHashPattern = /^[A-Za-z0-9+/]{86}==$/;
const entryKeys = {
  Project: { required: ['type'], optional: ['dependencies'] },
  Direct: {
    required: ['type', 'requested', 'resolved', 'contentHash'],
    optional: ['dependencies'],
  },
  CentralTransitive: {
    required: ['type', 'requested', 'resolved', 'contentHash'],
    optional: ['dependencies'],
  },
  Transitive: { required: ['type', 'resolved', 'contentHash'], optional: ['dependencies'] },
};

function packageId(value) {
  assert(
    typeof value === 'string' && value.length <= 100 && idPattern.test(value),
    `Invalid NuGet package id: ${JSON.stringify(value)?.slice(0, 120)}`,
  );
  return value.toLowerCase();
}

export function parseVersion(text) {
  const match = typeof text === 'string' && text.length <= 128 ? versionPattern.exec(text) : null;
  assert(match, `Invalid NuGet version: ${JSON.stringify(text)?.slice(0, 140)}`);
  return {
    numbers: match.slice(1, 5).map((part) => Number(part ?? 0)),
    release: match[5]?.split('.') ?? [],
  };
}

export function compareVersions(left, right) {
  for (let index = 0; index < 4; index++)
    if (left.numbers[index] !== right.numbers[index])
      return left.numbers[index] < right.numbers[index] ? -1 : 1;

  if (!left.release.length || !right.release.length)
    return right.release.length - left.release.length;

  for (let index = 0; index < Math.max(left.release.length, right.release.length); index++) {
    const [a, b] = [left.release[index], right.release[index]];
    if (a === undefined || b === undefined) return a === undefined ? -1 : 1;

    const [numericA, numericB] = [/^\d+$/.test(a), /^\d+$/.test(b)];
    if (numericA && numericB && Number(a) !== Number(b)) return Number(a) < Number(b) ? -1 : 1;
    if (numericA !== numericB) return numericA ? -1 : 1;
    const [labelA, labelB] = [a.toLowerCase(), b.toLowerCase()];
    if (labelA !== labelB) return labelA < labelB ? -1 : 1;
  }
  return 0;
}

/** Parses the version-range forms NuGet writes to lock files and accepts in central versions. */
export function parseRange(text) {
  assert(typeof text === 'string' && text.length <= 300, 'Invalid NuGet version range');
  const value = text.trim();
  if (!/^[[(]/.test(value))
    return { min: parseVersion(value), minInclusive: true, max: null, maxInclusive: false };

  const match = /^([[(])\s*([^,\])]*?)\s*(?:,\s*([^\])]*?)\s*)?([\])])$/.exec(value);
  assert(match, `Invalid NuGet version range: ${JSON.stringify(value).slice(0, 320)}`);
  const [, open, lower, upper, close] = match;
  if (upper === undefined) {
    assert(open === '[' && close === ']' && lower, `Invalid exact NuGet range: ${value}`);
    const version = parseVersion(lower);
    return { min: version, minInclusive: true, max: version, maxInclusive: true };
  }

  const range = {
    min: lower ? parseVersion(lower) : null,
    minInclusive: open === '[',
    max: upper ? parseVersion(upper) : null,
    maxInclusive: close === ']',
  };
  assert(range.min || range.max, `Unbounded NuGet range: ${value}`);
  return range;
}

export function sameRange(left, right) {
  const same = (a, b) => (a && b ? compareVersions(a, b) === 0 : a === b);
  return (
    same(left.min, right.min) &&
    same(left.max, right.max) &&
    (!left.min || left.minInclusive === right.minInclusive) &&
    (!left.max || left.maxInclusive === right.maxInclusive)
  );
}

/** Validates the complete lock schema: known keys only, NuGet ids, versions, ranges and hashes. */
export function parseLock(content) {
  assert.equal(typeof content, 'string');
  const lock = JSON.parse(content);
  assert(lock && typeof lock === 'object' && !Array.isArray(lock), 'Invalid NuGet lock');
  assert.deepEqual(Object.keys(lock).sort(), ['dependencies', 'version'], 'Unknown lock fields');
  assert(Number.isInteger(lock.version) && lock.version >= 1 && lock.version <= 3);
  assert(isObject(lock.dependencies), 'Invalid NuGet dependency graph');

  for (const [framework, graph] of Object.entries(lock.dependencies)) {
    assert(frameworkPattern.test(framework), `Invalid target framework: ${framework.slice(0, 80)}`);
    assert(isObject(graph), 'Invalid NuGet dependency graph');
    const seen = new Set();
    for (const [id, entry] of Object.entries(graph)) {
      const key = packageId(id);
      assert(!seen.has(key), `Duplicate lock entry ${id}`);
      seen.add(key);
      assert(
        isObject(entry) && typeof entry.type === 'string' && Object.hasOwn(entryKeys, entry.type),
        `Invalid lock entry ${id}`,
      );
      const { required, optional } = entryKeys[entry.type];
      for (const name of required) assert(Object.hasOwn(entry, name), `${id} lacks ${name}`);
      for (const name of Object.keys(entry))
        assert(required.includes(name) || optional.includes(name), `${id} has unknown ${name}`);

      if (entry.requested !== undefined) parseRange(entry.requested);
      if (entry.resolved !== undefined) parseVersion(entry.resolved);
      if (entry.contentHash !== undefined)
        assert(
          typeof entry.contentHash === 'string' && contentHashPattern.test(entry.contentHash),
          `${id} has an invalid content hash`,
        );
      if (entry.dependencies !== undefined) {
        assert(isObject(entry.dependencies), `${id} has invalid dependencies`);
        const requested = new Set();
        for (const [dependency, range] of Object.entries(entry.dependencies)) {
          const dependencyKey = packageId(dependency);
          assert(!requested.has(dependencyKey), `${id} requests ${dependency} twice`);
          requested.add(dependencyKey);
          parseRange(range);
        }
      }
    }
  }
  return lock;
}

/** Reads Directory.Packages.props without MSBuild, refusing every form it cannot interpret exactly. */
export function centralVersions(props) {
  assert.equal(typeof props, 'string');
  const text = props.replace(/<!--[\s\S]*?-->/g, '');
  assert(
    !/\bCondition\s*=|<Import\b/.test(text),
    'Directory.Packages.props uses a form the lock repair cannot verify',
  );
  const properties = new Map();
  for (const [, group] of text.matchAll(/<PropertyGroup\b[^>]*>([\s\S]*?)<\/PropertyGroup>/g))
    for (const [, name, value] of group.matchAll(/<([A-Za-z_][\w.-]*)>([^<]*)<\/\1>/g))
      properties.set(name, value.trim());

  const versions = new Map();
  for (const [, attributes] of text.matchAll(/<PackageVersion\b([^>]*?)\/>/g)) {
    const values = Object.fromEntries(
      [...attributes.matchAll(/([A-Za-z]+)\s*=\s*"([^"]*)"/g)].map(([, name, value]) => [
        name,
        value,
      ]),
    );
    assert.deepEqual(Object.keys(values).sort(), ['Include', 'Version'], 'Unknown PackageVersion');
    const version = values.Version.replace(/\$\(([A-Za-z_][\w.-]*)\)/g, (_, name) => {
      assert(properties.has(name), `Undefined central version property ${name}`);
      return properties.get(name);
    });
    const id = packageId(values.Include);
    assert(!versions.has(id), `Duplicate central version for ${values.Include}`);
    versions.set(id, parseRange(version));
  }
  assert.equal(
    versions.size,
    [...text.matchAll(/<PackageVersion\b/g)].length,
    'Unreadable PackageVersion',
  );
  return versions;
}

/**
 * Requires every centrally managed package in a lock to carry and resolve its central version.
 * With transitive pinning, NuGet records each such package as Direct or CentralTransitive and
 * resolves the lowest version its central range allows.
 */
export function verifyCentralPins(lock, central) {
  for (const [framework, graph] of Object.entries(lock.dependencies))
    for (const [id, entry] of Object.entries(graph)) {
      const pin = central.get(id.toLowerCase());
      if (entry.type === 'Project') {
        for (const [dependency, range] of Object.entries(entry.dependencies ?? {})) {
          const dependencyPin = central.get(dependency.toLowerCase());
          assert(
            !dependencyPin || sameRange(parseRange(range), dependencyPin),
            `${framework} ${id} requests ${dependency} outside its central version`,
          );
        }
        continue;
      }

      if (entry.type === 'Transitive') {
        assert(!pin, `${framework} ${id} is centrally managed but not pinned`);
        continue;
      }

      assert(pin, `${framework} ${id} has no central version`);
      assert(
        sameRange(parseRange(entry.requested), pin),
        `${framework} ${id} requests a version other than its central version`,
      );
      assert(
        pin.min && pin.minInclusive && compareVersions(parseVersion(entry.resolved), pin.min) === 0,
        `${framework} ${id} resolves ${entry.resolved} instead of its central version`,
      );
    }
}

function satisfies(version, { min, minInclusive, max, maxInclusive }) {
  const [low, high] = [min && compareVersions(version, min), max && compareVersions(version, max)];
  return (
    (!min || low > 0 || (low === 0 && minInclusive)) &&
    (!max || high < 0 || (high === 0 && maxInclusive))
  );
}

/**
 * Requires the versions NuGet would resolve for the recorded requests. Every request has an entry
 * that satisfies it. Following requests from the direct packages and projects, a package without a
 * central version counts as resolved only through a request whose lowest version it resolves, so
 * packages cannot justify a higher version by requesting themselves or each other.
 */
export function verifyRequests(lock) {
  for (const [framework, graph] of Object.entries(lock.dependencies)) {
    const packages = entries(graph);
    for (const [id, entry] of packages)
      for (const [dependency, range] of entries(entry.dependencies)) {
        const target = packages.get(dependency);
        assert(target, `${framework} ${id} requests ${dependency}, which has no entry`);
        assert(
          target.type === 'Project' || satisfies(parseVersion(target.resolved), parseRange(range)),
          `${framework} ${dependency} resolves ${target.resolved} outside a requested range`,
        );
      }

    const resolved = new Set();
    const pending = [...packages.keys()].filter((id) =>
      ['Direct', 'Project'].includes(packages.get(id).type),
    );
    while (pending.length) {
      const id = pending.pop();
      if (resolved.has(id)) continue;

      resolved.add(id);
      for (const [dependency, range] of entries(packages.get(id).dependencies)) {
        const target = packages.get(dependency);
        if (target.type !== 'Transitive' || isLowest(target.resolved, range))
          pending.push(dependency);
      }
    }
    for (const [id, entry] of packages)
      assert(
        resolved.has(id),
        `${framework} ${id} resolves ${entry.resolved}, which no resolved package requests`,
      );
  }
}

function isLowest(resolved, range) {
  const { min, minInclusive } = parseRange(range);
  return min !== null && minInclusive && compareVersions(parseVersion(resolved), min) === 0;
}

function packageKey(id, resolved) {
  const { numbers, release } = parseVersion(resolved);
  return `${id.toLowerCase()}@${numbers.join('.')}${release.length ? `-${release.join('.').toLowerCase()}` : ''}`;
}

function hashes(locks) {
  const known = new Map();
  for (const lock of locks)
    for (const graph of Object.values(lock.dependencies))
      for (const [id, entry] of Object.entries(graph))
        if (entry.contentHash) {
          const key = packageKey(id, entry.resolved);
          assert(
            (known.get(key) ?? entry.contentHash) === entry.contentHash,
            `${id} ${entry.resolved} has conflicting content hashes`,
          );
          known.set(key, entry.contentHash);
        }
  return known;
}

function changedCentralPackages(base, head) {
  const changed = new Set();
  for (const id of new Set([...base.keys(), ...head.keys()]))
    if (!base.has(id) || !head.has(id) || !sameRange(base.get(id), head.get(id))) changed.add(id);
  return changed;
}

// Pruning may omit edges in some projects, so a recorded version's edges are the union of records.
function recordedDependencies(locks) {
  const recorded = new Map();
  for (const lock of locks)
    for (const [framework, graph] of Object.entries(lock.dependencies))
      for (const [id, entry] of Object.entries(graph)) {
        if (entry.type === 'Project') continue;

        const key = `${framework} ${packageKey(id, entry.resolved)}`;
        const edges = recorded.get(key) ?? new Map();
        for (const [dependency, range] of Object.entries(entry.dependencies ?? {}))
          edges.set(dependency, range);
        recorded.set(key, edges);
      }
  return recorded;
}

function reachable(roots, graph) {
  const found = new Set();
  const pending = [...roots];
  while (pending.length) {
    const id = pending.pop();
    if (found.has(id)) continue;

    found.add(id);
    const entry = graph.get(id);
    if (entry && entry.type !== 'Project') pending.push(...entries(entry.dependencies).keys());
  }
  return found;
}

function entries(graph) {
  return new Map(Object.entries(graph ?? {}).map(([id, entry]) => [id.toLowerCase(), entry]));
}

function spellings(graph) {
  return new Map(Object.keys(graph).map((id) => [id.toLowerCase(), id]));
}

/**
 * Binds a lock repair to the central-version change it repairs. The candidate comes from a restore
 * of PR-controlled code, so it gains no authority beyond the package versions that change brings in:
 * - a changed or added package must be reachable from a changed central package, and a removed
 *   package must have been reachable from one in the previous lock;
 * - a package version that a trusted lock records keeps its recorded content hash and declares
 *   exactly its recorded dependencies, apart from those the lock never contained because the
 *   framework provides them. Only versions new to the repository contribute new edges, as their
 *   own package metadata would;
 * - packages outside the changed central versions never move to a lower version, and every
 *   version is one the recorded requests resolve to;
 * - project entries may only change their requests for changed central packages;
 * - the lock version and the spelling of existing package ids stay as they are.
 */
export function verifyLockRepair({ files, headLocks, trustedLocks, baseProps, headProps }) {
  const central = centralVersions(headProps);
  const roots = changedCentralPackages(centralVersions(baseProps), central);
  const candidates = files.map(({ path, content }) => ({ path, lock: parseLock(content) }));
  const before = new Map(
    [...headLocks].map(([path, content]) => [path, content === null ? null : parseLock(content)]),
  );
  const trusted = [...[...before.values()].filter(Boolean), ...trustedLocks.map(parseLock)];
  hashes([...candidates.map(({ lock }) => lock), ...trusted]);
  const recorded = recordedDependencies(trusted);

  const unexplained = [];
  const undeclared = [];
  const downgraded = [];
  for (const { path, lock } of candidates) {
    verifyCentralPins(lock, central);
    const previous = before.get(path);
    assert(previous, `${path} does not exist at the PR head`);
    assert.equal(lock.version, previous.version, `${path} changes its lock version`);
    assert.deepEqual(
      Object.keys(lock.dependencies).sort(),
      Object.keys(previous.dependencies).sort(),
      `${path} changes its target frameworks`,
    );

    for (const framework of Object.keys(lock.dependencies)) {
      const next = entries(lock.dependencies[framework]);
      const old = entries(previous.dependencies[framework]);
      const [added, removed] = [reachable(roots, next), reachable(roots, old)];
      const spelling = spellings(previous.dependencies[framework]);
      for (const id of Object.keys(lock.dependencies[framework]))
        if ((spelling.get(id.toLowerCase()) ?? id) !== id)
          unexplained.push(`${path} ${framework} ${id}`);

      for (const id of new Set([...next.keys(), ...old.keys()])) {
        const [entry, earlier] = [next.get(id), old.get(id)];
        if (JSON.stringify(entry) === JSON.stringify(earlier)) continue;

        const where = `${path} ${framework} ${id}`;
        if (entry?.type === 'Project' || earlier?.type === 'Project') {
          const explained =
            entry?.type === earlier?.type &&
            projectChangeExplained(entry.dependencies, earlier.dependencies, (request) =>
              [roots, central].every((packages) => packages.has(request)),
            );
          if (!explained) unexplained.push(where);
          continue;
        }

        if (!(entry ? added : removed).has(id)) unexplained.push(where);
        if (entry && earlier && !central.has(id))
          if (compareVersions(parseVersion(entry.resolved), parseVersion(earlier.resolved)) < 0)
            downgraded.push(`${where} ${earlier.resolved} to ${entry.resolved}`);

        const edges = entry && recorded.get(`${framework} ${packageKey(id, entry.resolved)}`);
        const declared = new Map(Object.entries(entry?.dependencies ?? {}));
        if (
          edges &&
          ([...declared].some(([name, range]) => edges.get(name) !== range) ||
            [...edges.keys()].some(
              (name) =>
                !declared.has(name) && [next, old].some((graph) => graph.has(name.toLowerCase())),
            ))
        )
          undeclared.push(`${where} ${entry.resolved}`);
      }
    }
  }
  assert.deepEqual(
    unexplained,
    [],
    `Lock changes are not explained by central version changes: ${unexplained.join(', ')}`,
  );
  assert.deepEqual(
    undeclared,
    [],
    `Lock repair changes the dependencies of a recorded version: ${undeclared.join(', ')}`,
  );
  assert.deepEqual(downgraded, [], `Lock repair downgrades ${downgraded.join(', ')}`);
  for (const { lock } of candidates) verifyRequests(lock);
}

// A project entry lists its direct requests. Only requests for packages whose central version
// changed may move, and verifyCentralPins holds those to the new version.
function projectChangeExplained(after, before, mayChange) {
  const [next, old] = [entries(after), entries(before)];
  const [spelling, earlier] = [spellings(after ?? {}), spellings(before ?? {})];
  return [...new Set([...next.keys(), ...old.keys()])].every((id) => {
    if (next.has(id) && old.has(id) && spelling.get(id) !== earlier.get(id)) return false;
    return next.get(id) === old.get(id) || mayChange(id);
  });
}

function isObject(value) {
  return value !== null && typeof value === 'object' && !Array.isArray(value);
}
