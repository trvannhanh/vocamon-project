import React, { useEffect, useState, useRef, useCallback } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useDebounce } from 'use-debounce';
import { useTranslation } from 'react-i18next';
import { fetchPetCollection, fetchPets, reorderPetCollection, setPetFavorite } from '../../services/pet';
import PetCard from '../../shared/components/PetCard/PetCard';
import { PetDetailPanel } from './PetDetailPage';
import { BOOK_CHAPTERS, BookSpread } from '../../shared/components/book-shell';
import { useAuth } from '../../hooks/Auth/useAuth';
import type { PetDto } from '../../types/PetDto';
import type { PetCollectionDto } from '../../types/PetDto';
import { extractApiError } from '../../shared/errors';

const rarityOptions = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const typeOptions = ['Hearth', 'Flora', 'Tide', 'Ember', 'Gale', 'Aether', 'Forge', 'Pulse', 'Umbra', 'Chrono'];

const Pets: React.FC = () => {
  const { id: routePetId } = useParams<{ id?: string }>();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [selectedPetId, setSelectedPetId] = useState<number | null>(
    routePetId ? Number(routePetId) : user?.petActiveId ?? null,
  );
  const { t } = useTranslation(['pets', 'common']);
  const [pets, setPets] = useState<PetDto[]>([]);
  const [searchName, setSearchName] = useState<string>('');
  const [debouncedSearchName] = useDebounce(searchName, 500);
  const [rarityFilter, setRarityFilter] = useState<string>('');
  const [typeFilter, setTypeFilter] = useState<string>('');
  const [ownedOnly, setOwnedOnly] = useState<boolean>(false);
  const [loading, setLoading] = useState<boolean>(true);
  const [isSearching, setIsSearching] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [pageNumber, setPageNumber] = useState<number>(1);
  const [hasMore, setHasMore] = useState<boolean>(true);
  const [collectionRevision, setCollectionRevision] = useState<number>(0);
  const [collectionNotice, setCollectionNotice] = useState<string | null>(null);
  const [isCollectionSaving, setIsCollectionSaving] = useState<boolean>(false);
  const observer = useRef<IntersectionObserver | null>(null);

  const applyCollection = useCallback((collection: PetCollectionDto) => {
    setCollectionRevision(collection.revision);
    setPets(collection.items.map((item) => ({
      id: item.petId,
      userOwnedPetId: item.userOwnedPetId,
      name: item.name,
      description: '',
      imageUrl: item.imageUrl,
      rarity: item.rarity,
      type: item.type,
      order: item.collectionPosition + 1,
      isOwned: true,
      isFavorite: item.isFavorite,
      isActive: item.isActive,
      collectionPosition: item.collectionPosition,
    })));
    setHasMore(false);
  }, []);

  const lastPetElementRef = useCallback(
    (node: HTMLDivElement) => {
      if (isSearching) return;
      if (observer.current) observer.current.disconnect();
      observer.current = new IntersectionObserver((entries) => {
        if (entries[0].isIntersecting && hasMore) {
          setPageNumber((prev) => prev + 1);
        }
      });
      if (node) observer.current.observe(node);
    },
    [isSearching, hasMore]
  );

  const loadPets = useCallback(async (targetPageNumber: number, reset: boolean = false) => {
    setIsSearching(true);
    setCollectionNotice(null);
    try {
      if (ownedOnly) {
        if (targetPageNumber > 1) return;
        applyCollection(await fetchPetCollection());
        return;
      }
      const filters = {
        name: debouncedSearchName || undefined,
        rarity: rarityFilter || undefined,
        type: typeFilter || undefined,
        isOwned: ownedOnly ? true : undefined,
        pageNumber: targetPageNumber,
        pageSize: 20,
      };
      const data = await fetchPets(filters);
      setPets((prev) => (reset ? data : [...prev, ...data]));
      setHasMore(data.length === 20);
    } catch {
      setError(t('common:errors.general'));
    } finally {
      setIsSearching(false);
      setLoading(false);
    }
  }, [applyCollection, debouncedSearchName, rarityFilter, typeFilter, ownedOnly, t]);

  const mutateFavorite = async (pet: PetDto) => {
    if (!pet.userOwnedPetId || isCollectionSaving) return;
    setIsCollectionSaving(true);
    setCollectionNotice(null);
    try {
      applyCollection(await setPetFavorite(
        pet.userOwnedPetId,
        !pet.isFavorite,
        collectionRevision,
      ));
    } catch (err: unknown) {
      setCollectionNotice(extractApiError(err).message);
      applyCollection(await fetchPetCollection());
    } finally {
      setIsCollectionSaving(false);
    }
  };

  const movePet = async (index: number, offset: number) => {
    const target = index + offset;
    if (target < 0 || target >= pets.length || isCollectionSaving) return;
    const reordered = [...pets];
    [reordered[index], reordered[target]] = [reordered[target], reordered[index]];
    const ownershipIds = reordered.map((pet) => pet.userOwnedPetId).filter((id): id is number => id != null);
    setIsCollectionSaving(true);
    setCollectionNotice(null);
    try {
      applyCollection(await reorderPetCollection(ownershipIds, collectionRevision));
    } catch (err: unknown) {
      setCollectionNotice(extractApiError(err).message);
      applyCollection(await fetchPetCollection());
    } finally {
      setIsCollectionSaving(false);
    }
  };

  useEffect(() => {
    if (ownedOnly) {
      setSearchName('');
      setRarityFilter('');
      setTypeFilter('');
    }
    setPets([]);
    setPageNumber(1);
    setHasMore(true);
    setLoading(true);
  }, [debouncedSearchName, rarityFilter, typeFilter, ownedOnly]);

  useEffect(() => {
    loadPets(pageNumber, pageNumber === 1);
  }, [pageNumber, loadPets]);

  const resolvedSelectedId = routePetId ? Number(routePetId) : (selectedPetId ?? pets[0]?.id ?? null);

  const handleSelectPet = (pet: PetDto) => {
    setSelectedPetId(pet.id);
    navigate(`/pets/${pet.id}`);
  };

  const chapter = BOOK_CHAPTERS[3];

  const leftFilterControls = (
    <div className="space-y-2.5 mb-4">
      <div className="relative">
        <input
          type="text"
          value={searchName}
          onChange={(e) => setSearchName(e.target.value)}
          placeholder={t('pets:search_placeholder')}
          className="w-full py-2 px-3 border-2 text-base sm:text-sm font-sans"
          style={{
            backgroundColor: 'var(--ws-paper-alt)',
            borderColor: 'var(--ws-border)',
            color: 'var(--ws-ink)',
          }}
        />
        {isSearching && (
          <div className="absolute right-2.5 top-1/2 -translate-y-1/2 text-xs font-mono" style={{ color: 'var(--ws-ink-muted)' }}>
            ...
          </div>
        )}
      </div>

      <div className="grid grid-cols-3 gap-1.5 md:gap-2 items-center">
        <label
          className="flex items-center gap-1.5 md:gap-2 px-2 md:px-2.5 py-1.5 md:py-2 border cursor-pointer text-xs md:text-sm font-sans"
          style={{
            backgroundColor: ownedOnly ? 'var(--ws-paper)' : 'var(--ws-paper-alt)',
            borderColor: ownedOnly ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
            color: 'var(--ws-ink)',
          }}
        >
          <input
            type="checkbox"
            checked={ownedOnly}
            onChange={(e) => setOwnedOnly(e.target.checked)}
            className="accent-[var(--ws-amber)]"
          />
          <span className="truncate">{t('pets:filter_owned_only')}</span>
        </label>

        <select
          value={rarityFilter}
          onChange={(e) => setRarityFilter(e.target.value)}
          className="py-1.5 md:py-2 px-1.5 md:px-2.5 border text-xs md:text-sm font-sans cursor-pointer min-w-0"
          style={{
            backgroundColor: 'var(--ws-paper-alt)',
            borderColor: 'var(--ws-border-soft)',
            color: 'var(--ws-ink)',
          }}
        >
          <option value="">{t('pets:select_rarity_placeholder')}</option>
          {rarityOptions.map((rarity) => (
            <option key={rarity} value={rarity}>
              {t(`pets:rarity.${rarity}`, rarity)}
            </option>
          ))}
        </select>

        <select
          value={typeFilter}
          onChange={(e) => setTypeFilter(e.target.value)}
          className="py-1.5 md:py-2 px-1.5 md:px-2.5 border text-xs md:text-sm font-sans cursor-pointer min-w-0"
          style={{
            backgroundColor: 'var(--ws-paper-alt)',
            borderColor: 'var(--ws-border-soft)',
            color: 'var(--ws-ink)',
          }}
        >
          <option value="">{t('pets:select_type_placeholder')}</option>
          {typeOptions.map((type) => (
            <option key={type} value={type}>
              {t(`pets:type.${type}`, type)}
            </option>
          ))}
        </select>
      </div>
    </div>
  );

  const renderLeftList = () => {
    if (error) {
      return (
        <div>
          {leftFilterControls}
          <div className="ledger-box p-4 text-center text-xs font-sans" style={{ color: 'var(--ws-crimson)' }}>
            {error}
          </div>
        </div>
      );
    }

    if (loading && pageNumber === 1) {
      return (
        <div>
          {leftFilterControls}
          <div className="ledger-box p-6 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('common:buttons.loading')}
          </div>
        </div>
      );
    }

    return (
      <div>
        {leftFilterControls}

        {pets.length === 0 ? (
          <div className="ledger-box p-6 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('pets:no_more_pets')}
          </div>
        ) : (
          <div className="grid grid-cols-3 md:grid-cols-2 lg:grid-cols-3 gap-2 md:gap-2.5">
            {pets.map((pet, index) => (
              <div
                key={pet.id}
                ref={index === pets.length - 1 ? lastPetElementRef : null}
                className="relative flex flex-col gap-1"
              >
                <PetCard
                  pet={pet}
                  onSelect={handleSelectPet}
                  isSelected={pet.id === resolvedSelectedId}
                />
                {ownedOnly && (
                  <div className="flex items-center justify-center gap-1">
                    <button
                      type="button"
                      disabled={isCollectionSaving}
                      aria-label={pet.isFavorite ? t('spread.favorite_remove') : t('spread.favorite_add')}
                      onClick={() => void mutateFavorite(pet)}
                      className="px-2 py-0.5 text-xs border cursor-pointer disabled:opacity-50"
                      style={{
                        backgroundColor: 'var(--ws-paper)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-brass)',
                      }}
                    >
                      {pet.isFavorite ? '★' : '☆'}
                    </button>
                    <button
                      type="button"
                      disabled={index === 0 || isCollectionSaving}
                      aria-label={t('spread.move_up')}
                      onClick={() => void movePet(index, -1)}
                      className="px-2 py-0.5 text-xs border cursor-pointer disabled:opacity-30"
                      style={{
                        backgroundColor: 'var(--ws-paper)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-ink)',
                      }}
                    >
                      ↑
                    </button>
                    <button
                      type="button"
                      disabled={index === pets.length - 1 || isCollectionSaving}
                      aria-label={t('spread.move_down')}
                      onClick={() => void movePet(index, 1)}
                      className="px-2 py-0.5 text-xs border cursor-pointer disabled:opacity-30"
                      style={{
                        backgroundColor: 'var(--ws-paper)',
                        borderColor: 'var(--ws-border-soft)',
                        color: 'var(--ws-ink)',
                      }}
                    >
                      ↓
                    </button>
                  </div>
                )}
              </div>
            ))}
          </div>
        )}

        {collectionNotice && (
          <div role="status" className="mt-3 text-center text-xs font-sans" style={{ color: 'var(--ws-brass)' }}>
            {collectionNotice}
          </div>
        )}

        {isSearching && pageNumber > 1 && (
          <div className="text-center py-3 text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('common:buttons.loading')}
          </div>
        )}

        {!hasMore && pets.length > 0 && (
          <div className="text-center py-3 text-sm font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('pets:no_more_pets')}
          </div>
        )}
      </div>
    );
  };

  return (
    <BookSpread
      chapter={chapter}
      leftTitle={t('spread.left_title')}
      leftSubtitle={t('spread.left_subtitle')}
      rightTitle={t('spread.right_title')}
      rightSubtitle={t('spread.right_subtitle')}
      mobileLeftTabLabel={t('spread.mobile_left')}
      mobileRightTabLabel={t('spread.mobile_right')}
      leftContent={renderLeftList()}
      rightContent={
        resolvedSelectedId ? (
          <PetDetailPanel embedded petId={resolvedSelectedId} />
        ) : (
          <div className="ledger-box p-6 text-center text-xs font-sans" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('spread.select_prompt')}
          </div>
        )
      }
    />
  );
};

export default Pets;
