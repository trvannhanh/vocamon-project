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
      className={`inline-flex items-center gap-0.5 md:gap-1 p-0.5 md:p-1 bg-[var(--ws-paper-back)] border-2 border-[var(--ws-border-color)] max-w-full ${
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
            className={`flex items-center justify-center gap-1 md:gap-2 px-2 md:px-3.5 py-1 md:py-1.5 min-h-[34px] md:min-h-[40px] font-pixel text-[11px] md:text-sm font-bold whitespace-nowrap transition-colors select-none cursor-pointer ${
              fullWidth ? 'flex-1' : ''
            } ${
              isActive
                ? 'bg-[var(--ws-paper)] text-[var(--ws-ink)] border-2 border-[var(--ws-border-color)] border-b-[3px] border-b-[var(--ws-amber)] shadow-[inset_1px_1px_0_rgba(255,255,255,0.4)]'
                : 'text-[var(--ws-ink-muted)] hover:text-[var(--ws-ink)] hover:bg-[var(--ws-paper-alt)] border-2 border-transparent'
            }`}
          >
            {tab.icon && <span className="hidden sm:inline-flex shrink-0">{tab.icon}</span>}
            <span>{tab.label}</span>
            {tab.badge !== undefined && (
              <span
                className={`px-1.5 py-0.5 text-[11px] font-mono tabular-nums ${
                  isActive
                    ? 'bg-[var(--ws-amber)] text-[var(--ws-amber-ink)] font-bold'
                    : 'bg-[var(--ws-paper-alt)] text-[var(--ws-ink-muted)] border border-[var(--ws-border-soft)]'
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
