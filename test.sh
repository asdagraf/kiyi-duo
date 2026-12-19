#!/bin/bash
set -eu
cd "$(dirname "$0")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
export GIT_AUTHOR_NAME=Test GIT_COMMITTER_NAME=Test GIT_AUTHOR_EMAIL=test@example.org GIT_COMMITTER_EMAIL=test@example.org DUO_TEST=local
git init -q --bare -b main "$tmp/remote"
git clone -q "$tmp/remote" "$tmp/a"
cp -R duo.py index.html game GOAL.md "$tmp/a/"
cd "$tmp/a"
git add .
git commit -qm start
git push -q origin main
git clone -q "$tmp/remote" "$tmp/b"
python3 duo.py codex &
pid=$!
python3 "$tmp/b/duo.py" claude
wait "$pid"
test "$(git branch --show-current)" = duo/ilk-tur/preview
for file in game/*.js; do grep -q '// Fix' "$file"; done
test "$(git rev-list --count origin/main)" = 1
test "$(find memory -name '*.json' | wc -l | tr -d ' ')" = 7
echo PASS
