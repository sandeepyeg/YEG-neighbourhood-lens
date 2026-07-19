#!/bin/bash
# YEG Neighbourhood Lens — Backup and Restore Verification Script
# This script runs a test to verify the pg_dump and psql restore functionality.

set -euo pipefail

echo "=========================================="
echo "Starting Backup & Restore Verification Test"
echo "=========================================="

# Use local test environment variables or defaults
export POSTGRES_DB="${POSTGRES_DB:-yeglens_test_backup}"
export POSTGRES_USER="${POSTGRES_USER:-yeglens}"
: "${POSTGRES_PASSWORD:?Set POSTGRES_PASSWORD before running this script}"
export PGUSER="$POSTGRES_USER"
export PGPASSWORD="$POSTGRES_PASSWORD"
export BACKUP_DIR="/tmp/yeglens_backups_test"

# Clean up any old test directories/databases
rm -rf "$BACKUP_DIR"
dropdb --if-exists -h localhost -U "$POSTGRES_USER" "$POSTGRES_DB" || true

# 1. Create a clean test database
echo "Creating test database: $POSTGRES_DB..."
createdb -h localhost -U "$POSTGRES_USER" "$POSTGRES_DB"

# 2. Seed a test table with sample records
echo "Seeding test database..."
psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "
CREATE TABLE test_verify (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
INSERT INTO test_verify (name) VALUES ('Garneau'), ('Oliver'), ('Strathcona');
"

# Verify count before backup
COUNT_BEFORE=$(psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -t -c "SELECT COUNT(*) FROM test_verify;" | tr -d '[:space:]')
echo "Count of seeded records before backup: $COUNT_BEFORE"
if [ "$COUNT_BEFORE" -ne 3 ]; then
    echo "❌ Error: Failed to seed records correctly."
    exit 1
fi

# 3. Execute the backup script
echo "Running database backup..."
mkdir -p "$BACKUP_DIR"
# Define daily backup file target directly for the script
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
export BACKUP_FILE="$BACKUP_DIR/yeglens_test_${TIMESTAMP}.sql.gz"

pg_dump -h localhost -U "$POSTGRES_USER" "$POSTGRES_DB" | gzip > "$BACKUP_FILE"

if [ ! -f "$BACKUP_FILE" ]; then
    echo "❌ Error: Backup file was not created."
    exit 1
fi
echo "✅ Backup created successfully: $BACKUP_FILE"

# 4. Clear/Drop the tables to simulate data loss
echo "Dropping test_verify table to simulate data loss..."
psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "DROP TABLE test_verify;"

# Verify table does not exist
if psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "SELECT * FROM test_verify;" 2>/dev/null; then
    echo "❌ Error: Failed to drop test table."
    exit 1
fi
echo "✅ Confirmed data is cleared."

# 5. Execute the restore script
echo "Restoring database from backup..."
gunzip -c "$BACKUP_FILE" | psql -h localhost -U "$POSTGRES_USER" "$POSTGRES_DB"

# 6. Verify data is successfully restored
echo "Verifying restored data..."
COUNT_AFTER=$(psql -h localhost -U "$POSTGRES_USER" -d "$POSTGRES_DB" -t -c "SELECT COUNT(*) FROM test_verify;" | tr -d '[:space:]')
echo "Count of records after restore: $COUNT_AFTER"

if [ "$COUNT_AFTER" -eq 3 ]; then
    echo "✅ Success: All 3 records successfully restored!"
else
    echo "❌ Error: Restored count ($COUNT_AFTER) does not match expected count (3)."
    exit 1
fi

# Cleanup
echo "Cleaning up test database and files..."
dropdb -h localhost -U "$POSTGRES_USER" "$POSTGRES_DB"
rm -rf "$BACKUP_DIR"

echo "=========================================="
echo "Backup & Restore Verification: PASSED"
echo "=========================================="
