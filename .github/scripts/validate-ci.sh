#!/usr/bin/env bash
# Retry validator: boxed TMS sometimes resets TLS on GetTestRunById.
set -euo pipefail

FILTER='FullyQualifiedName!~ClearProjectAutoTests&FullyQualifiedName!~EnsureCi&FullyQualifiedName!~CleanupCi&FullyQualifiedName!~DeleteCi'

for attempt in 1 2 3; do
  if dotnet test --configuration Debug --no-build --filter "$FILTER" --logger:"console;verbosity=detailed" api-validator-dotnet; then
    exit 0
  fi
  echo "WARN: Validate failed on attempt ${attempt}, retrying..." >&2
  sleep 8
done

exit 1
