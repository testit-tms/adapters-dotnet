FLOOR=$(grep -o 'SyncStorageVersion = "[^"]*"' Tms.Adapter.Core/SyncStorage/SyncStorageRunner.cs | cut -d'"' -f2)
export SYNC_STORAGE_VERSION=$(bash .github/scripts/resolve-sync-storage-version.sh "$FLOOR" | tr -d '\r' | tail -n1)
