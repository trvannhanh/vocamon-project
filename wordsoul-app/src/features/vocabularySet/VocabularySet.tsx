import { useEffect, useState } from 'react';
import { useDebounce } from 'use-debounce';
import { useTranslation } from 'react-i18next';
import { deleteVocabularySet, fetchGroupedVocabularySets, fetchUserVocabularySets, fetchVocabularySets } from '../../services/vocabularySet';
import Card from '../../shared/components/Card';
import Skeleton from '../../shared/components/Skeleton';
import { useNavigate } from 'react-router-dom';
import type { VocabularySetDto } from '../../types/VocabularySetDto';
import { useAuth } from '../../hooks/Auth/useAuth';
import WorldMap, { HOTSPOTS } from './WorldMap';
import RecommendedSetsBox from '../../shared/components/UserDashboard/RecommendedSetsBox';
import { getUserProgress } from '../../services/user';
import type { RecommendedSetDto } from '../../types/UserDto';
import { BOOK_CHAPTERS, BookSpread } from '../../shared/components/book-shell';
import { Plus, Search, X } from 'lucide-react';

const Spinner = () => (
    <div className="absolute right-2 top-1/2 -translate-y-1/2">
        <svg className="animate-spin h-5 w-5 sm:h-6 sm:w-6 text-blue-500" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
            <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
            <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
        </svg>
    </div>
);

// Horizontal fade-in slider — flex layout, always-visible nav buttons
const CardSlider = ({ items, onDelete, prefixSlot, currentUserId }: {
    items: VocabularySetDto[];
    onDelete?: (id: number) => void;
    prefixSlot?: React.ReactNode;
    currentUserId?: number;
}) => {
    return (
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 items-stretch">
            {prefixSlot}
            {items.map((item) => (
                <div key={item.id} className="h-full">
                    <Card
                        title={item.title}
                        description={item.description || 'Không có mô tả'}
                        theme={item.theme}
                        difficultyLevel={item.difficultyLevel}
                        image={item.imageUrl || ''}
                        vocabularySetid={item.id}
                        isPublic={item.isPublic}
                        isOwned={item.isOwned}
                        createdByUsername={item.createdByUsername || 'Unknown'}
                        onDelete={
                            onDelete && item.createdById != null && item.createdById === currentUserId
                                ? () => onDelete(item.id)
                                : undefined
                        }
                    />
                </div>
            ))}
        </div>
    );
};

// Label map for themes
const THEME_LABELS: Record<string, string> = {
    DailyLife: 'Đời sống hằng ngày', Nature: 'Thiên Nhiên, cây cỏ, động vật', Food: 'Ẩm thực & Nấu ăn',
    Weather: 'Thời tiết', Technology: 'Công nghệ, điện tử', Travel: 'Địa lý, du lịch',
    Health: 'Sức khỏe, y tế', Sports: 'Thể thao', Business: 'Kinh doanh, công nghiệp, tài chính',
    Science: 'Khoa học', Art: 'Nghệ thuật', Communication: 'Giao tiếp, mạng lưới xã hội',
    Mystery: 'Bí ẩn, tâm linh, truyền thuyết', Dark: 'Góc tối xã hội', Academic: 'Học thuật, chuyên ngành',
    Challenge: 'Luyện thi, từ vựng khó', TrapWords: 'Từ dễ gây nhầm lẫn', System: 'Hệ thống vĩ mô, chính trị, luật lệ cổ đại',
    Custom: 'Khác',
};

