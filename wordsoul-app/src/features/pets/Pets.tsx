import React, { useEffect, useState, useRef, useCallback } from 'react';
import { useDebounce } from 'use-debounce';
import { useTranslation } from 'react-i18next';
import { fetchPetCollection, fetchPets, reorderPetCollection, setPetFavorite } from '../../services/pet';
import PetCard from '../../shared/components/PetCard/PetCard';
import type { PetDto } from '../../types/PetDto';
import type { PetCollectionDto } from '../../types/PetDto';
import { extractApiError } from '../../shared/errors';

const rarityOptions = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const typeOptions = ['Normal', 'Fire', 'Water', 'Electric', 'Grass', 'Ice', 'Fighting', 'Poison', 'Ground', 'Flying', 'Psychic', 'Bug', 'Rock', 'Ghost', 'Dragon', 'Dark', 'Steel', 'Fairy'];

const Pets: React.FC = () => {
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
  const [showBackToTop, setShowBackToTop] = useState<boolean>(false);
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

  useEffect(() => {
    const handleScroll = () => {
      setShowBackToTop(window.scrollY > 300);
    };
    window.addEventListener('scroll', handleScroll);
    return () => window.removeEventListener('scroll', handleScroll);
  }, []);

  const scrollToTop = () => {
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };

  if (loading && pageNumber === 1) {
    return <div className="text-center py-8">{t('common:buttons.loading')}</div>;
  }

  if (error) {
    return <div className="text-center py-8 text-red-500">{error}</div>;
  }

  return (
    <div className="review-box-background bg-fixed font-pixel text-color mt-12 min-h-screen">
      <div className="container mx-auto p-4 w-7/12">
        <div className="mb-8">
          <div className="relative mb-4">
            <input
              type="text"
              value={searchName}
              onChange={(e) => setSearchName(e.target.value)}
              placeholder={t('pets:search_placeholder')}
              className="w-full p-2 border background-color rounded-md focus:outline-none focus:ring-2 focus:ring-blue-500"
            />
            {isSearching && (
              <div className="absolute right-2 top-1/2 transform -translate-y-1/2">
                <svg
                  className="animate-spin h-5 w-5 text-blue-500"
                  xmlns="http://www.w3.org/2000/svg"
                  fill="none"
                  viewBox="0 0 24 24"
                >
                  <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                  <path
                    className="opacity-75"
                    fill="currentColor"
                    d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"
                  />
                </svg>
              </div>
            )}
          </div>

          <div className="flex items-center mb-4">
            <label className="flex items-center cursor-pointer">
              <div className="relative custom-cursor">
                <input
                  type="checkbox"
                  checked={ownedOnly}
                  onChange={(e) => setOwnedOnly(e.target.checked)}
                  className="sr-only "
                />
                <div className={`w-10 h-4 bg-gray-400 rounded-full shadow-inner ${ownedOnly ? 'bg-blue-500' : ''}`}></div>
                <div
                  className={`dot absolute w-6 h-6 bg-white rounded-full shadow -left-1 -top-1 transition ${ownedOnly ? 'transform translate-x-full' : ''}`}
                ></div>
              </div>
              <span className="ml-2 text-color ">{t('pets:filter_owned_only')}</span>
            </label>
          </div>

          <div className="mb-4">
            <select
              value={rarityFilter}
              onChange={(e) => setRarityFilter(e.target.value)}
              className="p-2 border rounded-md w-full background-color custom-cursor"
            >
              <option value="">{t('pets:select_rarity_placeholder')}</option>
              {rarityOptions.map((rarity) => (
                <option key={rarity} value={rarity}>
                  {t(`pets:rarity.${rarity}`, rarity)}
                </option>
              ))}
            </select>
          </div>

          <div>
            <select
              value={typeFilter}
              onChange={(e) => setTypeFilter(e.target.value)}
              className="p-2 border rounded-md w-full background-color custom-cursor"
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

        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-6 gap-4">
          {pets.map((pet, index) => (
            <div
              key={pet.id}
              ref={index === pets.length - 1 ? lastPetElementRef : null}
              className="pet-card-container custom-cursor relative"
            >
              <PetCard pet={pet} />
              {ownedOnly && (
                <div className="mt-2 flex items-center justify-center gap-2">
                  <button
                    type="button"
                    disabled={isCollectionSaving}
                    aria-label={pet.isFavorite ? 'Bỏ yêu thích' : 'Yêu thích'}
                    onClick={() => void mutateFavorite(pet)}
                    className="rounded bg-slate-800 px-2 py-1 text-yellow-300 disabled:opacity-50"
                  >
                    {pet.isFavorite ? '★' : '☆'}
                  </button>
                  <button
                    type="button"
                    disabled={index === 0 || isCollectionSaving}
                    aria-label="Di chuyển lên"
                    onClick={() => void movePet(index, -1)}
                    className="rounded bg-slate-800 px-2 py-1 disabled:opacity-30"
                  >↑</button>
                  <button
                    type="button"
                    disabled={index === pets.length - 1 || isCollectionSaving}
                    aria-label="Di chuyển xuống"
                    onClick={() => void movePet(index, 1)}
                    className="rounded bg-slate-800 px-2 py-1 disabled:opacity-30"
                  >↓</button>
                </div>
              )}
            </div>
          ))}
        </div>

        {collectionNotice && (
          <div role="status" className="mt-4 text-center text-amber-300">{collectionNotice}</div>
        )}

        {isSearching && pageNumber > 1 && (
          <div className="text-center py-4">
            <svg
              className="animate-spin h-8 w-8 text-blue-500 mx-auto"
              xmlns="http://www.w3.org/2000/svg"
              fill="none"
              viewBox="0 0 24 24"
            >
              <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
              <path
                className="opacity-75"
                fill="currentColor"
                d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"
              />
            </svg>
          </div>
        )}

        {!hasMore && pets.length > 0 && (
          <div className="text-center py-4 text-gray-400">{t('pets:no_more_pets')}</div>
        )}

        {/* Back to Top button */}
        {showBackToTop && (
          <button
            onClick={scrollToTop}
            className="fixed bottom-4 right-4 sm:hidden bg-blue-500 text-white p-3 rounded-full shadow-lg hover:bg-blue-600 transition-opacity duration-300 z-50"
          >
            <svg
              className="w-6 h-6"
              fill="none"
              stroke="currentColor"
              viewBox="0 0 24 24"
              xmlns="http://www.w3.org/2000/svg"
            >
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 10l7-7m0 0l7 7m-7-7v18" />
            </svg>
          </button>
        )}
      </div>
    </div>
  );
};

export default Pets;
