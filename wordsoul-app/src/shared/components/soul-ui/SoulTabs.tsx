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
      className={`inline-flex items-center gap-1.5 p-1.5 bg-slate-950/80 border-2 border-slate-800 ${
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
            className={`flex items-center justify-center gap-2 px-3 sm:px-4 py-2 font-pixel text-xs sm:text-sm transition-all select-none outline-none ${
              fullWidth ? 'flex-1' : ''
            } ${
              isActive
                ? 'bg-slate-800 text-amber-300 border-2 border-[#5b729f] border-b-amber-400 shadow-[inset_0_1px_0_0_rgba(255,255,255,0.2)]'
                : 'text-slate-400 hover:text-slate-200 hover:bg-slate-900 border-2 border-transparent'
            }`}
          >
            {tab.icon && <span className="inline-flex shrink-0">{tab.icon}</span>}
            <span>{tab.label}</span>
            {tab.badge !== undefined && (
              <span
                className={`px-1.5 py-0.2 text-[10px] font-mono rounded-none ${
                  isActive
                    ? 'bg-amber-400 text-black font-bold'
                    : 'bg-slate-800 text-slate-300'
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
