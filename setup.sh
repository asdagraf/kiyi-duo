#!/bin/bash
set -eu
cd "$(dirname "$0")"
command -v brew >/dev/null || { echo 'Önce https://brew.sh üzerinden Homebrew kur.'; exit 1; }
command -v gh >/dev/null || brew install gh
command -v python3 >/dev/null || brew install python
role=${1:-codex}
case "$role" in
codex) command -v codex >/dev/null || brew install --cask codex ;;
claude) command -v claude >/dev/null || brew install --cask claude-code ;;
*) exit 2;;
esac
gh auth status -h github.com || gh auth login -h github.com -p https -w
gh auth setup-git -h github.com
user=$(gh api user --jq .login)
id=$(gh api user --jq .id)
if [ "$role" = codex ]; then
  codex login status || codex login
  if [ ! -d .git ]; then git init -b main; fi
else
  claude auth status || claude auth login
fi
git config --local user.name "$user"
git config --local user.email "$id+$user@users.noreply.github.com"
if [ "$role" = codex ] && ! git remote get-url origin >/dev/null 2>&1; then
  git add .gitignore README.md GOAL.md index.html game/rules.js game/view.js duo.py setup.sh test.sh
  git rev-parse --verify HEAD >/dev/null 2>&1 || git commit -m 'Kıyı Konseyi ve Duo'
  gh repo create "$user/kiyi-duo" --private --source=. --remote=origin --push
  echo "https://github.com/$user/kiyi-duo/settings/access üzerinden arkadaşını davet et."
  echo "Arkadaşının klonlayacağı repo: $user/kiyi-duo"
fi
echo "Hazır. Abonelikle giriş yaptığını ve ek harcamanın kapalı olduğunu doğrula."
echo "python3 duo.py $role"
