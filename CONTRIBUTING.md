# Contributing to Umbrine

Start with a [GitHub issue](https://github.com/oxface/umbrine/issues). Search for an
existing one first. For a bug, name the release or commit you ran, list the steps that
reproduce it, and say what you expected and what happened instead. For a feature, describe
what you need to do and where Umbrine falls short today. The
[documentation index](docs/index.md) shows what each part of the product covers.

Report a suspected vulnerability privately, never in an issue or a pull request. Use
**Report a vulnerability** on the [Security tab](https://github.com/oxface/umbrine/security)
if GitHub offers it there. If it does not, the repository has no private reporting channel
yet, so please do not publish the details.

The maintainer usually implements accepted changes and may invite a focused pull request.
Wait for agreement before starting one.

Every pull request needs the check that GitHub marks as required to pass on its latest
commit. It runs once the pull request is no longer a draft, and a run from a fork may first
wait for the maintainer to approve it. The section on
[continuous integration](docs/architecture/03-testing-and-performance.md#continuous-integration)
names the check and explains what it covers. The maintainer reviews the change and decides
whether to merge it.

See the [development guide](docs/architecture/implementation/03-foundation-implementation.md#development)
for setup and build commands, and the
[testing guide](docs/architecture/03-testing-and-performance.md#commands-and-isolation) for tests.
