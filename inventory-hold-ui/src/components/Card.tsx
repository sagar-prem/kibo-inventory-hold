import { PropsWithChildren, ReactNode } from 'react';

export function Card({ title, action, children }: PropsWithChildren<{ title: string; action?: ReactNode }>) {
  return (
    <section
      style={{
        background: 'var(--card)',
        border: '1px solid var(--border)',
        borderRadius: 8,
        padding: 16
      }}
    >
      <header style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
        <h2 style={{ margin: 0, fontSize: 16 }}>{title}</h2>
        {action}
      </header>
      {children}
    </section>
  );
}
