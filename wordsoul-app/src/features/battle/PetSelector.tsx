import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { setupArenaBattle } from '../../services/gym';
import { useAuth } from '../../hooks/Auth/useAuth';
import { fetchPets } from '../../services/pet';
import { extractApiError } from '../../shared/errors';
import { AppendixPageFrame } from '../../shared/components/book-shell';

interface OwnedPet {
    id: number;
    petId: number;
    petName: string;
    petImageUrl?: string;
    level: number;
}

export default function PetSelector() {
    const { gymId } = useParams<{ gymId: string }>();
    const navigate = useNavigate();
    const { user } = useAuth();
    const [pets, setPets] = useState<OwnedPet[]>([]);
    const [selected, setSelected] = useState<number[]>([]);
    const [loading, setLoading] = useState(true);
    const [starting, setStarting] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        if (!user) return;
        fetchPets({ isOwned: true })
            .then(data => {
                const mapped: OwnedPet[] = data.map(p => ({
                    id: p.id,
                    petId: p.id,
                    petName: p.name,
                    petImageUrl: p.imageUrl,
                    level: 1,
                }));
                setPets(mapped);
            })
            .catch((err: unknown) => setError(extractApiError(err).message))
            .finally(() => setLoading(false));
    }, [user]);

    const toggleSelect = (petId: number) => {
        setSelected(prev =>
            prev.includes(petId)
                ? prev.filter(id => id !== petId)
                : prev.length < 3
                    ? [...prev, petId]
                    : prev
        );
    };

    const handleStart = async () => {
        if (selected.length !== 3) return;
        setStarting(true);
        setError('');
        try {
            const sessionId = await setupArenaBattle(Number(gymId), selected);
            navigate(`/arena/${sessionId}`);
        } catch (err: unknown) {
            const appError = extractApiError(err);
            if (appError.code === 'ACTIVE_MATCH_EXISTS' && appError.activeMatchId) {
                setError(`${appError.message} Active match: #${appError.activeMatchId}.`);
            } else if (appError.code === 'ROOM_COOLDOWN_ACTIVE' && appError.availableAtUtc) {
                const availableAt = new Date(appError.availableAtUtc).toLocaleTimeString();
                setError(`${appError.message} Try again at ${availableAt}.`);
            } else {
                setError(appError.message);
            }
            setStarting(false);
        }
    };

    if (loading) {
        return (
            <AppendixPageFrame title="Chọn đội hình Hội Quán" backPath={`/gym/${gymId}`}>
                <div className="ledger-box p-8 text-center font-pixel text-xs animate-pulse" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink-muted)' }}>
                    Đang tải danh sách sinh vật...
                </div>
            </AppendixPageFrame>
        );
    }

    return (
        <AppendixPageFrame
            title="Chọn đội hình Hội Quán"
            subtitle="Chọn đúng 3 sinh vật để mang vào trận"
            backPath={`/gym/${gymId}`}
        >
            <div className="max-w-xl mx-auto flex flex-col items-center gap-5 font-noto">
                {pets.length < 3 && (
                    <div
                        className="w-full p-3.5 border text-center font-pixel text-xs"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                    >
                        Bạn cần ít nhất 3 sinh vật để bắt đầu trận đấu.
                    </div>
                )}

                {error && (
                    <div
                        className="w-full p-3.5 border text-center font-pixel text-xs"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                    >
                        {error}
                    </div>
                )}

                <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 w-full">
                    {pets.map(pet => {
                        const isSelected = selected.includes(pet.id);
                        const slotIndex = selected.indexOf(pet.id);
                        const slotRole = slotIndex === 0 ? 'CHÍNH' : `HỖ TRỢ ${slotIndex}`;
                        return (
                            <button
                                key={pet.id}
                                type="button"
                                onClick={() => toggleSelect(pet.id)}
                                className="relative ledger-box p-3.5 transition-all border-2 flex flex-col items-center gap-2"
                                style={{
                                    background: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                                    borderColor: isSelected ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                                }}
                            >
                                {isSelected && (
                                    <div
                                        className="absolute top-2 right-2 px-1.5 py-0.5 font-pixel text-[10px] font-bold text-white"
                                        style={{ background: 'var(--ws-amber)' }}
                                    >
                                        {slotRole}
                                    </div>
                                )}
                                {pet.petImageUrl ? (
                                    <img src={pet.petImageUrl} alt={pet.petName} className="w-16 h-16 object-contain pixel-art" />
                                ) : (
                                    <div className="w-16 h-16 border flex items-center justify-center text-2xl" style={{ borderColor: 'var(--ws-border-soft)' }}>
                                        🐾
                                    </div>
                                )}
                                <span className="font-display-serif text-xs font-bold text-center" style={{ color: 'var(--ws-ink)' }}>
                                    {pet.petName}
                                </span>
                                <span className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>Cấp {pet.level}</span>
                            </button>
                        );
                    })}
                </div>

                {/* Progress slots */}
                <div className="flex gap-2.5">
                    {[0, 1, 2].map(i => {
                        const filled = i < selected.length;
                        return (
                            <div
                                key={i}
                                className="min-w-24 h-9 border-2 px-3 flex items-center justify-center font-pixel text-xs font-bold"
                                style={{
                                    background: filled ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                                    borderColor: filled ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                                    color: filled ? 'var(--ws-amber)' : 'var(--ws-ink-muted)',
                                }}
                            >
                                {i === 0 ? 'Chính' : `Hỗ trợ ${i}`}
                            </div>
                        );
                    })}
                </div>

                <button
                    type="button"
                    onClick={handleStart}
                    disabled={selected.length !== 3 || starting || pets.length < 3}
                    className="w-full max-w-xs py-3 border font-pixel text-xs font-bold transition-opacity"
                    style={
                        selected.length === 3 && !starting
                            ? { background: 'var(--ws-amber)', borderColor: 'var(--ws-border)', color: '#ffffff' }
                            : { background: 'var(--ws-paper-deep)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)', cursor: 'not-allowed' }
                    }
                >
                    {starting ? 'Đang chuẩn bị trận đấu...' : selected.length === 3 ? 'Bắt đầu trận đấu' : `Chọn thêm ${3 - selected.length}`}
                </button>
            </div>
        </AppendixPageFrame>
    );
}
