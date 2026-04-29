import { useEffect, useState } from 'react';
import { useStore } from '../state/store';
import { Card } from './Card';
import { Loader } from './Loader';
import { ErrorBanner } from './ErrorBanner';
import { HoldCard } from './HoldCard';
import { ConfirmDialog } from './ConfirmDialog';
import { Hold } from '../types/hold';

export function ActiveHoldsList() {
  const holds = useStore((s) => s.holds);
  const refresh = useStore((s) => s.refreshHolds);
  const release = useStore((s) => s.releaseHold);

  const [target, setTarget] = useState<Hold | null>(null);

  useEffect(() => {
    refresh();
    const t = setInterval(() => refresh(), 10_000);
    return () => clearInterval(t);
  }, [refresh]);

  return (
    <Card
      title="Active Holds"
      action={
        <button
          onClick={() => refresh()}
          disabled={holds.status === 'loading'}
          style={{
            background: 'transparent',
            border: '1px solid var(--border)',
            borderRadius: 6,
            padding: '4px 10px',
            fontSize: 13
          }}
        >
          {holds.status === 'loading' ? 'Refreshing…' : 'Refresh'}
        </button>
      }
    >
      <ErrorBanner message={holds.error} />
      {holds.status === 'loading' && holds.items.length === 0 ? (
        <Loader />
      ) : holds.items.length === 0 ? (
        <div style={{ color: 'var(--muted)', fontSize: 14 }}>No active holds.</div>
      ) : (
        holds.items.map((h) => <HoldCard key={h.id} hold={h} onConfirmRelease={setTarget} />)
      )}

      <ConfirmDialog
        open={target !== null}
        title="Release this hold?"
        message={
          target
            ? `Releasing will return ${target.items
                .map((i) => `${i.quantity}× ${i.sku}`)
                .join(', ')} to inventory.`
            : ''
        }
        confirmLabel="Release"
        busy={holds.mutating}
        onCancel={() => setTarget(null)}
        onConfirm={async () => {
          if (!target) return;
          await release(target.id);
          setTarget(null);
        }}
      />
    </Card>
  );
}
