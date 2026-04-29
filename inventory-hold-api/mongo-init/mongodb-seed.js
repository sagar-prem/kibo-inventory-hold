// MongoDB Seed Data - Shell Commands
// Copy and paste these commands into MongoDB Shell or MongoDB Compass

// ===== INVENTORY COLLECTION =====
db.inventory.insertMany([
  {
    "_id": "507f1f77bcf86cd799439011",
    "sku": "SKU-001",
    "name": "Laptop",
    "availableQty": 50,
    "updatedAt": "2026-04-29T10:00:00Z"
  },
  {
    "_id": "507f1f77bcf86cd799439012",
    "sku": "SKU-002",
    "name": "Wireless Mouse",
    "availableQty": 150,
    "updatedAt": "2026-04-29T10:00:00Z"
  },
  {
    "_id": "507f1f77bcf86cd799439013",
    "sku": "SKU-003",
    "name": "USB-C Cable",
    "availableQty": 300,
    "updatedAt": "2026-04-29T10:00:00Z"
  },
  {
    "_id": "507f1f77bcf86cd799439014",
    "sku": "SKU-004",
    "name": "Keyboard",
    "availableQty": 75,
    "updatedAt": "2026-04-29T10:00:00Z"
  },
  {
    "_id": "507f1f77bcf86cd799439015",
    "sku": "SKU-005",
    "name": "Monitor Stand",
    "availableQty": 40,
    "updatedAt": "2026-04-29T10:00:00Z"
  },
  {
    "_id": "507f1f77bcf86cd799439016",
    "sku": "SKU-006",
    "name": "HDMI Cable",
    "availableQty": 200,
    "updatedAt": "2026-04-29T10:00:00Z"
  }
]);

// ===== HOLDS COLLECTION =====
db.holds.insertMany([
  {
    "_id": "hold-001",
    "items": [
      { "sku": "SKU-001", "quantity": 5 },
      { "sku": "SKU-002", "quantity": 10 }
    ],
    "status": "Active",
    "createdAt": "2026-04-29T09:30:00Z",
    "expiresAt": "2026-04-29T10:30:00Z",
    "releasedAt": null
  },
  {
    "_id": "hold-002",
    "items": [
      { "sku": "SKU-003", "quantity": 20 }
    ],
    "status": "Active",
    "createdAt": "2026-04-29T09:45:00Z",
    "expiresAt": "2026-04-29T10:45:00Z",
    "releasedAt": null
  },
  {
    "_id": "hold-003",
    "items": [
      { "sku": "SKU-004", "quantity": 3 },
      { "sku": "SKU-005", "quantity": 2 }
    ],
    "status": "Released",
    "createdAt": "2026-04-29T08:00:00Z",
    "expiresAt": "2026-04-29T09:00:00Z",
    "releasedAt": "2026-04-29T08:45:00Z"
  },
  {
    "_id": "hold-004",
    "items": [
      { "sku": "SKU-006", "quantity": 50 }
    ],
    "status": "Expired",
    "createdAt": "2026-04-29T07:00:00Z",
    "expiresAt": "2026-04-29T08:00:00Z",
    "releasedAt": null
  }
]);

// ===== CREATE INDEXES =====
// TTL index: automatically removes expired holds after the expiresAt time
db.holds.createIndex({ "expiresAt": 1 }, { expireAfterSeconds: 0 });

// Unique index on SKU for inventory
db.inventory.createIndex({ "sku": 1 }, { unique: true });

// ===== VERIFY DATA =====
console.log("Inventory items:", db.inventory.countDocuments());
console.log("Holds:", db.holds.countDocuments());

// View all inventory
db.inventory.find().pretty();

// View all holds
db.holds.find().pretty();

// View active holds only
db.holds.find({ "status": "Active" }).pretty();
