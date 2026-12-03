import { useSyncExternalStore } from 'react';
import { createInstance } from 'i18next';
import { initReactI18next } from 'react-i18next';
import common from './common.en';
import organization from './organization.en';
import personnel from './personnel.en';
import errors from './errors.en';
import hiring from './hiring.en';
import assistant from './assistant.en';
import operator from './operator.en';
import employee from './employee.en';
import leave from './leave.en';
import timeReporting from './time-reporting.en';
import handbook from './handbook.en';
import projects from './projects.en';
import growth from './growth.en';
import roadmap from './roadmap.en';
import assessmentHistory from './assessment-history.en';
import mentoring from './mentoring.en';
import objectiveReviews from './objective-reviews.en';
import objectiveAssistance from './objective-assistance.en';
import performanceReviews from './performance-reviews.en';
import experience from './experience.en';

export const english = {
  common,
  organization,
  personnel,
  hiring,
  employee,
  leave,
  timeReporting,
  handbook,
  projects,
  growth,
  roadmap,
  assessmentHistory,
  mentoring,
  objectiveReviews,
  objectiveAssistance,
  performanceReviews,
  experience,
  assistant,
  operator,
  errors,
};
export const resources = { en: english };

// Each portal has its own JS realm/instance. No cookies, server locale or user preference is implied.
export const i18n = createInstance();
void i18n.use(initReactI18next).init({
  resources,
  lng: 'en',
  fallbackLng: 'en',
  supportedLngs: ['en'],
  nonExplicitSupportedLngs: true,
  defaultNS: 'common',
  keySeparator: false,
  nsSeparator: false,
  initAsync: false,
  returnNull: false,
  interpolation: { escapeValue: false },
});

function updateDocumentLanguage() {
  if (typeof document !== 'undefined') {
    document.documentElement.lang = i18n.resolvedLanguage ?? 'en';
    document.documentElement.dir = i18n.dir();
  }
}
i18n.on('languageChanged', updateDocumentLanguage);
updateDocumentLanguage();

export { useTranslation, Trans, I18nextProvider } from 'react-i18next';
export type { TFunction } from 'i18next';

const subscribeLocale = (changed: () => void) => {
  i18n.on('languageChanged', changed);
  return () => {
    i18n.off('languageChanged', changed);
  };
};
const currentLocale = () => i18n.language;
export function useLocale() {
  return useSyncExternalStore(subscribeLocale, currentLocale, () => 'en');
}

export function formatNumber(value: number, locale = i18n.language) {
  return new Intl.NumberFormat(locale).format(value);
}

export function formatDateTime(
  value: string | Date,
  options?: Pick<Intl.DateTimeFormatOptions, 'timeZone'>,
  locale = i18n.language,
) {
  return new Intl.DateTimeFormat(locale, {
    dateStyle: 'medium',
    timeStyle: 'short',
    ...options,
  }).format(typeof value === 'string' ? new Date(value) : value);
}

export function problemMessage(code?: string, locale = i18n.language) {
  const translate = i18n.getFixedT(locale, 'errors');
  if (code && Object.hasOwn(errors, code)) {
    return translate(($) => $[code as keyof typeof errors]);
  }
  return translate(($) => $['request.failed']);
}

