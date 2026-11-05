import { api } from './session.mjs';

// Invoked only after all portal markers confirm the disposable deterministic E2E profile.
export async function seedWorkspace(actors, origins) {
  const owner = actors.owner;
  const base = origins.organization;
  const organizations = await api(owner, base, '/api/organizations');
  const organization =
    organizations.find((item) => item.name === 'Browser review workspace') ??
    (await api(owner, base, '/api/organizations', 'POST', { name: 'Browser review workspace' }));
  const prefix = `/api/organizations/${organization.slug}`;
  const members = await api(owner, base, `${prefix}/members`);
  for (const role of ['maintainer', 'reader']) {
    const actor = actors[role];
    if (members.some((member) => member.userId === actor.session.user.id && member.isActive))
      continue;
    const invitation = await api(owner, base, `${prefix}/invitations`, 'POST', {
      email: `review-${role}@example.test`,
    });
    await api(
      actor,
      base,
      `/api/invitations/${encodeURIComponent(invitation.token)}/accept`,
      'POST',
    );
  }

  let grants = await api(owner, base, `${prefix}/business-grants`);
  for (const [name, permissions, assigned] of [
    ['Review maintainers', grants.permissions.map((item) => item.key), ['owner', 'maintainer']],
    [
      'Review readers',
      grants.permissions.filter((item) => item.key.endsWith('.view')).map((item) => item.key),
      ['reader'],
    ],
  ]) {
    let role =
      grants.roles.find((item) => item.name === name) ??
      (await api(owner, base, `${prefix}/business-roles`, 'POST', { name, permissions }));
    if (
      role.permissions.length !== permissions.length ||
      permissions.some((permission) => !role.permissions.includes(permission)) ||
      !role.isActive
    )
      role = await api(owner, base, `${prefix}/business-roles/${role.slug}`, 'PUT', {
        name,
        permissions,
        isActive: true,
        expectedVersion: role.version,
      });
    for (const key of assigned) {
      const userId = actors[key].session.user.id;
      const membership = grants.roleMemberships.find(
        (item) => item.roleId === role.id && item.userId === userId,
      );
      if (membership?.isAssigned) continue;
      await api(owner, base, `${prefix}/business-roles/${role.slug}/members/${userId}`, 'PUT', {
        isAssigned: true,
        expectedVersion: membership?.version ?? 0,
      });
    }
    grants = await api(owner, base, `${prefix}/business-grants`);
  }

  const peoplePath = `${prefix}/personnel/people`;
  const people = await api(owner, base, peoplePath);
  for (const [displayName, recorded] of [
    ['Review Alex Mentor', true],
    ['Review Morgan Engineer', true],
    ['Review Taylor Draft', false],
  ]) {
    if (people.some((person) => person.displayName === displayName)) continue;
    let person = await api(owner, base, peoplePath, 'POST', { displayName, contactEmail: null });
    if (recorded)
      person = await api(owner, base, `${peoplePath}/${person.slug}/apply`, 'POST', {
        expectedVersion: person.version,
      });
    if (displayName === 'Review Alex Mentor') {
      person = await api(owner, base, `${peoplePath}/${person.slug}/account`, 'PUT', {
        userId: actors.maintainer.session.user.id,
        expectedVersion: person.version,
      });
      await api(owner, base, `${peoplePath}/${person.slug}/responsible-hr`, 'PUT', {
        userId: owner.session.user.id,
        isAssigned: true,
        expectedVersion: person.version,
      });
    }
  }

  const criteriaPath = `${prefix}/hiring/criteria`;
  const criteria = await api(owner, base, `${criteriaPath}?search=Review&pageSize=100`);
  for (const [name, published] of [
    ['Review HTTP APIs', true],
    ['Review Observability draft', false],
  ]) {
    if (criteria.items.some((criterion) => criterion.name === name)) continue;
    const draft = await api(owner, base, criteriaPath, 'POST');
    const saved = await api(owner, base, `${criteriaPath}/${draft.slug}/draft`, 'PUT', {
      expectedVersion: draft.version,
      context: 'Review fixture: observable proficiency. Refine without changing the saved context.',
      content: {
        name,
        description: 'Assess observable engineering behavior.',
        levels: draft.draft.content.levels.map((level) => ({
          ...level,
          description: `Observable behavior at ${level.label} proficiency.`,
        })),
      },
    });
    if (published) {
      const first = await api(owner, base, `${criteriaPath}/${draft.slug}/publish`, 'POST', {
        expectedVersion: saved.version,
      });
      const next = await api(owner, base, `${criteriaPath}/${draft.slug}/revise`, 'POST', {
        expectedVersion: first.version,
      });
      const revised = await api(owner, base, `${criteriaPath}/${draft.slug}/draft`, 'PUT', {
        expectedVersion: next.version,
        context: next.draft.context,
        content: {
          ...next.draft.content,
          description: 'Assess observable engineering behavior in complex systems.',
        },
      });
      await api(owner, base, `${criteriaPath}/${draft.slug}/publish`, 'POST', {
        expectedVersion: revised.version,
      });
    }
  }
  return organization.slug;
}
