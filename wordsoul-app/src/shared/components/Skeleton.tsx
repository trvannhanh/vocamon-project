import React from 'react';

const Skeleton: React.FC<{ type: 'cards' | 'bar' }> = ({ type }) => {
  if (type === 'cards') {
    return (
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
        {Array.from({ length: 8 }).map((_, i) => (
          <div
            key={i}
            className="specimen-mount p-3.5 animate-pulse space-y-2.5"
            aria-hidden="true"
          >
            <div
              className="h-28 w-full border"
              style={{
                backgroundColor: 'var(--ws-paper-back)',
                borderColor: 'var(--ws-border-soft)',
              }}
            />
            <div
              className="h-4 w-3/4"
              style={{ backgroundColor: 'var(--ws-paper-stack)' }}
            />
            <div
              className="h-3 w-1/2"
              style={{ backgroundColor: 'var(--ws-paper-back)' }}
            />
          </div>
        ))}
      </div>
    );
  }
  if (type === 'bar') {
    return (
      <div
        className="w-full ledger-box p-3 space-y-2.5"
        aria-hidden="true"
      >
        {Array.from({ length: 6 }).map((_, i) => (
          <div
            key={i}
            className="animate-pulse h-12 border"
            style={{
              backgroundColor: 'var(--ws-paper-back)',
              borderColor: 'var(--ws-border-soft)',
            }}
          />
        ))}
      </div>
    );
  }
  return null;
};

export default Skeleton;