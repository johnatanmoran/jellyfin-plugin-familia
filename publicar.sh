#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
repo=johnatanmoran/jellyfin-plugin-familia
test "$(gh api user --jq .login)" = johnatanmoran
if [[ ! -d .git ]]; then
  git init -b main
  git add .github .gitignore LICENSE NOTES.md README.md logo.png docs package.py publicar.sh src
  git commit -m 'Familia 0.1.1 para Jellyfin'
fi
if ! gh repo view "$repo" >/dev/null 2>&1; then
  gh repo create "$repo" --public
fi
test "$(gh api repos/$repo --jq .private)" = false
git push "https://github.com/$repo.git" main:main
if ! gh api "repos/$repo/pages" >/dev/null 2>&1; then
  gh api -X POST "repos/$repo/pages" -f build_type=workflow --silent
fi
test "$(gh api repos/$repo/pages --jq .build_type)" = workflow
git tag -l | grep -qx v0.1.1 || git tag v0.1.1 main
git push "https://github.com/$repo.git" refs/tags/v0.1.1
