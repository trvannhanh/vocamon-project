import { useState, useEffect } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../../hooks/Auth/useAuth';
import { fetchPets } from '../../services/pet';
import { createPvpSession, joinPvpSession } from '../../services/pvp';
import { extractApiError } from '../../shared/errors';
import { AppendixPageFrame } from '../../shared/components/book-shell';

interface OwnedPet {
    id: number;
    petId: number;
    petName: string;
    petImageUrl?: string;
    level: number;
}

export default function PvpPetSelector() {
    const { t } = useTranslation('pvp');
    const navigate = useNavigate();
    const [searchParams] = useSearchParams();
    const mode = searchParams.get('mode') || 'create';
    const roomCode = searchParams.get('code') || '';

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
                    level: 1, // You could pull level from API if implemented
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
            if (mode === 'create') {
                const { sessionId, roomCode } = await createPvpSession(selected);
                navigate(`/pvp/arena/${sessionId}?code=${roomCode}`);
            } else if (mode === 'join') {
                const { sessionId } = await joinPvpSession(roomCode, selected);
                navigate(`/pvp/arena/${sessionId}`);
            } else {
                // mode === 'matchmaking': go to matchmaking screen
                navigate('/pvp/matchmaking', { state: { selectedPetIds: selected } });
            }
        } catch (err: unknown) {
            setError(extractApiError(err).message);
            setStarting(false);
        }
    };

    const pageTitle = mode === 'create'
        ? t('pet_selector.title_create')
        : mode === 'matchmaking'
            ? t('pet_selector.title_matchmaking')
            : t('pet_selector.title_join', { code: roomCode });
    const pageSubtitle = mode === 'matchmaking'
        ? t('pet_selector.subtitle_matchmaking')
        : t('pet_selector.subtitle_default');

    if (loading) {
        return (
            <AppendixPageFrame title={pageTitle} backPath="/pvp">
                <div className="ledger-box p-8 text-center font-pixel text-xs animate-pulse" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink-muted)' }}>
                    {t('pet_selector.loading')}
                </div>
            </AppendixPageFrame>
        );
    }

    return (
        <AppendixPageFrame title={pageTitle} subtitle={pageSubtitle} backPath="/pvp">
            <div className="max-w-xl mx-auto flex flex-col items-center gap-5 font-noto">
                {pets.length < 3 && (
                    <div
                        className="w-full p-3.5 border text-center font-pixel text-xs"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                    >
                        {t('pet_selector.min_pets_error')}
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
                        const slotRole = slotIndex === 0 ? t('pet_selector.slot_main_upper') : t('pet_selector.slot_support_upper', { num: slotIndex });
                        return (
                            <button
                                key={pet.id}
                                type="button"
                                onClick={() => toggleSelect(pet.id)}
                                className="relative ledger-box p-3.5 transition-all border-2 flex flex-col items-center gap-2"
                                style={{
                                    background: isSelected ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                                    borderColor: isSelected ? 'var(--ws-soul)' : 'var(--ws-border-soft)',
                                }}
                            >
                                {isSelected && (
                                    <div
                                        className="absolute top-2 right-2 px-1.5 py-0.5 font-pixel text-xs font-bold text-white"
                                        style={{ background: 'var(--ws-soul)' }}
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
                                <span className="font-pixel text-sm font-bold text-center" style={{ color: 'var(--ws-ink)' }}>
                                    {pet.petName}
                                </span>
                                <span className="text-xs px-1.5 py-0.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}>
                                    {t('pet_selector.level', { level: pet.level })}
                                </span>
                            </button>
                        );
                    })}
                </div>

                <div className="flex gap-2.5">
                    {[0, 1, 2].map(i => {
                        const filled = i < selected.length;
                        return (
                            <div
                                key={i}
                                className="min-w-24 h-9 border-2 px-3 flex items-center justify-center font-pixel text-xs font-bold"
                                style={{
                                    background: filled ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
                                    borderColor: filled ? 'var(--ws-soul)' : 'var(--ws-border-soft)',
                                    color: filled ? 'var(--ws-soul)' : 'var(--ws-ink-muted)',
                                }}
                            >
                                {i === 0 ? t('pet_selector.slot_main') : t('pet_selector.slot_support', { num: i })}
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
                            ? { background: 'var(--ws-soul)', borderColor: 'var(--ws-border)', color: 'var(--ws-text-on-soul)' }
                            : { background: 'var(--ws-paper-deep)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)', cursor: 'not-allowed' }
                    }
                >
                    {starting
                        ? t('pet_selector.preparing')
                        : selected.length === 3
                            ? mode === 'create'
                                ? t('pet_selector.btn_create')
                                : mode === 'matchmaking'
                                    ? t('pet_selector.btn_matchmaking')
                                    : t('pet_selector.btn_join')
                            : t('pet_selector.select_more', { count: 3 - selected.length })}
                </button>
            </div>
        </AppendixPageFrame>
    );
}
