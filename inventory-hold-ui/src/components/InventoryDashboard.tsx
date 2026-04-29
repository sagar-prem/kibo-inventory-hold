import { useEffect } from 'react';
import { useStore } from '../state/store';
import { Card } from './Card';
import { Loader } from './Loader';
import { ErrorBanner } from './ErrorBanner';

export function InventoryDashboard() {
  const inventory = useStore((s) => s.inventory);
  const refresh = useStore((s) => s.refreshInventory);

  useEffect(() => {
    refresh();
  }, [refresh]);

  return (
    <Card
      title="Inventory"
      action={
        <button
          onClick={() => refresh()}
          disabled={inventory.status === 'loading'}
          style={{
            background: 'transparent',
            border: '1px solid var(--border)',
            borderRadius: 6,
            padding: '4px 10px',
            fontSize: 13
          }}
        >
          {inventory.status === 'loading' ? 'Refreshing…' : 'Refresh'}
        </button>
      }
    >
      <ErrorBanner message={inventory.error} />
      {inventory.status === 'loading' && inventory.items.length === 0 ? (
        <Loader />
      ) : (
        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 14 }}>
          <thead>
            <tr style={{ textAlign: 'left', color: 'var(--muted)' }}>
              <th style={{ padding: '6px 0' }}>SKU</th>
              <th>Product</th>
              <th style={{ textAlign: 'right' }}>Available</th>
            </tr>
          </thead>
          <tbody>
            {inventory.items.map((it) => (
              <tr key={it.sku} style={{ borderTop: '1px solid var(--border)' }}>
                <td style={{ padding: '8px 0', fontFamily: 'monospace' }}>{it.sku}</td>
                <td>{it.name}</td>
                <td style={{ textAlign: 'right', fontWeight: 600 }}>{it.availableQty}</td>
              </tr>
            ))}
            {inventory.items.length === 0 && inventory.status === 'success' && (
              <tr>
                <td colSpan={3} style={{ color: 'var(--muted)', padding: 12 }}>
                  No inventory found.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      )}
    </Card>
  );
}
