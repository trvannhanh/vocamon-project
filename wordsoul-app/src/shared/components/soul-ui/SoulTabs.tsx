import React from 'react';

export interface SoulTabItem {
  id: string;
  label: string;
  icon?: React.ReactNode;
  badge?: string | number;
}

export interface SoulTabsProps {
  tabs: SoulTabItem[];
  activeTab: string;
  onChange: (tabId: string) => void;
  fullWidth?: boolean;
  className?: string;
}

export const SoulTabs: React.FC<SoulTabsProps> = ({
  tabs,
  activeTab,
  onChange,
  fullWidth = false,
  className = '',
}) => {
  return (
    <div
      className={`inline-flex items-center gap-1.5 p-1 bg-[var(--ws-bg-elevated)] border-2 border-[var(--ws-border-color)] ${
        fullWidth ? 'flex w-full' : ''
      } ${className}`}
      role="tablist"
    >
      {tabs.map((tab) => {
        const isActive = tab.id === activeTab;
        return (
          <button
            key={tab.id}
            role="tab"
            aria-selected={isActive}
            type="button"
            onClick={() => onChange(tab.id)}
            className={`flex items-center justify-center gap-2 px-3 sm:px-4 py-1.5 font-pixel text-xs sm:text-sm transition-all select-none outline-none ${
              fullWidth ? 'flex-1' : ''
            } ${
              isActive
                ? 'bg-[var(--ws-bg-surface)] text-[var(--ws-text-primary)] border-2 border-[var(--ws-bevel-light)] border-b-amber-400 shadow-sm'
                : 'text-[var(--ws-text-secondary)] hover:text-[var(--ws-text-primary)] hover:bg-[var(--ws-bg-surface)]/50 border-2 border-transparent'
            }`}
          >
            {tab.icon && <span className="inline-flex shrink-0">{tab.icon}</span>}
            <span>{tab.label}</span>
            {tab.badge !== undefined && (
              <span
                className={`px-1.5 py-0.2 text-[10px] font-mono ${
                  isActive
                    ? 'bg-amber-400 text-black font-bold'
                    : 'bg-[var(--ws-bg-surface)] text-[var(--ws-text-secondary)] border border-[var(--ws-border-color)]'
                }`}
              >
                {tab.badge}
              </span>
            )}
          </button>
        );
      })}
    </div>
  );
};

export default SoulTabs;
