#!/bin/bash
# YEG Neighbourhood Lens — Database Backup Script
# Run nightly via cron: 0 2 * * * /home/ubuntu/yeglens/deployment/scripts/backup.sh

set -euo pipefail

TIMESTAMP=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/home/ubuntu/backups"
DB_NAME="${POSTGRES_DB:-yeglens}"
DB_USER="${POSTGRES_USER:-yeglens}"
RETENTION_DAILY=7
RETENTION_WEEKLY=4
RETENTION_MONTHLY=3

mkdir -p "$BACKUP_DIR/daily" "$BACKUP_DIR/weekly" "$BACKUP_DIR/monthly"

BACKUP_FILE="$BACKUP_DIR/daily/yeglens_${TIMESTAMP}.sql.gz"
pg_dump -U "$DB_USER" "$DB_NAME" | gzip > "$BACKUP_FILE"

echo "Backup created: $BACKUP_FILE ($(du -h "$BACKUP_FILE" | cut -f1))"

# Upload to OCI Object Storage if configured
if [ -n "${OCI_BUCKET:-}" ]; then
    oci os object put --bucket-name "$OCI_BUCKET" --file "$BACKUP_FILE" --name "daily/yeglens_${TIMESTAMP}.sql.gz"
fi

# Retention
find "$BACKUP_DIR/daily" -name "*.sql.gz" -mtime +$RETENTION_DAILY -delete

# Weekly (Sunday)
if [ "$(date +%u)" -eq 7 ]; then
    cp "$BACKUP_FILE" "$BACKUP_DIR/weekly/yeglens_${TIMESTAMP}.sql.gz"
    find "$BACKUP_DIR/weekly" -name "*.sql.gz" -mtime +$((RETENTION_WEEKLY * 7)) -delete
fi

# Monthly (1st of month)
if [ "$(date +%d)" -eq 01 ]; then
    cp "$BACKUP_FILE" "$BACKUP_DIR/monthly/yeglens_${TIMESTAMP}.sql.gz"
    find "$BACKUP_DIR/monthly" -name "*.sql.gz" -mtime +$((RETENTION_MONTHLY * 30)) -delete
fi

echo "Backup complete. Daily: $(ls "$BACKUP_DIR/daily" | wc -l), Weekly: $(ls "$BACKUP_DIR/weekly" 2>/dev/null | wc -l), Monthly: $(ls "$BACKUP_DIR/monthly" 2>/dev/null | wc -l)"
