import { apiFetch } from './client';
import { CreateHoldRequest, Hold } from '../types/hold';

export const HoldsApi = {
  listActive: () => apiFetch<Hold[]>('/api/holds'),
  get: (id: string) => apiFetch<Hold>(`/api/holds/${encodeURIComponent(id)}`),
  create: (req: CreateHoldRequest) =>
    apiFetch<Hold>('/api/holds', {
      method: 'POST',
      body: JSON.stringify(req)
    }),
  release: (id: string) =>
    apiFetch<Hold>(`/api/holds/${encodeURIComponent(id)}`, { method: 'DELETE' })
};
