# Hosting, development and delivery

## Hosting and deployment

Azure Container Apps is the initial deployment target, with Aspire's AppHost/publish/deploy path as the intended deployment mechanism. Use separate application hosts and workers where justified and finite jobs for migrations/maintenance. AKS requires a demonstrated need beyond ordinary replica or worker scaling.

Short planned maintenance interruptions are acceptable initially. Global customer use prevents assuming a universal overnight window. Blue-green deployment is a candidate to reduce interruptions; module/capability maintenance can still be scoped where dependencies allow, even though code deployment is shared. Migration compatibility and competing worker versions require their own operational design. No zero-downtime guarantee is selected.

**Web findings, reviewed 15 October 2026:** ACA supports blue-green deployment through revisions, traffic weights and labels. Microsoft's multitenant data guidance recommends backward-compatible application/schema evolution and sequencing destructive changes across releases. Traffic switching alone does not establish safe shared-database or background-worker behavior. [Microsoft: ACA blue-green deployment](https://learn.microsoft.com/en-us/azure/container-apps/blue-green-deployment), [Microsoft: multitenant storage/data](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/storage-data)

[Platform service expectations](../platform/02-shared-conventions.md#service-expectations) require recoverable business data/attachments and manual work during inference/email interruptions. Detailed recovery targets, maintenance scheduling and production procedures remain open. Deployment is not an Operator capability.

## Local development and cloud proof

Local Aspire should orchestrate Keycloak, PostgreSQL, Azurite, native Kafka and the required application resources. [Messaging direction](03-structure-and-stack.md#messaging-and-event-streaming) owns the Kafka preference and remaining managed-hosting choices. Real Entra is an optional external integration target, not a prerequisite for ordinary local development. Local OIDC tests cannot establish Entra-specific federation behavior. Cloud proof must cover actual sign-in, callbacks, credentials, shared keys, ingress and worker lifecycle.

## Notification delivery

Use Umbrine-managed delivery from an Umbrine-owned domain, clearly identifying Umbrine and the relevant organization. No provider is selected. [Notification behavior](../platform/02-personal-work.md#notifications-and-reminders) owns event/read/reminder semantics. Per-organization SMTP, customer-domain onboarding and From-address configuration are outside planned scope.

**Web findings, reviewed 15 October 2026:**

- Azure Communication Services documents customer-domain verification and DNS-based SPF/DKIM sender authentication. This demonstrates an option for authorized customer-domain sending through a provider, without requiring the customer's own SMTP server. It is reference evidence, not a provider selection. [Microsoft: custom verified email domains](https://learn.microsoft.com/en-us/azure/communication-services/quickstarts/email/add-custom-verified-domains)
- Exchange Online's inside/outside-organization classification considers authentication and sender identity/domain conditions. Merely choosing a From address in the customer's domain does not establish internal-message status. [Microsoft: mail flow conditions and exceptions](https://learn.microsoft.com/en-us/exchange/security-and-compliance/mail-flow-rules/conditions-and-exceptions)

These findings explain the choice of a clear Umbrine sender; they do not establish a future sender-customization work item. Revisit only for a concrete customer requirement. A free-text From field does not confer permission to send for a domain or promise internal-mail treatment based on its appearance.

## Deferred offline archival

Retained data initially stays read-only in existing storage; [wind-down behavior](../platform/02-organizations-and-access.md#capability-wind-down-and-retention) controls customer access. Physical offloading, cold storage, archive packages and paid recovery are deferred. Ordinary CSV exports do not establish a restorable archive, and logical record archival is a separate domain operation.

**Web finding, reviewed 15 October 2026:** Azure Blob Archive is an offline tier requiring rehydration before ordinary access, with recovery latency on the order of hours. This supports the proposed delayed-recovery model but does not select an Umbrine storage or restore design. [Microsoft: Blob access tiers](https://learn.microsoft.com/en-us/azure/storage/blobs/access-tiers-overview/)

## Evidence limits and reference

These external findings were recorded on 15 October 2026 and were not freshly verified during cleanup. [Folio trial evidence](research/03-reuse-evidence.md#hosting-evidence) does not establish Umbrine readiness. [Aspire ACA deployment](https://aspire.dev/deployment/azure/aca-deployment-aspire-cli/) is the retained reference for the intended deployment path.
