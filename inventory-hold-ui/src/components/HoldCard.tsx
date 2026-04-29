import { useEffect, useState } from 'react';
import { Hold } from '../types/hold';
import { useStore } from '../state/store';

interface Props {
  hold: Hold;
  onConfirmRelease: (hold: Hold) => void;
}

function formatRemaining(seconds: number): string {
  if (seconds <= 0) return '00:00';
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
}

export function HoldCard({ hold, onConfirmRelease }: Props) {
  const mutating = useStore((s) => s.holds.mutating);
  const expiresAtMs = new Date(hold.expiresAt).getTime();
  const [now, setNow] = useState(Date.now());

  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(t);
  }, []);

  const secondsRemaining = Math.max(0, Math.floor((expiresAtMs - now) / 1000));
  const isExpired = hold.status === 'Expired' || (hold.status === 'Active' && secondsRemaining === 0);
  const status: Hold['status'] = isExpired ? 'Expired' : hold.status;

  const badgeColor =
    status === 'Active' ? 'var(--success)' : status === 'Released' ? 'var(--muted)' : 'var(--warning)';

  return (
    <div
      style={{
        border: '1px solid var(--border)',
        borderRadius: 8,
        padding: 12,
        marginBottom: 10,
        background: '#fff'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12 }}>
        <div>
          <div style={{ fontFamily: 'monospace', fontSize: 13, color: 'var(--muted)' }}>{hold.id}</div>
          <div style={{ marginTop: 4, fontSize: 14 }}>
            {hold.items.map((i) => `${i.sku} × ${i.quantity}`).join(', ')}
          </div>
        </div>
        <span
          style={{
            background: badgeColor,
            color: '#fff',
            borderRadius: 999,
            padding: '2px 10px',
            fontSize: 12,
            fontWeight: 600
          }}
        >
          {status}
        </span>
      </div>

      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 10 }}>
        <div style={{ fontSize: 13, color: 'var(--muted)' }}>
          {status === 'Active' ? `Expires in ${formatRemaining(secondsRemaining)}` : `Expired/closed`}
        </div>
        <button
          onClick={() => onConfirmRelease(hold)}
          disabled={mutating || status !== 'Active'}
          style={{
            background: status === 'Active' ? 'var(--danger)' : 'var(--border)',
            color: '#fff',
            border: 'none',
            borderRadius: 6,
            padding: '6px 12px',
            fontSize: 13
          }}
        >
          Release
        </button>
      </div>
    </div>
  );
}
