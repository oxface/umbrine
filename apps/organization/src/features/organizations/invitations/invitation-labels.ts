import { i18n } from '@umbrine/i18n';

export function invitationStatusLabel(status: string, locale: string) {
  const t = i18n.getFixedT(locale, 'organization');
  switch (status) {
    case 'Pending':
      return t(($) => $['invitationStatus.Pending']);
    case 'Accepted':
      return t(($) => $['invitationStatus.Accepted']);
    case 'Revoked':
      return t(($) => $['invitationStatus.Revoked']);
    case 'Expired':
      return t(($) => $['invitationStatus.Expired']);
    default:
      return t(($) => $['invitationStatus.unknown']);
  }
}
