import { formatNumber, i18n, problemMessage } from '@umbrine/i18n';

const localization = { formatNumber, i18n, problemMessage };
declare global {
  interface Window {
    __umbrineE2ELocalization?: typeof localization;
  }
}

// Added only by Personnel's E2E build, sharing the mounted portal's locale instance.
window.__umbrineE2ELocalization = localization;
