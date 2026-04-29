export function Loader({ label = 'Loading…' }: { label?: string }) {
  return <div style={{ color: 'var(--muted)', fontSize: 14, padding: '8px 0' }}>{label}</div>;
}
