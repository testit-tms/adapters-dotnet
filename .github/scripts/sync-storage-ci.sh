#!/usr/bin/env bash
# CI helpers: free the port, start SS only when /health reports our testRunId, wait Work X.
set -euo pipefail

PORT="${SYNC_STORAGE_PORT:-49152}"
BIN="${SYNC_STORAGE_BIN:-.caches/syncstorage-linux-amd64}"

ss_stop() {
  pkill -f 'syncstorage-linux-amd64' || true
  fuser -k "${PORT}/tcp" 2>/dev/null || true
  sleep 1
}

ss_start() {
  local log="${1:?log file required}"
  local run_id="${TMS_TEST_RUN_ID:?TMS_TEST_RUN_ID required}"
  test -x "$BIN"
  ss_stop

  local ready=0
  local attempt i
  for attempt in 1 2 3; do
    nohup "$BIN" --testRunId "$run_id" --port "$PORT" \
      --baseURL "${TMS_URL}" --privateToken "${TMS_PRIVATE_TOKEN}" > "$log" 2>&1 &
    for i in 1 2 3 4 5 6 7 8 9 10; do
      if curl -sf "http://127.0.0.1:${PORT}/health" | grep -q "$run_id"; then
        ready=1
        break
      fi
      sleep 1
    done
    if [ "$ready" -eq 1 ]; then
      break
    fi
    echo "WARN: sync-storage health failed on attempt ${attempt}, retrying..." >&2
    ss_stop
  done

  curl -v "http://127.0.0.1:${PORT}/health" || true
  if [ "$ready" -ne 1 ]; then
    echo "ERROR: sync-storage not healthy on :${PORT} with testRunId ${run_id}" >&2
    cat "$log" || true
    exit 1
  fi
}

ss_wait() {
  local log="${1:?log file required}"
  local run_id="${TMS_TEST_RUN_ID:?TMS_TEST_RUN_ID required}"
  sleep 1
  if curl -sf "http://127.0.0.1:${PORT}/health" >/dev/null; then
    curl -v "http://127.0.0.1:${PORT}/wait-completion?testRunId=${run_id}" --max-time 100 || true
  else
    echo "sync-storage already stopped; checking Work X marker in ${log}"
    grep -q "Work X completed successfully" "$log" || echo "WARNING: sync-storage stopped without Work X success marker"
  fi
  cat "$log" || true
  if grep -Eq "Failed to (send final test result|search test result)" "$log"; then
    echo "ERROR: sync-storage Work X failed to finalize test results" >&2
    exit 1
  fi
  grep -q "Work X completed successfully" "$log" || {
    echo "ERROR: sync-storage Work X did not complete" >&2
    exit 1
  }
}

cmd="${1:?usage: sync-storage-ci.sh start|wait|stop [log]}"
shift
case "$cmd" in
  start) ss_start "$@" ;;
  wait) ss_wait "$@" ;;
  stop) ss_stop ;;
  *) echo "unknown command $cmd" >&2; exit 1 ;;
esac
