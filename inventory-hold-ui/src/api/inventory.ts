import { apiFetch } from './client';
import { InventoryItem } from '../types/inventory';

export const InventoryApi = {
  list: () => apiFetch<InventoryItem[]>('/api/inventory')
};
