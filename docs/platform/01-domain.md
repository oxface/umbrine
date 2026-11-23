# Platform vocabulary

Shared admission, availability and draft concepts. [Root vocabulary](../domain.md) defines Organization, Application user, Application, Module and Capability.

## Language

**Draft**:
An in-progress business record whose content has not yet been submitted or otherwise finalized.

**Authoring context**:
Saved background, intent and constraints used to prepare a business record or related content.
It is editable business content, distinct from the resulting structured definition and a private
drafting conversation.

**Handbook**:
An organization's set of information pages and related references presented within Employee Portal.

**Demo organization**:
An organization created for exploration with sample data. It cannot become a regular organization, and its demo status does not grant inference allowance.

**External identity**:
A login identity linked to an application user through its trusted provider and stable subject identity.
_Avoid_: Email address as identity

**Organization membership**:
An application user's admission to one organization; suspension withdraws protected access there without disabling their application account or other memberships. Membership does not imply access to every record in that organization.

**Organization administrator**:
A member responsible for administration such as user access, invitations and applicable policies. This responsibility alone does not grant private business-data access.

**Permission**:
Authority to perform a named operation on a particular resource in its applicable scope.
_Avoid_: Purchased tool, licensing entitlement

**Business permission grant authority**:
Organization-scoped authority to explicitly grant business permissions to members. It is separate from technical organization administration and does not itself authorize access to private business records.

**Authorization role**:
An organization-defined, named bundle of explicit business permissions. A member can hold several roles; role membership is distinct from a person’s [job](../personnel/01-domain.md#language) or [project responsibility](../projects/01-domain.md#language).

**Commercial entitlement**:
An organization's Operator-controlled right to use a product capability under applicable access terms, wherever presented; it need not imply payment. It is distinct from administrative activation, rollout eligibility, individual resource permissions and inference allowance.

**Inference allowance**:
An Operator-controlled, explicitly approved limit on an organization's use of inference funded through Umbrine. Creating an organization or enabling a capability does not automatically provide an allowance.

The technical authorization terms Principal, Grant and Userset are explained in [authorization design](../architecture/03-identity-and-isolation.md#authorization-language), rather than treated as additional business entities.
