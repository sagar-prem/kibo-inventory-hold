export type HoldStatus = 'Active' | 'Released' | 'Expired';

export interface HoldItem {
  sku: string;
  quantity: number;
}

export interface Hold {
  id: string;
  items: HoldItem[];
  status: HoldStatus;
  createdAt: string;
  expiresAt: string;
  releasedAt?: string | null;
  secondsRemaining?: number | null;
}

export interface CreateHoldRequest {
  items: HoldItem[];
  ttlMinutes?: number;
}
