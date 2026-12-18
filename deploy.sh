#!/usr/bin/env bash
set -euo pipefail

SERVER="${1:-local}"

echo "1/5 Тесты"
dotnet test ListingsApi.Tests
(cd web && npm test -- --watch=false)

echo "2/5 Сборка API"
dotnet publish api/api.csproj -c Release -o out/api

echo "3/5 Сборка Angular"
(cd web && npx ng build)

echo "4/5 Копирование"
if [ "$SERVER" = "local" ]; then
  rsync -a --delete out/api/ /opt/listings/
  rsync -a --delete web/dist/web/browser/ /var/www/listings/
  echo "5/5 Перезапуск и проверка"
  sudo systemctl restart listings
  sleep 3
  curl -fsS http://127.0.0
else
  rsync -az --delete out/api/ "$SERVER:/opt/listings/"
  rsync -az --delete web/dist/web/browser/ "$SERVER:/var/www/listings/"
  echo "5/5 Перезапуск и проверка"
  ssh "$SERVER" 'sudo systemctl restart listings && sleep 3 && curl -fsS http://127.0.0'
fi

echo " — готово"
