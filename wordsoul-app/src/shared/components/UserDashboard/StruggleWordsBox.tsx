import React from 'react';
import { CheckCircle2, Swords } from 'lucide-react';
import type { StruggleWordDto } from '../../../types/UserDto';
import { SoulCard } from '../soul-ui/SoulCard';
import { SoulButton } from '../soul-ui/SoulButton';
import { SoulBadge } from '../soul-ui/SoulBadge';

interface StruggleWordsBoxProps {
  struggleWords: StruggleWordDto[];
  onCreateReviewSession?: () => void;
}

const StruggleWordsBox: React.FC<StruggleWordsBoxProps> = ({
  struggleWords,
  onCreateReviewSession,
}) => {
  if (!struggleWords || struggleWords.length === 0) {
    return (
      <SoulCard variant="raised" padding="md" className="text-center">
        <div className="flex flex-col items-center py-4">
          <CheckCircle2 className="w-10 h-10 text-emerald-400 mb-2" strokeWidth={2.5} />
          <h4 className="font-pixel text-base text-emerald-300">Không Có Từ Vựng Yếu</h4>
          <p className="font-sans text-xs text-slate-300 mt-1 max-w-sm">
            Tuyệt vời! Bạn đã trả lời đúng tất cả các từ vựng đã học. Hãy tiếp tục duy trì phong độ này nhé!
          </p>
        </div>
      </SoulCard>
    );
  }

  // Chỉ hiển thị tối đa 5 từ yếu nhất
  const displayedWords = struggleWords.slice(0, 5);

  return (
    <SoulCard
      variant="raised"
      notched
      padding="md"
      title="Từ Vựng Cần Rèn Luyện"
      subtitle="Danh sách các từ có tỷ lệ trả lời sai cần ưu tiên ôn tập"
      action={<SoulBadge variant="struggle">Top {displayedWords.length}</SoulBadge>}
      footer={
        onCreateReviewSession && (
          <div className="w-full">
            <SoulButton
              variant="danger"
              size="md"
              fullWidth
              onClick={onCreateReviewSession}
              leftIcon={<Swords className="w-4 h-4 text-white" strokeWidth={2.5} />}
            >
              Rèn Luyện Từ Yếu Ngay
            </SoulButton>
          </div>
        )
      }
    >
      <div className="space-y-2.5 max-h-64 overflow-y-auto pr-1">
        {displayedWords.map((item, index) => (
          <div
            key={`${item.vocabularyId}-${index}`}
            className="flex items-center justify-between p-3 bg-slate-950/80 border border-slate-800 hover:border-red-600/70 transition-colors"
          >
            <div className="min-w-0 pr-3">
              <span className="font-pixel text-sm text-cyan-300 block truncate">
                {item.word}
              </span>
              <span className="font-sans text-xs text-slate-300 block mt-0.5 truncate">
                {item.meaning}
              </span>
            </div>

            <div className="shrink-0">
              <span className="inline-flex items-center gap-1 px-2 py-0.5 bg-red-950/50 border border-red-700 text-red-300 font-pixel text-xs">
                <span>Sai:</span>
                <span className="font-bold text-red-400 font-mono">{item.wrongCount}</span>
              </span>
            </div>
          </div>
        ))}
      </div>
    </SoulCard>
  );
};

export default StruggleWordsBox;
