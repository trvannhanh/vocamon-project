import { useLocation, useNavigate } from 'react-router-dom';
import type { BattleEndedDto } from './types';

export default function PvpBattleResult() {
    const navigate = useNavigate();
    const location = useLocation();

    // Result passed via navigate state
    const result: BattleEndedDto | undefined = location.state?.result;

    if (!result) {
        return (
            <div className="min-h-screen desk-bg flex items-center justify-center p-4 font-pixel">
                <div className="double-ink rounded-lg p-7 text-center max-w-sm w-full space-y-4">
                    <p style={{ color: 'var(--ws-ink)' }}>Không tìm thấy kết quả trận đấu.</p>
                    <button
                        onClick={() => navigate('/pvp')}
                        className="desk-tool px-4 py-2 rounded font-pixel text-xs font-bold cursor-pointer"
                    >
                        ← Quay lại Sảnh đấu
                    </button>
                </div>
            </div>
        );
    }

    const {
        p1Won,
        isDraw,
        p1TotalScore,
        p2TotalScore,
        p1CorrectCount,
        totalRounds,
        eloResult
    } = result;

    const accentColor = isDraw ? 'var(--ws-soul)' : p1Won ? 'var(--ws-emerald)' : 'var(--ws-crimson)';

    return (
        <div className="min-h-screen desk-bg flex flex-col items-center justify-center py-8 px-4">
            <div className="double-ink w-full max-w-md rounded-lg p-7 sm:p-8 text-center">
                {/* Title */}
                <h1 className="font-press text-2xl sm:text-3xl mb-2" style={{ color: accentColor }}>
                    {isDraw ? 'HÒA TRẬN' : p1Won ? 'CHIẾN THẮNG' : 'THẤT BẠI'}
                </h1>
                <p className="font-noto text-sm mb-6" style={{ color: 'var(--ws-ink-muted)' }}>
                    {isDraw
                        ? 'Hai bên đạt điểm số ngang nhau.'
                        : p1Won
                            ? 'Trận đấu hoàn tất với ưu thế điểm số.'
                            : 'Ghi nhận kinh nghiệm cho lượt đấu tiếp theo.'}
                </p>

                {/* ELO Rating Changes card */}
                {eloResult && (
                    <div className="ledger-box mb-6 p-4 rounded border flex justify-around items-center">
                        <div className="text-center">
                            <p className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-ink-muted)' }}>ĐIỂM ELO</p>
                            <p className="font-press text-lg" style={{ color: 'var(--ws-brass)' }}>{eloResult.newRating}</p>
                            <p
                                className="font-pixel text-xs font-bold mt-1"
                                style={{ color: eloResult.ratingChange >= 0 ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}
                            >
                                {eloResult.ratingChange >= 0 ? '+' : ''}{eloResult.ratingChange}
                            </p>
                        </div>

                        <div className="w-px h-12" style={{ backgroundColor: 'var(--ws-border-soft)' }} />

                        <div className="text-center">
                            <p className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-ink-muted)' }}>HẠNG</p>
                            <p
                                className="font-press text-xs px-2.5 py-1 rounded border inline-block"
                                style={{
                                    backgroundColor: 'var(--ws-paper)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-ink)',
                                }}
                            >
                                {eloResult.newTier}
                            </p>
                            {eloResult.oldTier !== eloResult.newTier && (
                                <p className="font-pixel text-[10px] font-bold animate-pulse mt-2" style={{ color: 'var(--ws-emerald)' }}>
                                    THĂNG HẠNG
                                </p>
                            )}
                        </div>
                    </div>
                )}

                {/* Score vs Score */}
                <div className="ledger-box rounded p-4 flex items-center justify-center gap-6 mb-6">
                    <div className="text-right">
                        <div className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-soul)' }}>BẠN</div>
                        <div className="font-press text-xl" style={{ color: 'var(--ws-soul)' }}>{p1TotalScore}</div>
                    </div>
                    <div className="font-pixel text-base" style={{ color: 'var(--ws-ink-muted)' }}>VS</div>
                    <div className="text-left">
                        <div className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-crimson)' }}>ĐỐI THỦ</div>
                        <div className="font-press text-xl" style={{ color: 'var(--ws-crimson)' }}>{p2TotalScore}</div>
                    </div>
                </div>

                {/* Stats */}
                <div className="grid grid-cols-2 gap-3 mb-6">
                    <div className="ledger-box rounded p-3">
                        <p className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-ink-muted)' }}>ĐỘ CHÍNH XÁC</p>
                        <p className="font-press text-sm" style={{ color: 'var(--ws-ink)' }}>
                            {totalRounds > 0 ? Math.round((p1CorrectCount / totalRounds) * 100) : 0}%
                        </p>
                    </div>
                    <div className="ledger-box rounded p-3">
                        <p className="font-pixel text-[10px] mb-1" style={{ color: 'var(--ws-ink-muted)' }}>TRẢ LỜI ĐÚNG</p>
                        <p className="font-press text-sm" style={{ color: 'var(--ws-ink)' }}>
                            {p1CorrectCount}/{totalRounds}
                        </p>
                    </div>
                </div>

                {/* Actions */}
                <div className="flex flex-col gap-3">
                    <button
                        onClick={() => navigate('/pvp')}
                        className="w-full py-3.5 rounded border-2 font-press text-xs transition-opacity hover:opacity-90 cursor-pointer"
                        style={
                            p1Won
                                ? {
                                    backgroundColor: 'var(--ws-soul)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-text-on-soul)',
                                }
                                : {
                                    backgroundColor: 'var(--ws-paper-alt)',
                                    borderColor: 'var(--ws-border)',
                                    color: 'var(--ws-ink)',
                                }
                        }
                    >
                        VỀ SẢNH ĐẤU
                    </button>
                    <button
                        onClick={() => navigate('/home')}
                        className="desk-tool w-full py-3 rounded font-pixel text-xs font-bold cursor-pointer"
                    >
                        TRANG CHỦ SỔ TAY
                    </button>
                </div>
            </div>
        </div>
    );
}
