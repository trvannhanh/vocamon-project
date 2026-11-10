import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Flame, BookOpen, Utensils, ArrowRight } from 'lucide-react';
import { useAuth } from '../../../hooks/Auth/useAuth';
import { fetchPetDetailById } from '../../../services/pet';
import { typeBackgrounds, type PetDetailDto } from '../../../types/PetDto';
import type { UserProgressDto } from '../../../types/UserDto';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulBadge } from '../soul-ui/SoulBadge';

interface ReviewBoxProps {
  progress: UserProgressDto | null;
  loading: boolean;
  onCreateReviewSession: () => void;
}

const ReviewBox: React.FC<ReviewBoxProps> = ({ progress, loading, onCreateReviewSession }) => {
  const { user } = useAuth();
  const [pet, setPet] = useState<PetDetailDto | null>(null);
  const [petLoading, setPetLoading] = useState<boolean>(false);
  const [imgSrc, setImgSrc] = useState<string>('');

  useEffect(() => {
    const loadActivePet = async () => {
      if (user?.petActiveId) {
        setPetLoading(true);
        try {
          const petData = await fetchPetDetailById(user.petActiveId);
          setPet(petData);
          setImgSrc(
            `https://img.pokemondb.net/sprites/black-white/anim/normal/${petData.name.toLowerCase()}.gif`
          );
        } catch (error) {
          console.error('Failed to load active pet for ReviewBox:', error);
        } finally {
          setPetLoading(false);
        }
      } else {
        setPet(null);
      }
    };
    loadActivePet();
  }, [user?.petActiveId]);

  const hasReviewWords = progress && progress.reviewWordCount > 0;

  return (
    <SoulCard
      variant="raised"
      notched
      padding="lg"
      className="relative overflow-hidden"
    >
      {/* Ambient background glow */}
      <div className="absolute -top-12 -right-12 w-48 h-48 rounded-full bg-cyan-500/10 blur-3xl pointer-events-none" />

      {/* Header status bar */}
      <div className="flex items-center justify-between gap-3 mb-6 pb-4 border-b border-slate-700/60">
        <div className="flex items-center gap-2">
          <span className="w-2.5 h-2.5 bg-emerald-400 animate-pulse" />
          <span className="font-pixel text-xs text-amber-300 uppercase tracking-wider">
            Command Center • Trung Tâm Huấn Luyện
          </span>
        </div>
        {user?.streakDays && user.streakDays > 0 ? (
          <SoulBadge variant="streak" size="sm">
            Streak {user.streakDays} ngày
          </SoulBadge>
        ) : (
          <SoulBadge variant="soul" size="sm">
            Sẵn sàng rèn luyện
          </SoulBadge>
        )}
      </div>

      {/* Pet Companion Section */}
      {petLoading ? (
        <div className="flex justify-center items-center h-28 mb-6 animate-pulse">
          <span className="font-pixel text-xs text-amber-300">Đang triệu hồi đồng hành...</span>
        </div>
      ) : pet ? (
        <div className="flex flex-col sm:flex-row items-center gap-5 p-4 bg-slate-900/70 border border-slate-700/80 mb-6 pixel-notched">
          {/* Pet Sprite Box */}
          <div
            className={`w-20 h-20 shrink-0 border-2 border-slate-600 flex items-center justify-center overflow-hidden bg-cover bg-center ${
              typeBackgrounds[pet.type] || 'bg-slate-950'
            }`}
          >
            <img
              src={imgSrc}
              alt={pet.name}
              className="w-16 h-16 object-contain pixel-art transform hover:scale-115 transition-transform"
              style={{ imageRendering: 'pixelated' }}
              onError={() => {
                if (imgSrc !== pet.imageUrl) setImgSrc(pet.imageUrl);
              }}
            />
          </div>

          {/* Pet Info */}
          <div className="flex-1 min-w-0 text-center sm:text-left w-full">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <h4 className="font-pixel text-base sm:text-lg text-amber-300 truncate">
                {pet.name.toUpperCase()}
              </h4>
              <SoulBadge variant="b1" size="sm">
                LV. {pet.level ?? 1}
              </SoulBadge>
            </div>

            {/* EXP Bar */}
            <div className="mt-2.5">
              <div className="flex justify-between text-[11px] font-mono text-slate-300 mb-1">
                <span>Kinh nghiệm pet</span>
                <span className="text-amber-400 font-bold">{pet.experience ?? 0} / 100 EXP</span>
              </div>
              <div className="pixel-bar-track h-3.5">
                <div
                  className="pixel-bar-fill-exp"
                  style={{ width: `${Math.min(100, Math.max(0, pet.experience ?? 0))}%` }}
                />
              </div>
            </div>
          </div>
        </div>
      ) : (
        <div className="flex flex-col items-center p-4 bg-slate-900/50 border border-slate-800 mb-6 text-center">
          <img
            src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1756453095/boy_c1k3lt.gif"
            alt="Trainer"
            className="w-14 h-14 object-cover pixel-art mb-2"
          />
          <p className="font-sans text-xs text-slate-300 mb-3">
            Bạn chưa chọn thú cưng đồng hành theo để cùng tích lũy kinh nghiệm.
          </p>
          <Link to="/pets">
            <SoulButton size="sm" variant="soul" rightIcon={<ArrowRight className="w-3.5 h-3.5" />}>
              Chọn thú cưng ngay
            </SoulButton>
          </Link>
        </div>
      )}

      {/* Review Call To Action */}
      <div className="text-center pt-2">
        {hasReviewWords ? (
          <div className="space-y-4">
            <div className="p-3 bg-amber-950/30 border border-amber-600/50 text-amber-200">
              <p className="font-sans text-sm sm:text-base leading-relaxed">
                {pet ? (
                  <span>
                    Bạn có <strong className="font-pixel text-amber-400 text-base">{progress?.reviewWordCount}</strong> từ cần ôn tập để cho <strong>{pet.name}</strong> ăn!
                  </span>
                ) : (
                  <span>
                    Bạn có <strong className="font-pixel text-amber-400 text-base">{progress?.reviewWordCount}</strong> từ cần ôn tập hôm nay!
                  </span>
                )}
                {progress?.nextReviewTime && (
                  <span className="block text-xs text-slate-300 font-mono mt-1">
                    (Phiên ôn tập tiếp theo: {new Date(progress.nextReviewTime).toLocaleTimeString()})
                  </span>
                )}
              </p>
            </div>

            <div className="flex justify-center pt-2">
              <SoulButton
                variant="amber"
                size="lg"
                isLoading={loading}
                onClick={onCreateReviewSession}
                leftIcon={pet ? <Utensils className="w-5 h-5 fill-amber-950 text-amber-950" strokeWidth={2.5} /> : <Flame className="w-5 h-5 fill-amber-950 text-amber-950" strokeWidth={2.5} />}
              >
                {pet ? 'Cho ăn (Ôn tập ngay)' : 'Bắt đầu ôn tập'}
              </SoulButton>
            </div>
          </div>
        ) : (
          <div className="space-y-4">
            <div className="p-3 bg-slate-900/60 border border-slate-700/80 text-slate-200">
              <p className="font-sans text-sm sm:text-base leading-relaxed">
                {pet ? (
                  <span>
                    <strong>{pet.name}</strong> đã no bụng và tràn đầy năng lượng! Hãy khám phá thêm bộ từ mới để cùng nhau tiến hóa! 🌟
                  </span>
                ) : (
                  <span>Hành trình của bạn đã sẵn sàng, hãy chọn một bộ từ vựng mới để tiếp tục khám phá!</span>
                )}
              </p>
            </div>

            <div className="flex justify-center pt-2">
              <Link to="/vocabularySet">
                <SoulButton
                  variant="soul"
                  size="lg"
                  leftIcon={<BookOpen className="w-5 h-5 text-black" strokeWidth={2.5} />}
                >
                  Khám phá bộ từ mới
                </SoulButton>
              </Link>
            </div>
          </div>
        )}
      </div>
    </SoulCard>
  );
};

export default ReviewBox;
