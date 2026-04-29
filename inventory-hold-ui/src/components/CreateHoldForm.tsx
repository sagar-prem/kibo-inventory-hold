import { useState } from 'react';
import { useStore } from '../state/store';
import { Card } from './Card';
import { ErrorBanner } from './ErrorBanner';

interface Line {
  sku: string;
  quantity: number;
}

export function CreateHoldForm() {
  const inventory = useStore((s) => s.inventory.items);
  const mutating = useStore((s) => s.holds.mutating);
  const mutationError = useStore((s) => s.holds.mutationError);
  const createHold = useStore((s) => s.createHold);

  const firstSku = inventory[0]?.sku ?? '';
  const [lines, setLines] = useState<Line[]>([{ sku: firstSku, quantity: 1 }]);
  const [ttl, setTtl] = useState<number | ''>('');

  if (lines[0].sku === '' && firstSku !== '') {
    setLines([{ sku: firstSku, quantity: 1 }]);
  }

  const updateLine = (idx: number, patch: Partial<Line>) =>
    setLines((prev) => prev.map((l, i) => (i === idx ? { ...l, ...patch } : l)));

  const addLine = () => setLines((prev) => [...prev, { sku: firstSku, quantity: 1 }]);
  const removeLine = (idx: number) =>
    setLines((prev) => (prev.length === 1 ? prev : prev.filter((_, i) => i !== idx)));

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const cleaned = lines
      .filter((l) => l.sku && l.quantity > 0)
      .map((l) => ({ sku: l.sku, quantity: Number(l.quantity) }));
    if (cleaned.length === 0) return;
    const ok = await createHold({
      items: cleaned,
      ttlMinutes: typeof ttl === 'number' && ttl > 0 ? ttl : undefined
    });
    if (ok) setLines([{ sku: firstSku, quantity: 1 }]);
  };

  return (
    <Card title="Create Hold">
      <ErrorBanner message={mutationError} />
      <form onSubmit={onSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
        {lines.map((line, idx) => (
          <div key={idx} style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <select
              value={line.sku}
              onChange={(e) => updateLine(idx, { sku: e.target.value })}
              style={{ flex: 2, padding: 6, border: '1px solid var(--border)', borderRadius: 6 }}
            >
              {inventory.map((it) => (
                <option key={it.sku} value={it.sku}>
                  {it.sku} — {it.name} ({it.availableQty})
                </option>
              ))}
              {inventory.length === 0 && <option value="">No inventory loaded</option>}
            </select>
            <input
              type="number"
              min={1}
              value={line.quantity}
              onChange={(e) => updateLine(idx, { quantity: Number(e.target.value) })}
              style={{ width: 80, padding: 6, border: '1px solid var(--border)', borderRadius: 6 }}
            />
            <button
              type="button"
              onClick={() => removeLine(idx)}
              disabled={lines.length === 1}
              style={{
                background: 'transparent',
                border: '1px solid var(--border)',
                borderRadius: 6,
                padding: '4px 10px'
              }}
            >
              −
            </button>
          </div>
        ))}

        <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
          <button
            type="button"
            onClick={addLine}
            style={{
              background: 'transparent',
              border: '1px solid var(--border)',
              borderRadius: 6,
              padding: '4px 12px'
            }}
          >
            + Add line
          </button>
          <label style={{ marginLeft: 'auto', fontSize: 13, color: 'var(--muted)' }}>
            TTL (min):{' '}
            <input
              type="number"
              min={1}
              max={60}
              value={ttl}
              onChange={(e) => setTtl(e.target.value === '' ? '' : Number(e.target.value))}
              placeholder="default"
              style={{ width: 70, padding: 4, border: '1px solid var(--border)', borderRadius: 6 }}
            />
          </label>
        </div>

        <button
          type="submit"
          disabled={mutating || inventory.length === 0}
          style={{
            background: 'var(--primary)',
            color: '#fff',
            border: 'none',
            borderRadius: 6,
            padding: '8px 14px',
            fontWeight: 600,
            alignSelf: 'flex-start'
          }}
        >
          {mutating ? 'Placing hold…' : 'Place hold'}
        </button>
      </form>
    </Card>
  );
}
