import { icons } from "./Icon";


interface StatCardProps {
  label: string;
  value: number;
}

const StatCard: React.FC<StatCardProps> = ({ label, value }) => (
  <div
    className="flex items-center gap-2.5 p-2 border"
    style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
  >
    <span className="shrink-0">{icons[label]}</span>
    <div className="min-w-0">
      <div className="text-sm font-pixel font-bold" style={{ color: 'var(--ws-ink)' }}>
        {value}
      </div>
      <div className="text-[11px] font-noto truncate" style={{ color: 'var(--ws-ink-muted)' }}>
        {label}
      </div>
    </div>
  </div>
);

export default StatCard;