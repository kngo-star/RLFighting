#!/bin/bash
# GitHub aufräumen: alte Zweige löschen (alle sind in main enthalten) und main pushen.
# Aufruf im Ordner RLFighting:   bash tools/github_aufraeumen.sh
# GitHub nimmt im Terminal kein normales Passwort an. Einmalig anmelden, am einfachsten so:
#   brew install gh && gh auth login && gh auth setup-git
# (gh auth login: GitHub.com, HTTPS, "Login with a web browser"; danach fragt git nicht mehr nach dem Passwort)
cd "$(dirname "$0")/.." || exit 1

if command -v gh > /dev/null && ! gh auth status > /dev/null 2>&1; then
  echo "Bitte zuerst anmelden: gh auth login   (danach: gh auth setup-git)"; exit 1
fi

echo "== Alte Zweige auf GitHub löschen (einzeln, schon gelöschte werden übersprungen)"
for b in flucht-anzeige realismus staerken-pro-stil erweiterter-technik-katalog \
         backup/erweiterter-technik-katalog-original wip/ppo-ohne-unity python-modell-dezember wettkampfvideos; do
  if git ls-remote --exit-code --heads origin "$b" > /dev/null 2>&1; then
    git push -q origin --delete "$b" && echo "   gelöscht: $b"
  fi
done
git fetch --prune origin -q

echo "== main pushen"
git pull --no-rebase --no-edit -q origin main && git push origin main && echo "Fertig: GitHub ist aufgeräumt und aktuell." 
git branch -r
