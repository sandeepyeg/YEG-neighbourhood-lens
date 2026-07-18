#!/bin/bash
# Restore database from backup
# Usage: ./restore.sh <backup-file.sql.gz>

set -euo pipefail

if [ $# -lt 1 ]; then
    echo "Usage: $0 <backup-file.sql.gz>"
    exit 1
fi

BACKUP_FILE="$1"
DB_NAME="${POSTGRES_DB:-yeglens}"
DB_USER="${POSTGRES_USER:-yeglens}"

if [ ! -f "$BACKUP_FILE" ]; then
    echo "Backup file not found: $BACKUP_FILE"
    exit 1
fi

echo "Restoring $DB_NAME from $BACKUP_FILE..."
gunzip -c "$BACKUP_FILE" | psql -U "$DB_USER" "$DB_NAME"
echo "Restore complete."
