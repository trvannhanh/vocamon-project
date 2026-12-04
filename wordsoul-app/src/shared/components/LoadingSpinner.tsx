import React from 'react';

const LoadingSpinner: React.FC = () => (
  <div
    className="fixed inset-0 desk-bg flex items-center justify-center z-50"
    role="status"
    aria-label="Loading"
  >
    <div className="double-ink px-6 py-5 flex items-center gap-3">
      <div
        className="w-6 h-6 border-2 border-t-transparent animate-spin"
        style={{ borderColor: 'var(--ws-soul)', borderTopColor: 'transparent' }}
      />
      <span className="font-pixel text-xs font-bold" style={{ color: 'var(--ws-ink)' }}>
        Loading...
      </span>
    </div>
  </div>
);

export default LoadingSpinner;