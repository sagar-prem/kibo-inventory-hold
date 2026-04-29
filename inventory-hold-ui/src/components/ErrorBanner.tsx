interface Props {
  message?: string;
  onDismiss?: () => void;
}

export function ErrorBanner({ message, onDismiss }: Props) {
  if (!message) return null;
  return (
    <div
      style={{
        background: '#fef2f2',
        border: '1px solid #fecaca',
        color: 'var(--danger)',
        padding: '8px 12px',
        borderRadius: 6,
        marginBottom: 12,
        display: 'flex',
        justifyContent: 'space-between',
        alignItems: 'center',
        fontSize: 14
      }}
    >
      <span>{message}</span>
      {onDismiss && (
        <button
          onClick={onDismiss}
          style={{
            background: 'transparent',
            border: 'none',
            color: 'var(--danger)',
            fontWeight: 600
          }}
        >
          ×
        </button>
      )}
    </div>
  );
}
