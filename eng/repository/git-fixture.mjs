// Tests that create, mutate or query Git repositories import this module first.
// Git hooks export GIT_DIR, GIT_INDEX_FILE and related variables. Commands that inherit them
// target the repository being committed instead of their working directory, so a fixture's
// init, config, commit, reset or push would rewrite the developer's repository. Fixtures set
// their commit identity explicitly, so the global and system configuration stay available.
for (const name of Object.keys(process.env)) {
  if (name.startsWith('GIT_')) delete process.env[name];
}
