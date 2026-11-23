import { resolve } from 'node:path';

function origin(name: string): string {
  const value = process.env[name];
  if (!value)
    throw new Error(`Missing ${name}. Use pnpm test:e2e to run the disposable Aspire test stack.`);

  const endpoint = new URL(value);
  if (!['localhost', '127.0.0.1'].includes(endpoint.hostname))
    throw new Error(`${name} must use the local disposable test stack.`);

  return endpoint.origin;
}

export const organizationOrigin = origin('UMBRINE_E2E_ORGANIZATION_ORIGIN');
export const personnelOrigin = origin('UMBRINE_E2E_PERSONNEL_ORIGIN');
export const mailOrigin = origin('UMBRINE_E2E_MAIL_ORIGIN');

export const operatorOrigin = origin('UMBRINE_E2E_OPERATOR_ORIGIN');
export const hiringOrigin = origin('UMBRINE_E2E_HIRING_ORIGIN');

export const growthOrigin = origin('UMBRINE_E2E_GROWTH_ORIGIN');
export const employeeOrigin = origin('UMBRINE_E2E_EMPLOYEE_ORIGIN');
export const projectsOrigin = origin('UMBRINE_E2E_PROJECTS_ORIGIN');
export const helpOrigin = origin('UMBRINE_E2E_HELP_ORIGIN');

export function browserFixtureDirectory(prefix: string, stamp = Date.now()) {
  return resolve(
    process.env.UMBRINE_E2E_PRIVATE_DIR ?? '.artifacts/browser-review',
    `${prefix}-${stamp}`,
  );
}

export const servedPortals = new Set(
  (
    process.env.UMBRINE_E2E_PORTALS ??
    'organization,personnel,hiring,growth,employee,projects,help,operator'
  ).split(','),
);
