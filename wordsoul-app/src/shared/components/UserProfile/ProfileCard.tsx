import React from 'react';
import { Link } from 'react-router-dom';
import { Award, Shield, Flame, UserCheck } from 'lucide-react';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulBadge } from '../soul-ui/SoulBadge';

const ProfileCard: React.FC = () => {
  const { user } = useAuth();

  return (
    <SoulCard
      variant="raised"
      notched
      padding="md"
      title="Hồ Sơ Nhà Huấn Luyện"
      subtitle="Thống kê tổng quan & cấp bậc tài khoản"
      action={
        <SoulBadge variant="b1" size="sm">
          Cấp {user?.level ?? 1}
        </SoulBadge>
      }
      footer={
        <Link to="/profile" className="w-full">
          <SoulButton variant="ghost" fullWidth size="sm">
            Xem chi tiết hồ sơ
          </SoulButton>
        </Link>
      }
    >
      {/* Avatar & Trainer Info */}
      <div className="flex items-center gap-4 mb-5 pb-4 border-b border-slate-800">
        <div className="w-14 h-14 shrink-0 border-2 border-slate-600 overflow-hidden bg-slate-950 pixel-frame-sunken">
          <img
            src={
              user?.avatarUrl ??
              'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778616/subtitute_jg49qb.jpg'
            }
            alt="avatar"
            className="w-full h-full object-cover pixel-art"
          />
        </div>
        <div className="min-w-0 flex-1">
          <h4 className="font-pixel text-base text-amber-300 truncate">
            {user?.username ?? 'Tập Sự'}
          </h4>
          <span className="text-xs text-slate-300 font-sans">
            Huấn luyện viên WordSoul
          </span>
        </div>
      </div>

      {/* 4 Core Stats Grid */}
      <div className="grid grid-cols-2 gap-3">
        <div className="p-3 bg-slate-950/70 border border-slate-800">
          <div className="flex items-center gap-1.5 text-xs text-slate-400 mb-1">
            <Award className="w-3.5 h-3.5 text-amber-400" />
            <span>Kinh nghiệm</span>
          </div>
          <div className="font-pixel text-base text-amber-300">
            {user?.totalXP?.toLocaleString() ?? 0}
          </div>
        </div>

        <div className="p-3 bg-slate-950/70 border border-slate-800">
          <div className="flex items-center gap-1.5 text-xs text-slate-400 mb-1">
            <Shield className="w-3.5 h-3.5 text-cyan-400" />
            <span>Tổng điểm (AP)</span>
          </div>
          <div className="font-pixel text-base text-cyan-300">
            {user?.totalAP?.toLocaleString() ?? 0}
          </div>
        </div>

        <div className="p-3 bg-slate-950/70 border border-slate-800">
          <div className="flex items-center gap-1.5 text-xs text-slate-400 mb-1">
            <UserCheck className="w-3.5 h-3.5 text-purple-400" />
            <span>Thú cưng</span>
          </div>
          <div className="font-pixel text-base text-purple-300">
            {user?.petCount ?? 0}
          </div>
        </div>

        <div className="p-3 bg-slate-950/70 border border-slate-800">
          <div className="flex items-center gap-1.5 text-xs text-slate-400 mb-1">
            <Flame className="w-3.5 h-3.5 text-amber-400" />
            <span>Chuỗi Streak</span>
          </div>
          <div className="font-pixel text-base text-amber-400">
            {user?.streakDays ?? 0} ngày
          </div>
        </div>
      </div>
    </SoulCard>
  );
};

export default ProfileCard;
