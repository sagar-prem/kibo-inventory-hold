#!/bin/bash

# MongoDB Seed Data Import Script
# Usage: bash mongodb-import.sh [database-name] [connection-string]

DB_NAME=${1:-inventory_hold}
MONGO_URI=${2:-mongodb://localhost:27017}

echo "Importing MongoDB seed data..."
echo "Database: $DB_NAME"
echo "Connection: $MONGO_URI"

# Import inventory collection
mongoimport \
  --uri="$MONGO_URI/$DB_NAME" \
  --collection=inventory \
  --file=mongodb-seed-data.json \
  --jsonArray \
  --mode=upsert \
  --upsertFields=sku

# Import holds collection
mongoimport \
  --uri="$MONGO_URI/$DB_NAME" \
  --collection=holds \
  --file=mongodb-seed-data.json \
  --jsonArray \
  --mode=upsert \
  --upsertFields=_id

# Create TTL index on holds collection (expires after 15 minutes)
mongosh "$MONGO_URI/$DB_NAME" --eval "
db.holds.createIndex({ 'expiresAt': 1 }, { expireAfterSeconds: 0 })
db.inventory.createIndex({ 'sku': 1 }, { unique: true })
console.log('Indexes created successfully')
"

echo "✓ Data import completed!"