export function permissionLabel(key: string, locale = i18n.language) {
  const translate = i18n.getFixedT(locale, 'common');
  switch (key) {
    case 'handbook.pages.manage-drafts':
      return i18n.getFixedT(locale, 'handbook')(($) => $.manageDraftsPermission);
    case 'handbook.pages.publish':
      return i18n.getFixedT(locale, 'handbook')(($) => $.publishPermission);
    case 'hiring.candidates.view':
      return translate(($) => $['permission.hiring.candidates.view']);
    case 'hiring.candidates.maintain':
      return translate(($) => $['permission.hiring.candidates.maintain']);
    case 'hiring.considerations.decide':
      return translate(($) => $['permission.hiring.considerations.decide']);
    case 'hiring.considerations.view':
      return translate(($) => $['permission.hiring.considerations.view']);
    case 'hiring.considerations.maintain':
      return translate(($) => $['permission.hiring.considerations.maintain']);
    case 'hiring.considerations.view-all':
      return translate(($) => $['permission.hiring.considerations.view-all']);
    case 'hiring.interviewers.view':
      return translate(($) => $['permission.hiring.interviewers.view']);
    case 'hiring.interviewers.maintain':
      return translate(($) => $['permission.hiring.interviewers.maintain']);
    case 'hiring.openings.view':
      return translate(($) => $['permission.hiring.openings.view']);
    case 'hiring.openings.review':
      return translate(($) => $['permission.hiring.openings.review']);
    case 'hiring.openings.maintain':
      return translate(($) => $['permission.hiring.openings.maintain']);
    case 'hiring.opening-types.view':
      return translate(($) => $['permission.hiring.opening-types.view']);
    case 'hiring.opening-types.maintain':
      return translate(($) => $['permission.hiring.opening-types.maintain']);
    case 'hiring.interview-content.view':
      return translate(($) => $['permission.hiring.interview-content.view']);
    case 'hiring.interview-content.maintain':
      return translate(($) => $['permission.hiring.interview-content.maintain']);
    case 'hiring.interview-report-format.configure':
      return translate(($) => $['permission.hiring.interview-report-format.configure']);
    case 'growth.roadmap.manage-own':
      return translate(($) => $['permission.growth.roadmap.manage-own']);
    case 'growth.mentoring.coordinate':
      return translate(($) => $['permission.growth.mentoring.coordinate']);
    case 'growth.roadmap.view-assigned':
      return translate(($) => $['permission.growth.roadmap.view-assigned']);
    case 'growth.review.include-sources':
      return translate(($) => $['permission.growth.review.include-sources']);
    case 'personnel.probation.maintain-presets':
      return translate(($) => $['permission.personnel.probation.maintain-presets']);
    case 'organization.structure.manage':
      return translate(($) => $['permission.organization.structure.manage']);
    case 'organization.structure.assign-unit-leads':
      return translate(($) => $['permission.organization.structure.assign-unit-leads']);
    case 'personnel.absence.approve':
      return translate(($) => $['permission.personnel.absence.approve']);
    case 'personnel.absence.coordinate':
      return translate(($) => $['permission.personnel.absence.coordinate']);
    case 'personnel.absence.view-availability':
      return translate(($) => $['permission.personnel.absence.view-availability']);
    case 'personnel.probation.prepare':
      return translate(($) => $['permission.personnel.probation.prepare']);
    case 'personnel.probation.decide':
      return translate(($) => $['permission.personnel.probation.decide']);
    case 'personnel.probation.extend':
      return translate(($) => $['permission.personnel.probation.extend']);
    case 'personnel.probation.cancel':
      return translate(($) => $['permission.personnel.probation.cancel']);
    case 'growth.review.confirm-historical-baseline':
      return translate(($) => $['permission.growth.review.confirm-historical-baseline']);
    case 'growth.review.recurrence.configure':
      return translate(($) => $['permission.growth.review.recurrence.configure']);
    case 'growth.review.prepare':
      return translate(($) => $['permission.growth.review.prepare']);
    case 'growth.review.contribute':
      return translate(($) => $['permission.growth.review.contribute']);
    case 'growth.review.consolidate':
      return translate(($) => $['permission.growth.review.consolidate']);
    case 'growth.review.approve':
      return translate(($) => $['permission.growth.review.approve']);
    case 'growth.review.return-stage':
      return translate(($) => $['permission.growth.review.return-stage']);
    case 'growth.review.cancel':
      return translate(($) => $['permission.growth.review.cancel']);
    case 'growth.objective.approve-assigned':
      return translate(($) => $['permission.growth.objective.approve-assigned']);
    case 'growth.framework.view':
      return translate(($) => $['permission.growth.framework.view']);
    case 'growth.framework.maintain':
      return translate(($) => $['permission.growth.framework.maintain']);
    case 'time-reporting.coverage.view':
      return translate(($) => $['permission.time-reporting.coverage.view']);
    case 'time-reporting.absence-adjustments.approve':
      return translate(($) => $['permission.time-reporting.absence-adjustments.approve']);
    case 'time-reporting.months.close':
      return translate(($) => $['permission.time-reporting.months.close']);
    case 'time-reporting.settings.manage':
      return translate(($) => $['permission.time-reporting.settings.manage']);
    case 'projects.catalogue.manage':
      return translate(($) => $['permission.projects.catalogue.manage']);
    case 'projects.assignments.manage':
      return translate(($) => $['permission.projects.assignments.manage']);
    case 'hiring.criteria.view':
      return translate(($) => $['permission.hiring.criteria.view']);
    case 'hiring.criteria.maintain':
      return translate(($) => $['permission.hiring.criteria.maintain']);
    case 'personnel.people.assign-role-profile':
      return translate(($) => $['permission.personnel.people.assign-role-profile']);
    case 'personnel.people.assign-hr':
      return translate(($) => $['permission.personnel.people.assign-hr']);
    case 'personnel.onboarding.manage':
      return translate(($) => $['permission.personnel.onboarding.manage']);
    case 'personnel.onboarding.maintain-presets':
      return translate(($) => $['permission.personnel.onboarding.maintain-presets']);
    case 'personnel.employment.approve-corrections':
      return translate(($) => $['permission.personnel.employment.approve-corrections']);
    case 'personnel.offboarding.manage':
      return translate(($) => $['permission.personnel.offboarding.manage']);
    case 'personnel.offboarding.maintain-presets':
      return translate(($) => $['permission.personnel.offboarding.maintain-presets']);
    case 'personnel.people.manage-reporting-lines':
      return translate(($) => $['permission.personnel.people.manage-reporting-lines']);
    case 'personnel.people.manage-affiliations':
      return translate(($) => $['permission.personnel.people.manage-affiliations']);
    case 'personnel.people.view':
      return translate(($) => $['permission.personnel.people.view']);
    case 'personnel.people.link-accounts':
      return translate(($) => $['permission.personnel.people.link-accounts']);
    case 'personnel.people.manage':
      return translate(($) => $['permission.personnel.people.manage']);
    default:
      return key;
  }
}

declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'common';
    resources: typeof english;
    enableSelector: true;
    returnNull: false;
  }
}
