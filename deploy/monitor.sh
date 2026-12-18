#!/usr/bin/env bash
URL="http://127.0.0"
BOT_TOKEN="${TELEGRAM_BOT_TOKEN:-}"
CHAT_ID="${TELEGRAM_CHAT_ID:-}"

if ! curl -fsS --max-time 5 "$URL" > /dev/null; then
  MSG="[ALERT] Listings API недоступен ($URL) на $(hostname) в $(date '+%Y-%m-%d %H:%M:%S')"
  echo "$MSG" >&2
  if [ -n "$BOT_TOKEN" ] && [ -n "$CHAT_ID" ]; then
    curl -fsS -X POST "https://telegram.org{BOT_TOKEN}/sendMessage" \
      -d "chat_id=${CHAT_ID}" \
      --data-urlencode "text=${MSG}" > /dev/null || true
  fi
fi
