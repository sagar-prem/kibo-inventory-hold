import { useEffect } from 'react';
import { useStore } from './state/store';
import { InventoryDashboard } from './components/InventoryDashboard';
import { CreateHoldForm } from './components/CreateHoldForm';
import { ActiveHoldsList } from './components/ActiveHoldsList';

export default function App() {
  const refreshAll = useStore((s) => s.refreshAll);

  useEffect(() => {
    refreshAll();
  }, [refreshAll]);

  return (
    <div style={{ maxWidth: 1100, margin: '0 auto', padding: '24px 16px' }}>
      <header style={{ marginBottom: 20 }}>
        <h1 style={{ margin: 0, fontSize: 22 }}>Inventory Hold</h1>
        <p style={{ margin: 0, color: 'var(--muted)', fontSize: 14 }}>
          Place temporary holds on inventory items.
        </p>
      </header>

      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'minmax(0, 1fr) minmax(0, 1fr)',
          gap: 16
        }}
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <InventoryDashboard />
          <CreateHoldForm />
        </div>
        <ActiveHoldsList />
      </div>
    </div>
  );
}
