export default {
  extends: ['@commitlint/config-conventional'],
  rules: {
    // Capitalization does not change the meaning of a conventional commit.
    'subject-case': [0],
    // GitHub limits no pull request title, and the title becomes the commit on main.
    'header-max-length': [0],
  },
};