const VocabularySetsPage = () => {
    const { t } = useTranslation(['vocabulary', 'common']);
    const { user } = useAuth();
    const navigate = useNavigate();

    const [tierSets, setTierSets] = useState<Record<string, VocabularySetDto[]>>({});
    const [mySets, setMySets] = useState<VocabularySetDto[]>([]);
    const [refreshKey, setRefreshKey] = useState(0);
    const [mySetFilter, setMySetFilter] = useState<'all' | 'owned'>('all');
    const [recommendedSets, setRecommendedSets] = useState<RecommendedSetDto[]>([]);

    useEffect(() => {
        if (!user) {
            setRecommendedSets([]);
            return;
        }
        const fetchRecommended = async () => {
            try {
                const data = await getUserProgress();
                setRecommendedSets(data.recommendedSets || []);
            } catch (err) {
                console.error("Failed to load recommended sets:", err);
            }
        };
        fetchRecommended();
    }, [user, refreshKey]);

    const handleDeleteSet = async (id: number) => {
        try {
            await deleteVocabularySet(id);
            setMySets(prev => prev.filter(s => s.id !== id));
            setTierSets(prev => {
                const updated: Record<string, VocabularySetDto[]> = {};
                for (const key of Object.keys(prev)) updated[key] = prev[key].filter(s => s.id !== id);
                return updated;
            });
            // Signal other tabs/windows to refresh
            localStorage.setItem('vocabSetListDirty', Date.now().toString());
        } catch { /* silently fail */ }
    };

    const [activeTheme, setActiveTheme] = useState<string | null>(null);
    const [themeSets, setThemeSets] = useState<VocabularySetDto[]>([]);
    const [themeLoading, setThemeLoading] = useState(false);

    const [searchTitle, setSearchTitle] = useState('');
    const [debouncedSearchTitle] = useDebounce(searchTitle, 500);
    const [loading, setLoading] = useState(true);
    const [isSearching, setIsSearching] = useState(false);
    const [error, setError] = useState<string | null>(null);

    // Load list-view data
    useEffect(() => {
        const loadListData = async () => {
            setIsSearching(true);
            try {
                // Sử dụng API gom nhóm (Grouped API) để giải quyết lỗi N+1
                const groupedData = await fetchGroupedVocabularySets(debouncedSearchTitle, 6);
                setTierSets(groupedData);

                // Fetch user specific sets if logged in (this request uses Authorization automatically)
                if (user) {
                    const mySetsData = await fetchUserVocabularySets(debouncedSearchTitle, undefined, undefined, undefined, true);
                    setMySets(mySetsData);
                } else {
                    setMySets([]);
                }
            } catch (err) {
                setError(err instanceof Error ? err.message : 'Lỗi tải dữ liệu');
            } finally {
                setIsSearching(false);
                setLoading(false);
            }
        };
        loadListData();
    }, [debouncedSearchTitle, user, refreshKey]);

    // Listen for external "dirty" signal (after create / delete from other pages)
    useEffect(() => {
        const onStorage = (e: StorageEvent) => {
            if (e.key === 'vocabSetListDirty') setRefreshKey(k => k + 1);
        };
        window.addEventListener('storage', onStorage);
        return () => window.removeEventListener('storage', onStorage);
    }, []);

    // Load map-view theme sets when activeTheme changes
    useEffect(() => {
        if (!activeTheme) { setThemeSets([]); return; }
        const load = async () => {
            setThemeLoading(true);
            try {
                const data = await fetchVocabularySets(debouncedSearchTitle, activeTheme, undefined, undefined);
                setThemeSets(data);
            } catch {
                // silently fail; user can retry by clicking again
            } finally {
                setThemeLoading(false);
            }
        };
        load();
    }, [activeTheme, debouncedSearchTitle]);

    const activeSpot = HOTSPOTS.find(h => h.theme === activeTheme);
    const chapter = BOOK_CHAPTERS[2];

    const searchAndCreateBar = (
        <div className="flex flex-col sm:flex-row gap-2 mb-4">
            <div className="relative flex-1">
                <Search
                    className="w-3.5 h-3.5 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none"
                    style={{ color: 'var(--ws-ink-muted)' }}
                />
                <input
                    type="text"
                    value={searchTitle}
                    onChange={e => setSearchTitle(e.target.value)}
                    placeholder={t('vocabulary:search_placeholder')}
                    className="w-full py-2 pl-9 pr-8 border-2 text-xs sm:text-sm font-sans focus:outline-none"
                    style={{
                        backgroundColor: 'var(--ws-paper-alt)',
                        borderColor: 'var(--ws-border)',
                        color: 'var(--ws-ink)',
                    }}
                />
                {searchTitle && (
                    <button
                        type="button"
                        onClick={() => setSearchTitle('')}
                        className="absolute right-2.5 top-1/2 -translate-y-1/2 cursor-pointer"
                        style={{ color: 'var(--ws-ink-muted)' }}
                        aria-label={t('common:buttons.close')}
                    >
                        <X className="w-3.5 h-3.5" />
                    </button>
                )}
                {isSearching && (
                    <div className="absolute right-8 top-1/2 -translate-y-1/2">
                        <Spinner />
                    </div>
                )}
            </div>

            {user && (
                <button
                    type="button"
                    onClick={() => navigate('/vocabulary-sets/create')}
                    className="inline-flex items-center justify-center gap-1.5 px-3 py-2 font-pixel text-xs font-bold border-2 shrink-0 cursor-pointer"
                    style={{
                        backgroundColor: 'var(--ws-amber)',
                        borderColor: 'var(--ws-border)',
                        color: '#14171f',
                    }}
                >
                    <Plus className="w-3.5 h-3.5" />
                    <span>Tạo bộ từ</span>
                </button>
            )}
        </div>
    );

    const renderLeftMapPage = () => (
        <div className="space-y-4">
            <WorldMap activeTheme={activeTheme} onSelect={setActiveTheme} />

            {activeTheme && activeSpot ? (
                <div
                    className="ledger-box p-3 flex items-center justify-between gap-2"
                    style={{ borderColor: activeSpot.color }}
                >
                    <div className="flex items-center gap-2 min-w-0">
                        <span
                            className="inline-block w-3 h-3 rounded-full shrink-0"
                            style={{ backgroundColor: activeSpot.color }}
                        />
                        <div className="min-w-0">
                            <div className="font-pixel text-sm font-bold truncate" style={{ color: 'var(--ws-ink)' }}>
                                {activeSpot.viLabel} · {activeSpot.label}
                            </div>
                            <p className="font-sans text-xs sm:text-sm truncate" style={{ color: 'var(--ws-ink-muted)' }}>
                                Đang lọc bộ từ thuộc vùng {activeSpot.viLabel}
                            </p>
                        </div>
                    </div>
                    <button
                        type="button"
                        onClick={() => setActiveTheme(null)}
                        className="px-3 py-1 font-pixel text-xs sm:text-sm border shrink-0 cursor-pointer"
                        style={{
                            backgroundColor: 'var(--ws-paper)',
                            borderColor: 'var(--ws-border-soft)',
                            color: 'var(--ws-ink)',
                        }}
                    >
                        Xem tất cả
                    </button>
                </div>
            ) : (
                <div className="ledger-box p-3.5">
                    <p className="font-sans text-sm leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
                        Chọn một vùng chủ đề trên bản đồ để lọc nhanh các bộ từ tương ứng ở trang bên cạnh.
                    </p>
                </div>
            )}
        </div>
    );

    const renderRightCatalogPage = () => {
        if (loading) {
            return (
                <div>
                    {searchAndCreateBar}
                    <Skeleton type="cards" />
                </div>
            );
        }

        if (error) {
            return (
                <div>
                    {searchAndCreateBar}
                    <div className="ledger-box p-5 text-center space-y-3">
                        <p className="text-sm font-sans" style={{ color: 'var(--ws-crimson)' }}>{error}</p>
                        <button
                            type="button"
                            onClick={() => window.location.reload()}
                            className="px-4 py-1.5 font-pixel text-xs font-bold border-2 cursor-pointer"
                            style={{
                                backgroundColor: 'var(--ws-amber)',
                                borderColor: 'var(--ws-border)',
                                color: '#14171f',
                            }}
                        >
                            {t('common:buttons.retry')}
                        </button>
                    </div>
                </div>
            );
        }

        if (activeTheme && activeSpot) {
            return (
                <div className="space-y-4">
                    {searchAndCreateBar}
                    <div className="flex items-center justify-between gap-2 pb-2 border-b" style={{ borderColor: 'var(--ws-border-soft)' }}>
                        <div className="flex items-center gap-2 min-w-0">
                            <span className="inline-block w-3 h-3 rounded-full shrink-0" style={{ backgroundColor: activeSpot.color }} />
                            <h3 className="font-pixel text-sm font-bold truncate" style={{ color: 'var(--ws-ink)' }}>
                                {activeSpot.viLabel} ({themeSets.length})
                            </h3>
                        </div>
                        <button
                            type="button"
                            onClick={() => setActiveTheme(null)}
                            className="text-xs font-pixel underline cursor-pointer shrink-0"
                            style={{ color: 'var(--ws-brass)' }}
                        >
                            Bỏ lọc vùng
                        </button>
                    </div>

                    {themeLoading ? (
                        <Skeleton type="cards" />
                    ) : themeSets.length === 0 ? (
                        <div className="ledger-box p-5 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
                            Chưa có bộ từ vựng nào ở khu vực này.
                        </div>
                    ) : (
                        <CardSlider
                            items={themeSets}
                            currentUserId={user?.id}
                            onDelete={user ? (id) => handleDeleteSet(id) : undefined}
                        />
                    )}
                </div>
            );
        }

        const displayedMySets = mySetFilter === 'owned' && user
            ? mySets.filter(s => s.createdById != null && s.createdById === user.id)
            : mySets;

        return (
            <div className="space-y-5">
                {searchAndCreateBar}

                {user && recommendedSets.length > 0 && (
                    <RecommendedSetsBox
                        recommendedSets={recommendedSets}
                        onAdded={() => {
                            setRefreshKey(k => k + 1);
                        }}
                    />
                )}

                {user && (
                    <section className="space-y-3">
                        <div className="flex items-center justify-between gap-2 flex-wrap">
                            <h3 className="font-pixel text-base font-bold" style={{ color: 'var(--ws-brass)' }}>
                                Bộ từ vựng của tôi
                            </h3>
                            <div className="flex font-pixel border text-xs sm:text-sm" style={{ borderColor: 'var(--ws-border)' }}>
                                <button
                                    type="button"
                                    onClick={() => setMySetFilter('all')}
                                    className="px-2.5 py-1 cursor-pointer transition-colors"
                                    style={{
                                        backgroundColor: mySetFilter === 'all' ? 'var(--ws-amber)' : 'var(--ws-paper-alt)',
                                        color: mySetFilter === 'all' ? '#14171f' : 'var(--ws-ink-muted)',
                                        fontWeight: mySetFilter === 'all' ? 700 : 400,
                                    }}
                                >
                                    Tất cả
                                </button>
                                <button
                                    type="button"
                                    onClick={() => setMySetFilter('owned')}
                                    className="px-2.5 py-1 cursor-pointer transition-colors"
                                    style={{
                                        backgroundColor: mySetFilter === 'owned' ? 'var(--ws-amber)' : 'var(--ws-paper-alt)',
                                        color: mySetFilter === 'owned' ? '#14171f' : 'var(--ws-ink-muted)',
                                        fontWeight: mySetFilter === 'owned' ? 700 : 400,
                                    }}
                                >
                                    Do tôi tạo
                                </button>
                            </div>
                        </div>

                        {displayedMySets.length === 0 ? (
                            <button
                                type="button"
                                onClick={() => navigate('/vocabulary-sets/create')}
                                className="w-full py-4 border-2 border-dashed flex items-center justify-center gap-2 text-xs font-pixel cursor-pointer"
                                style={{
                                    borderColor: 'var(--ws-border-soft)',
                                    color: 'var(--ws-ink-muted)',
                                    backgroundColor: 'var(--ws-paper-alt)',
                                }}
                            >
                                <Plus className="w-4 h-4" />
                                <span>Tạo bộ từ vựng mới</span>
                            </button>
                        ) : (
                            <CardSlider
                                items={displayedMySets}
                                currentUserId={user.id}
                                onDelete={(id) => handleDeleteSet(id)}
                            />
                        )}
                    </section>
                )}

                {Object.keys(tierSets).map(theme => {
                    const sets = tierSets[theme] ?? [];
                    if (sets.length === 0) return null;
                    return (
                        <section key={theme} className="space-y-2.5">
                            <h3
                                className="font-pixel text-base font-bold pb-1 border-b"
                                style={{ color: 'var(--ws-ink)', borderColor: 'var(--ws-border-soft)' }}
                            >
                                {THEME_LABELS[theme] ?? theme}
                            </h3>
                            <CardSlider
                                items={sets}
                                currentUserId={user?.id}
                                onDelete={user ? (id) => handleDeleteSet(id) : undefined}
                            />
                        </section>
                    );
                })}
            </div>
        );
    };

    return (
        <BookSpread
            chapter={chapter}
            leftTitle="Bản đồ thực địa"
            leftSubtitle="16 vùng chủ đề từ vựng trên bản đồ"
            rightTitle={t('vocabulary:title')}
            rightSubtitle="Bộ từ cá nhân, gợi ý và kho chủ đề"
            mobileLeftTabLabel="Bản đồ"
            mobileRightTabLabel="Cổ thư"
            leftContent={renderLeftMapPage()}
            rightContent={renderRightCatalogPage()}
        />
    );
};

export default VocabularySetsPage;