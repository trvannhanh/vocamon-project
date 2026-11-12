import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { fetchVocabularySetDetail, removeVocabFromSet, updateVocabularyInSet, addNewVocabToSet } from "../../../services/vocabularySet";
import type { VocabularyPreviewDto, UpdateVocabularyInSetDto } from "../../../types/VocabularySetDto";
import Bar from "./Bar";

interface Vocabulary {
  id: number;
  word: string;
  meaning: string;
  imageUrl: string | null;
  pronunciation: string | null;
  pronunciationUrl: string | null;
  exampleSentenceAudioUrl: string | null;
  partOfSpeech: string;
  exampleSentence: string | null;
  description: string | null;
  isCustomEdited: boolean;
  originalMeaning: string | null;
}

interface VocabularyListProps {
  setId: number;
  pageSize?: number;
  isOwner?: boolean;
  vocabMemoryStates?: Record<number, string>;
  onClickVocab?: (vocab: Vocabulary) => void;
}

const POS_OPTIONS = [
  { value: 'noun', label: 'Noun' },
  { value: 'verb', label: 'Verb' },
  { value: 'adjective', label: 'Adjective' },
  { value: 'adverb', label: 'Adverb' },
  { value: 'pronoun', label: 'Pronoun' },
  { value: 'preposition', label: 'Preposition' },
  { value: 'conjunction', label: 'Conjunction' },
  { value: 'interjection', label: 'Interjection' },
  { value: 'phrasal verb', label: 'Phrasal Verb' },
  { value: 'idiom', label: 'Idiom' },
];

