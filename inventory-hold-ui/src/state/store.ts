import { create } from 'zustand';
import { InventoryApi } from '../api/inventory';
import { HoldsApi } from '../api/holds';
import { InventoryItem } from '../types/inventory';
import { CreateHoldRequest, Hold } from '../types/hold';
import { ApiError } from '../types/errors';

type Status = 'idle' | 'loading' | 'success' | 'error';

interface InventorySlice {
  items: InventoryItem[];
  status: Status;
  error?: string;
}

interface HoldsSlice {
  items: Hold[];
  status: Status;
  error?: string;
  mutating: boolean;
  mutationError?: string;
}

interface Store {
  inventory: InventorySlice;
  holds: HoldsSlice;

  refreshInventory: () => Promise<void>;
  refreshHolds: () => Promise<void>;
  refreshAll: () => Promise<void>;

  createHold: (req: CreateHoldRequest) => Promise<boolean>;
  releaseHold: (id: string) => Promise<boolean>;
}

const errMsg = (e: unknown): string => {
  if (e instanceof ApiError) {
    if (e.details) {
      const flat = Object.values(e.details).flat();
      if (flat.length > 0) return flat.join(' ');
    }
    return e.message;
  }
  return e instanceof Error ? e.message : 'Unknown error';
};

export const useStore = create<Store>((set, get) => ({
  inventory: { items: [], status: 'idle' },
  holds: { items: [], status: 'idle', mutating: false },

  async refreshInventory() {
    set((s) => ({ inventory: { ...s.inventory, status: 'loading', error: undefined } }));
    try {
      const items = await InventoryApi.list();
      set({ inventory: { items, status: 'success' } });
    } catch (e) {
      set((s) => ({ inventory: { ...s.inventory, status: 'error', error: errMsg(e) } }));
    }
  },

  async refreshHolds() {
    set((s) => ({ holds: { ...s.holds, status: 'loading', error: undefined } }));
    try {
      const items = await HoldsApi.listActive();
      set((s) => ({ holds: { ...s.holds, items, status: 'success' } }));
    } catch (e) {
      set((s) => ({ holds: { ...s.holds, status: 'error', error: errMsg(e) } }));
    }
  },

  async refreshAll() {
    await Promise.all([get().refreshInventory(), get().refreshHolds()]);
  },

  async createHold(req) {
    set((s) => ({ holds: { ...s.holds, mutating: true, mutationError: undefined } }));
    try {
      await HoldsApi.create(req);
      await get().refreshAll();
      set((s) => ({ holds: { ...s.holds, mutating: false } }));
      return true;
    } catch (e) {
      set((s) => ({ holds: { ...s.holds, mutating: false, mutationError: errMsg(e) } }));
      return false;
    }
  },

  async releaseHold(id) {
    set((s) => ({ holds: { ...s.holds, mutating: true, mutationError: undefined } }));
    try {
      await HoldsApi.release(id);
      await get().refreshAll();
      set((s) => ({ holds: { ...s.holds, mutating: false } }));
      return true;
    } catch (e) {
      set((s) => ({ holds: { ...s.holds, mutating: false, mutationError: errMsg(e) } }));
      return false;
    }
  }
}));