const VocabularyList: React.FC<VocabularyListProps> = ({ setId, pageSize = 5, isOwner = false, vocabMemoryStates, onClickVocab }) => {
  const { t } = useTranslation('vocabulary');
  const [vocabularies, setVocabularies] = useState<Vocabulary[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalVocabularies, setTotalVocabularies] = useState(0);
  const [loading, setLoading] = useState(false);
  const [studyFilter, setStudyFilter] = useState<'all' | 'studied' | 'new'>('all');

  // ── Inline add form ────────────────────────────────────────────────────────
  const [showAddForm, setShowAddForm] = useState(false);
  const [addWord, setAddWord] = useState('');
  const [addMeaning, setAddMeaning] = useState('');
  const [addPronunciation, setAddPronunciation] = useState('');
  const [addPartOfSpeech, setAddPartOfSpeech] = useState('noun');
  const [addExample, setAddExample] = useState('');
  const [addDesc, setAddDesc] = useState('');
  const [addSaving, setAddSaving] = useState(false);
  const [addFormError, setAddFormError] = useState('');

  // ── Inline edit ────────────────────────────────────────────────────────────
  const [editingVocabId, setEditingVocabId] = useState<number | null>(null);
  const [editMeaning, setEditMeaning] = useState('');
  const [editPronunciation, setEditPronunciation] = useState('');
  const [editExample, setEditExample] = useState('');
  const [editDesc, setEditDesc] = useState('');
  const [editSaving, setEditSaving] = useState(false);

  // ── Remove ─────────────────────────────────────────────────────────────────
  const [removingId, setRemovingId] = useState<number | null>(null);

  const fetchData = async (pageNumber: number) => {
    setLoading(true);
    try {
      const data = await fetchVocabularySetDetail(setId, pageNumber, pageSize);
      setVocabularies(data.vocabularies as unknown as Vocabulary[]);
      setTotalPages(data.totalPages);
      setTotalVocabularies(data.totalVocabularies);
    } catch (err) {
      console.error("Error fetching vocabularies:", err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData(page);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, setId]);

  // Search for vocabs to add — removed; using manual entry now

  const handleAddNewVocab = async () => {
    if (!addWord.trim()) { setAddFormError(t('vocab_list.err_word_empty')); return; }
    if (!addMeaning.trim()) { setAddFormError(t('vocab_list.err_meaning_empty')); return; }
    setAddFormError('');
    setAddSaving(true);
    try {
      const dto: VocabularyPreviewDto = {
        id: null,
        isExisting: false,
        isAiGenerated: false,
        isCustom: true,
        word: addWord.trim(),
        meaning: addMeaning.trim(),
        pronunciation: addPronunciation,
        partOfSpeech: addPartOfSpeech,
        cefrLevel: '',
        description: addDesc,
        exampleSentence: addExample,
      };
      await addNewVocabToSet(setId, dto);
      setAddWord(''); setAddMeaning(''); setAddPronunciation('');
      setAddPartOfSpeech('noun'); setAddExample(''); setAddDesc('');
      setShowAddForm(false);
      setTotalVocabularies(t => t + 1);
      await fetchData(page);
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const data = (e?.response as Record<string, unknown> | undefined)?.data;
      setAddFormError((typeof data === 'string' ? data : (data as Record<string, unknown> | undefined)?.message as string) || (e?.message as string) || t('vocab_list.err_add_vocab'));
    } finally {
      setAddSaving(false);
    }
  };

  const handleOpenEdit = (vocab: Vocabulary) => {
    setEditingVocabId(vocab.id);
    setEditMeaning(vocab.meaning ?? '');
    setEditPronunciation(vocab.pronunciation ?? '');
    setEditExample(vocab.exampleSentence ?? '');
    setEditDesc(vocab.description ?? '');
  };

  const handleSaveEdit = async (vocabId: number) => {
    setEditSaving(true);
    try {
      const dto: UpdateVocabularyInSetDto = {
        overrideMeaning: editMeaning || null,
        overridePronunciation: editPronunciation || null,
        overrideExampleSentence: editExample || null,
        overrideDescription: editDesc || null,
      };
      await updateVocabularyInSet(setId, vocabId, dto);
      setEditingVocabId(null);
      await fetchData(page);
    } catch { /* silently ignore */ } finally { setEditSaving(false); }
  };

  const handleResetEdit = async (vocabId: number) => {
    setEditSaving(true);
    try {
      await updateVocabularyInSet(setId, vocabId, {
        overrideMeaning: null, overridePronunciation: null,
        overrideExampleSentence: null, overrideDescription: null,
      });
      setEditingVocabId(null);
      await fetchData(page);
    } catch { /* silently ignore */ } finally { setEditSaving(false); }
  };

  const handleRemoveVocab = async (vocabId: number) => {
    setRemovingId(vocabId);
    try {
      await removeVocabFromSet(setId, vocabId);
      setVocabularies(prev => prev.filter(v => v.id !== vocabId));
      setTotalVocabularies(t => t - 1);
    } catch { /* silently ignore */ } finally { setRemovingId(null); }
  };

  const filteredVocabs = vocabMemoryStates
    ? vocabularies.filter(v => {
        if (studyFilter === 'studied') return vocabMemoryStates[v.id] !== undefined;
        if (studyFilter === 'new')     return vocabMemoryStates[v.id] === undefined;
        return true;
      })
    : vocabularies;

  return (
    <div className="ledger-box p-4 w-full" style={{ background: 'var(--ws-paper-alt)' }}>
      {/* Filter + Pagination row */}
      <div className="mb-3 flex flex-wrap justify-between items-center gap-2">
        {vocabMemoryStates ? (
          <select
            value={studyFilter}
            onChange={e => setStudyFilter(e.target.value as 'all' | 'studied' | 'new')}
            className="text-xs px-2.5 py-1 border focus:outline-none"
            style={{
              background: 'var(--ws-paper)',
              borderColor: 'var(--ws-border-soft)',
              color: 'var(--ws-ink)',
            }}
          >
            <option value="all">{t('vocab_list.filter_all')}</option>
            <option value="studied">{t('vocab_list.filter_studied')}</option>
            <option value="new">{t('vocab_list.filter_new')}</option>
          </select>
        ) : <span />}
        <div className="flex items-center gap-2 font-pixel text-xs">
          <button
            type="button"
            disabled={page <= 1}
            onClick={() => setPage(p => p - 1)}
            className="px-2.5 py-1 border disabled:opacity-40"
            style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
          >
            ←
          </button>
          <span style={{ color: 'var(--ws-ink-muted)' }}>
            {t('vocab_list.page_info', { page, totalPages, total: totalVocabularies })}
          </span>
          <button
            type="button"
            disabled={page >= totalPages}
            onClick={() => setPage(p => p + 1)}
            className="px-2.5 py-1 border disabled:opacity-40"
            style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
          >
            →
          </button>
        </div>
      </div>

      {/* ── Add new vocab form (owner only) ──────────────────────────────────── */}
      {isOwner && (
        <div className="mb-3 border-b pb-3" style={{ borderColor: 'var(--ws-border-soft)' }}>
          {!showAddForm ? (
            <button
              type="button"
              onClick={() => setShowAddForm(true)}
              className="flex items-center gap-1.5 font-pixel text-xs transition-colors"
              style={{ color: 'var(--ws-soul)' }}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4"/>
              </svg>
              {t('vocab_list.add_new_trigger')}
            </button>
          ) : (
            <div className="border p-3 flex flex-col gap-2" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
              <div className="text-sm font-semibold mb-1" style={{ color: 'var(--ws-ink)' }}>
                {t('vocab_list.add_new_header')}
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
                <div>
                  <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('vocab_list.word_label')} <span style={{ color: 'var(--ws-crimson)' }}>*</span>
                  </label>
                  <input
                    type="text"
                    value={addWord}
                    onChange={e => { setAddWord(e.target.value); setAddFormError(''); }}
                    placeholder="e.g. serendipity"
                    className="w-full border px-2.5 py-1.5 text-sm focus:outline-none"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  />
                </div>
                <div>
                  <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('vocab_list.meaning_label')} <span style={{ color: 'var(--ws-crimson)' }}>*</span>
                  </label>
                  <input
                    type="text"
                    value={addMeaning}
                    onChange={e => { setAddMeaning(e.target.value); setAddFormError(''); }}
                    placeholder={t('vocab_list.meaning_placeholder')}
                    className="w-full border px-2.5 py-1.5 text-sm focus:outline-none"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  />
                </div>
                <div>
                  <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.pronunciation_label')}</label>
                  <input
                    type="text"
                    value={addPronunciation}
                    onChange={e => setAddPronunciation(e.target.value)}
                    placeholder="/ˌser.ənˈdɪp.ɪ.ti/"
                    className="w-full border px-2.5 py-1.5 font-mono text-sm focus:outline-none"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-soul)' }}
                  />
                </div>
                <div>
                  <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.pos_label')}</label>
                  <select
                    value={addPartOfSpeech}
                    onChange={e => setAddPartOfSpeech(e.target.value)}
                    className="w-full border px-2.5 py-1.5 text-sm focus:outline-none"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {POS_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
                  </select>
                </div>
              </div>
              <div>
                <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.example_label')}</label>
                <input
                  type="text"
                  value={addExample}
                  onChange={e => setAddExample(e.target.value)}
                  placeholder="It was pure serendipity that we met."
                  className="w-full border px-2.5 py-1.5 text-sm italic focus:outline-none"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                />
              </div>
              <div>
                <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.desc_label')}</label>
                <input
                  type="text"
                  value={addDesc}
                  onChange={e => setAddDesc(e.target.value)}
                  placeholder="The act of finding something valuable by chance..."
                  className="w-full border px-2.5 py-1 text-sm focus:outline-none"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                />
              </div>
              {addFormError && <p className="text-xs" style={{ color: 'var(--ws-crimson)' }}>{addFormError}</p>}
              <div className="flex justify-end gap-2 mt-1">
                <button
                  type="button"
                  onClick={() => { setShowAddForm(false); setAddFormError(''); }}
                  disabled={addSaving}
                  className="px-3 py-1 border font-pixel text-xs disabled:opacity-50"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                >
                  {t('set_detail.cancel')}
                </button>
                <button
                  type="button"
                  onClick={handleAddNewVocab}
                  disabled={addSaving}
                  className="px-3 py-1 border font-pixel text-xs font-semibold disabled:opacity-50"
                  style={{ background: 'var(--ws-soul)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
                >
                  {addSaving ? t('vocab_list.creating') : t('vocab_list.create_vocab')}
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {/* ── Vocabulary list ───────────────────────────────────────────────────── */}
      {loading ? (
        <div className="text-center py-4 text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.loading_list')}</div>
      ) : filteredVocabs.length === 0 ? (
        <div className="text-center text-sm py-4" style={{ color: 'var(--ws-ink-muted)' }}>{t('vocab_list.empty_list')}</div>
      ) : (
        filteredVocabs.map((vocab) => (
          <div key={vocab.id}>
            <div className="flex items-center gap-1">
              <div className="flex-1 min-w-0">
                <Bar
                  id={vocab.id}
                  word={vocab.word}
                  meaning={vocab.meaning}
                  pronunciation={vocab.pronunciation || "N/A"}
                  partOfSpeech={vocab.partOfSpeech}
                  image={vocab.imageUrl || "https://via.placeholder.com/150"}
                  isCustomEdited={vocab.isCustomEdited}
                  originalMeaning={vocab.originalMeaning}
                  memoryState={vocabMemoryStates ? vocabMemoryStates[vocab.id] : undefined}
                  onEdit={isOwner ? () => {
                    if (editingVocabId === vocab.id) setEditingVocabId(null);
                    else handleOpenEdit(vocab);
                  } : undefined}
                  onClick={onClickVocab ? () => onClickVocab(vocab) : undefined}
                />
              </div>
              {isOwner && (
                <button
                  type="button"
                  onClick={() => handleRemoveVocab(vocab.id)}
                  disabled={removingId === vocab.id}
                  className="flex-shrink-0 p-1 disabled:opacity-40 transition-colors"
                  style={{ color: 'var(--ws-crimson)' }}
                  title={t('vocab_list.remove_from_set')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12"/>
                  </svg>
                </button>
              )}
            </div>

            {isOwner && editingVocabId === vocab.id && (
              <div
                className="ml-1 mb-2 border p-3 flex flex-col gap-2"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-amber)' }}
              >
                <div className="text-xs font-semibold mb-0.5" style={{ color: 'var(--ws-amber)' }}>
                  {t('vocab_list.override_header')}
                </div>
                {[
                  { key: 'meaning', label: t('set_detail.fields.meaning'), value: editMeaning, set: setEditMeaning },
                  { key: 'pronunciation', label: t('set_detail.fields.pronunciation'), value: editPronunciation, set: setEditPronunciation },
                  { key: 'example', label: t('set_detail.fields.example'), value: editExample, set: setEditExample },
                  { key: 'description', label: t('set_detail.fields.description'), value: editDesc, set: setEditDesc },
                ].map(f => (
                  <div key={f.key} className="flex items-center gap-2">
                    <label className="text-xs w-20 flex-shrink-0" style={{ color: 'var(--ws-ink-muted)' }}>{f.label}</label>
                    <input
                      value={f.value}
                      onChange={e => f.set(e.target.value)}
                      placeholder={t('vocab_list.override_placeholder')}
                      className="flex-1 border px-2 py-1 text-sm focus:outline-none"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                    />
                  </div>
                ))}
                <div className="flex justify-between mt-1">
                  <button
                    type="button"
                    onClick={() => handleResetEdit(vocab.id)}
                    disabled={editSaving}
                    className="px-2.5 py-1 border font-pixel text-xs disabled:opacity-50"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                  >
                    {t('vocab_list.reset_original')}
                  </button>
                  <div className="flex gap-2">
                    <button
                      type="button"
                      onClick={() => setEditingVocabId(null)}
                      disabled={editSaving}
                      className="px-2.5 py-1 border font-pixel text-xs disabled:opacity-50"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                    >
                      {t('set_detail.cancel')}
                    </button>
                    <button
                      type="button"
                      onClick={() => handleSaveEdit(vocab.id)}
                      disabled={editSaving}
                      className="px-3 py-1 border font-pixel text-xs font-bold disabled:opacity-50"
                      style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
                    >
                      {editSaving ? t('vocab_list.saving_short') : t('set_detail.save')}
                    </button>
                  </div>
                </div>
              </div>
            )}
          </div>
        ))
      )}
    </div>
  );
};

export default VocabularyList;

