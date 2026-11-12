import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { aiCreateVocabularySet, aiPreviewVocabularySet, updateVocabularyInSet } from '../../services/vocabularySet';
import { VocabularySetThemeEnum as themeValues } from '../../types/VocabularySetDto';
import { VocabularyDifficultyLevelEnum as difficultyValues } from '../../types/VocabularyDto';
import type { VocabularyDifficultyLevelEnum } from '../../types/VocabularyDto';
import type { VocabularySetThemeEnum, AiCreateVocabularySetResultDto, VocabularyPreviewDto } from '../../types/VocabularySetDto';
import LoadingScreen from '../learningSession/components/LoadingScreen';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { extractApiError } from '../../shared/errors';

const MAX_TITLE_LENGTH = 100;
const MAX_SET_DESC_LENGTH = 300;
const MAX_WORD_LENGTH = 100;
const MAX_MEANING_LENGTH = 200;
const MAX_PRONUNCIATION_LENGTH = 100;
const MAX_VOCAB_DESC_LENGTH = 500;
const MAX_EXAMPLE_LENGTH = 500;
const MAX_WORDS_PER_REQUEST = 20;
// Disallow HTML angle-bracket injection
const UNSAFE_CHARS_RE = /[<>]/;

const CreateVocabularySet: React.FC = () => {
  const navigate = useNavigate();
  const [step, setStep] = useState<1 | 2 | 3 | 4>(1);

  const THEME_VI: Record<string, string> = {
    DailyLife: 'Cuộc sống hàng ngày',
    Nature: 'Thiên nhiên',
    Food: 'Ẩm thực',
    Weather: 'Thời tiết',
    Technology: 'Công nghệ',
    Travel: 'Du lịch',
    Health: 'Sức khỏe',
    Sports: 'Thể thao',
    Business: 'Kinh doanh',
    Science: 'Khoa học',
    Art: 'Nghệ thuật',
    Communication: 'Giao tiếp',
    Mystery: 'Bí ẩn',
    Dark: 'Tối tăm',
    Academic: 'Học thuật',
    Challenge: 'Thử thách',
    TrapWords: 'Từ bẫy',
    System: 'Hệ thống',
    Custom: 'Tùy chỉnh',
  };

  // Set Info
  const [title, setTitle] = useState<string>('');
  const [description, setDescription] = useState<string>('');
  const [theme, setTheme] = useState<VocabularySetThemeEnum>(themeValues.Custom);
  const [difficultyLevel, setDifficultyLevel] = useState<VocabularyDifficultyLevelEnum>(difficultyValues.Beginner);
  const [isPublic, setIsPublic] = useState<boolean>(true);
  const [imageFile, setImageFile] = useState<File | null>(null);

  // Words Input
  const [wordsInput, setWordsInput] = useState<string>('');
  const [useAi, setUseAi] = useState<boolean>(true);
  const [fileError, setFileError] = useState<string | null>(null);

  const handleFileUpload = (e: React.ChangeEvent<HTMLInputElement>) => {
    setFileError(null);
    const file = e.target.files?.[0];
    if (!file) return;

    const reader = new FileReader();
    reader.onload = (event) => {
      const text = event.target?.result as string;
      let words: string[] = [];

      if (file.name.endsWith('.csv')) {
        words = text.split('\n')
          .map(line => line.split(',')[0].replace(/"/g, '').trim())
          .filter(w => w && isNaN(Number(w)));
      } else {
        words = text.split(/\r?\n/).map(w => w.trim()).filter(Boolean);
      }

      if (words.length > MAX_WORDS_PER_REQUEST) {
        setFileError(`File có ${words.length} từ, vượt quá giới hạn ${MAX_WORDS_PER_REQUEST} từ. Chỉ lấy ${MAX_WORDS_PER_REQUEST} từ đầu.`);
        words = words.slice(0, MAX_WORDS_PER_REQUEST);
      }

      setWordsInput(prev => prev ? `${prev}\n${words.join('\n')}` : words.join('\n'));
    };
    reader.readAsText(file, 'utf-8');
    // Reset input để có thể chọn lại cùng file
    e.target.value = '';
  };
  
  // Preview State
  const [previewList, setPreviewList] = useState<VocabularyPreviewDto[]>([]);
  const [originalPreviewList, setOriginalPreviewList] = useState<VocabularyPreviewDto[]>([]);
  const [selectedWordIndices, setSelectedWordIndices] = useState<number[]>([]);

  // Result & State
  const [loading, setLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<AiCreateVocabularySetResultDto | null>(null);

  // Xử lý upload file ảnh
  const handleImageChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0] || null;
    setImageFile(file);
  };

  const validateStep1 = (): string | null => {
    const trimmedTitle = title.trim();
    if (!trimmedTitle) return 'Tiêu đề không được để trống';
    if (trimmedTitle.length < 3) return 'Tiêu đề phải có ít nhất 3 ký tự';
    if (trimmedTitle.length > MAX_TITLE_LENGTH) return `Tiêu đề không được quá ${MAX_TITLE_LENGTH} ký tự`;
    if (UNSAFE_CHARS_RE.test(trimmedTitle)) return 'Tiêu đề không được chứa ký tự < hoặc >';
    if (description.length > MAX_SET_DESC_LENGTH) return `Mô tả không được quá ${MAX_SET_DESC_LENGTH} ký tự`;
    if (description && UNSAFE_CHARS_RE.test(description)) return 'Mô tả không được chứa ký tự < hoặc >';
    if (imageFile && imageFile.size > 5 * 1024 * 1024) return 'Ảnh đại diện không được lớn hơn 5 MB';
    return null;
  };

  const handleNextToStep2 = () => {
    const err = validateStep1();
    if (err) {
      setError(err);
      return;
    }
    setError(null);
    setStep(2);
  };

  const handleSkipToStep3 = () => {
    setPreviewList([]);
    setOriginalPreviewList([]);
    setSelectedWordIndices([]);
    setError(null);
    setStep(3);
  };

  const handlePreview = async () => {
    // Parse each line: extract only the word part before IPA /.../ or (pos):
    const extractWord = (line: string): string => {
      // Match text before the first / or ( character
      const m = line.match(/^([^/(]+)/);
      return m ? m[1].trim() : line.trim();
    };

    const words = wordsInput
      .split(/[\n,]+/)
      .map((line) => extractWord(line))
      .filter((word) => word.length > 0);

    if (words.length === 0) {
      setError('Vui lòng nhập ít nhất một từ vựng');
      return;
    }
    if (words.length > MAX_WORDS_PER_REQUEST) {
      setError(`Vui lòng nhập tối đa ${MAX_WORDS_PER_REQUEST} từ. Hiện tại có ${words.length} từ.`);
      return;
    }
    const tooLong = words.filter(w => w.length > MAX_WORD_LENGTH);
    if (tooLong.length > 0) {
      setError(`Từ quá dài (tối đa ${MAX_WORD_LENGTH} ký tự): ${tooLong.slice(0, 3).map(w => `"${w}"`).join(', ')}${tooLong.length > 3 ? '...' : ''}`);
      return;
    }

    setError(null);
    setLoading(true);
    try {
      const previewResult = await aiPreviewVocabularySet({ words, useAi });
      setPreviewList(previewResult);
      setOriginalPreviewList(previewResult.map(v => ({ ...v }))); // deep copy for tracking
      // Mặc định chọn tất cả
      setSelectedWordIndices(previewResult.map((_, i) => i));
      setStep(3);
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  };

  const handleToggleSelectWord = (index: number) => {
    setSelectedWordIndices(prev => 
      prev.includes(index) ? prev.filter(i => i !== index) : [...prev, index]
    );
  };

  const handleEditPreviewData = (index: number, field: keyof VocabularyPreviewDto, value: string) => {
    setPreviewList(prev => {
      const newList = [...prev];
      newList[index] = { ...newList[index], [field]: value };
      return newList;
    });
  };

  const handleAddNewRow = () => {
    const newVocab: VocabularyPreviewDto = {
      id: null,
      isExisting: false,
      isAiGenerated: false,
      isCustom: true,
      word: '',
      meaning: '',
      pronunciation: '',
      partOfSpeech: '',
      cefrLevel: '',
      description: '',
      exampleSentence: '',
    };
    setPreviewList(prev => [...prev, newVocab]);
    setOriginalPreviewList(prev => [...prev, { ...newVocab }]);
    setSelectedWordIndices(prev => [...prev, previewList.length]);
  };

  const handleDeleteRow = (index: number) => {
    setPreviewList(prev => prev.filter((_, i) => i !== index));
    setOriginalPreviewList(prev => prev.filter((_, i) => i !== index));
    setSelectedWordIndices(prev =>
      prev.filter(i => i !== index).map(i => (i > index ? i - 1 : i))
    );
  };

  const handleCreateSet = async () => {
    if (selectedWordIndices.length === 0) {
      setError('Vui lòng chọn ít nhất một từ vựng');
      return;
    }

    // Validate each selected word before calling the API
    const wordErrors: string[] = [];
    selectedWordIndices.forEach((i) => {
      const v = previewList[i];
      const label = v.word?.trim() ? `"${v.word}"` : `Dòng ${i + 1}`;
      if (!v.word?.trim()) {
        wordErrors.push(`${label}: Từ vựng không được để trống`);
      } else if (v.word.length > MAX_WORD_LENGTH) {
        wordErrors.push(`${label}: Từ vựng quá dài (tối đa ${MAX_WORD_LENGTH} ký tự)`);
      }
      if (!v.isExisting && !v.meaning?.trim()) {
        wordErrors.push(`${label}: Nghĩa tiếng Việt không được để trống`);
      } else if (v.meaning && v.meaning.length > MAX_MEANING_LENGTH) {
        wordErrors.push(`${label}: Nghĩa quá dài (tối đa ${MAX_MEANING_LENGTH} ký tự)`);
      }
      if (v.pronunciation && v.pronunciation.length > MAX_PRONUNCIATION_LENGTH) {
        wordErrors.push(`${label}: Phát âm quá dài (tối đa ${MAX_PRONUNCIATION_LENGTH} ký tự)`);
      }
      if (v.description && v.description.length > MAX_VOCAB_DESC_LENGTH) {
        wordErrors.push(`${label}: Mô tả quá dài (tối đa ${MAX_VOCAB_DESC_LENGTH} ký tự)`);
      }
      if (v.exampleSentence && v.exampleSentence.length > MAX_EXAMPLE_LENGTH) {
        wordErrors.push(`${label}: Câu ví dụ quá dài (tối đa ${MAX_EXAMPLE_LENGTH} ký tự)`);
      }
    });
    if (wordErrors.length > 0) {
      setError(wordErrors.join('\n'));
      return;
    }
    
    setError(null);
    setLoading(true);

    try {
      const formData = new FormData();
      formData.append('Title', title);
      formData.append('Description', description || '');
      formData.append('Theme', theme.toString());
      formData.append('DifficultyLevel', difficultyLevel.toString());
      formData.append('IsPublic', isPublic.toString());
      formData.append('IsActive', 'true');
      
      const vocabulariesToCreate = selectedWordIndices.map(i => previewList[i]);
      
      vocabulariesToCreate.forEach((v, idx) => {
        if (v.id) formData.append(`Vocabularies[${idx}].Id`, v.id.toString());
        formData.append(`Vocabularies[${idx}].IsExisting`, v.isExisting.toString());
        formData.append(`Vocabularies[${idx}].IsAiGenerated`, (v.isAiGenerated ?? false).toString());
        formData.append(`Vocabularies[${idx}].IsCustom`, (v.isCustom ?? false).toString());
        formData.append(`Vocabularies[${idx}].Word`, v.word || '');
        formData.append(`Vocabularies[${idx}].Meaning`, v.meaning || '');
        formData.append(`Vocabularies[${idx}].Pronunciation`, v.pronunciation || '');
        formData.append(`Vocabularies[${idx}].PartOfSpeech`, v.partOfSpeech || '');
        formData.append(`Vocabularies[${idx}].CefrLevel`, v.cefrLevel || '');
        formData.append(`Vocabularies[${idx}].Description`, v.description || '');
        formData.append(`Vocabularies[${idx}].ExampleSentence`, v.exampleSentence || '');
      });
      
      if (imageFile) {
        formData.append('ImageFile', imageFile);
      }

      const createResult = await aiCreateVocabularySet(formData);

      // Apply overrides for existing words that were edited
      const setId = createResult.vocabularySet.id;
      const overridePromises = selectedWordIndices
        .map(i => previewList[i])
        .filter(v => v.isExisting && v.id != null)
        .filter(v => {
          const orig = originalPreviewList.find(o => o.id === v.id);
          if (!orig) return false;
          return v.meaning !== orig.meaning || v.pronunciation !== orig.pronunciation
            || v.exampleSentence !== orig.exampleSentence || v.description !== orig.description;
        })
        .map(v => {
          const orig = originalPreviewList.find(o => o.id === v.id)!;
          return updateVocabularyInSet(setId, v.id!, {
            overrideMeaning: v.meaning !== orig.meaning ? v.meaning : null,
            overridePronunciation: v.pronunciation !== orig.pronunciation ? v.pronunciation : null,
            overrideExampleSentence: v.exampleSentence !== orig.exampleSentence ? v.exampleSentence : null,
            overrideDescription: v.description !== orig.description ? v.description : null,
          });
        });
      if (overridePromises.length > 0) {
        await Promise.allSettled(overridePromises);
      }

      setResult(createResult);
      setStep(4);
      // Signal the list page to refresh after creation
      localStorage.setItem('vocabSetListDirty', Date.now().toString());
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <AppendixPageFrame
      title="Tạo bộ từ vựng"
      subtitle={`Bước ${step} / 4`}
      backPath="/vocabularySet"
    >
      {loading && <LoadingScreen disableAudio={true} />}

      <div className={step === 3 ? "max-w-5xl mx-auto font-noto" : "max-w-2xl mx-auto font-noto"}>
        {error && (
          <div
            className="mb-4 p-3 border text-sm"
            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
          >
            {error.includes('\n') ? (
              <ul className="list-disc list-inside space-y-0.5 text-sm">
                {error.split('\n').map((line, i) => <li key={i}>{line}</li>)}
              </ul>
            ) : error}
          </div>
        )}

        {/* BƯỚC 1: THÔNG TIN BỘ TỪ VỰNG */}
        {step === 1 && (
          <div className="double-ink p-5 sm:p-6 flex flex-col gap-4" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink)' }}>
            <h2 className="font-display-serif text-lg font-bold border-b pb-2" style={{ borderColor: 'var(--ws-border-soft)' }}>
              Bước 1: Thông tin bộ từ vựng
            </h2>

            <div>
              <div className="flex justify-between items-baseline mb-1">
                <label className="text-xs font-semibold">Tiêu đề <span style={{ color: 'var(--ws-crimson)' }}>*</span></label>
                <span className="text-xs font-mono" style={{ color: title.length > MAX_TITLE_LENGTH ? 'var(--ws-crimson)' : 'var(--ws-ink-muted)' }}>
                  {title.length}/{MAX_TITLE_LENGTH}
                </span>
              </div>
              <input
                type="text"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Nhập tiêu đề bộ từ vựng"
                maxLength={MAX_TITLE_LENGTH}
                className="w-full p-2 border text-sm focus:outline-none"
                style={{
                  background: 'var(--ws-paper)',
                  borderColor: title.length > 0 && title.trim().length < 3 ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                  color: 'var(--ws-ink)',
                }}
              />
              {title.length > 0 && title.trim().length < 3 && (
                <p className="text-xs mt-1" style={{ color: 'var(--ws-amber)' }}>Tiêu đề phải có ít nhất 3 ký tự</p>
              )}
            </div>

            <div>
              <div className="flex justify-between items-baseline mb-1">
                <label className="text-xs font-semibold">Mô tả</label>
                <span className="text-xs font-mono" style={{ color: description.length > MAX_SET_DESC_LENGTH ? 'var(--ws-crimson)' : 'var(--ws-ink-muted)' }}>
                  {description.length}/{MAX_SET_DESC_LENGTH}
                </span>
              </div>
              <textarea
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Nhập mô tả (không bắt buộc)"
                maxLength={MAX_SET_DESC_LENGTH}
                className="w-full p-2 border text-sm focus:outline-none"
                style={{
                  background: 'var(--ws-paper)',
                  borderColor: description.length > MAX_SET_DESC_LENGTH ? 'var(--ws-crimson)' : 'var(--ws-border-soft)',
                  color: 'var(--ws-ink)',
                }}
                rows={3}
              />
            </div>

            <div>
              <label className="block text-xs font-semibold mb-1">Ảnh bìa bộ từ vựng</label>
              <input
                type="file"
                accept="image/*"
                onChange={handleImageChange}
                className="w-full p-2 border text-xs focus:outline-none"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold mb-1">Chủ đề</label>
                <select
                  value={theme}
                  onChange={(e) => setTheme(Number(e.target.value) as VocabularySetThemeEnum)}
                  className="w-full p-2 border text-sm focus:outline-none"
                  style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                >
                  {Object.entries(themeValues).map(([key, value]) => (
                    <option key={key} value={value}>{THEME_VI[key] ?? key}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block text-xs font-semibold mb-1">Độ khó</label>
                <select
                  value={difficultyLevel}
                  onChange={(e) => setDifficultyLevel(Number(e.target.value) as VocabularyDifficultyLevelEnum)}
                  className="w-full p-2 border text-sm focus:outline-none"
                  style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                >
                  <option value={difficultyValues.Beginner}>Dễ</option>
                  <option value={difficultyValues.Intermediate}>Vừa</option>
                  <option value={difficultyValues.Advanced}>Khó</option>
                </select>
              </div>
            </div>

            <label className="flex items-center gap-2 mt-1 cursor-pointer text-sm">
              <input
                type="checkbox"
                checked={isPublic}
                onChange={(e) => setIsPublic(e.target.checked)}
                className="h-4 w-4"
              />
              <span>Công khai cho mọi người học cùng</span>
            </label>

            <div className="flex justify-end mt-2">
              <button
                type="button"
                onClick={handleNextToStep2}
                className="px-5 py-2 border font-pixel text-xs font-bold"
                style={{ background: 'var(--ws-soul)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
              >
                Tiếp tục →
              </button>
            </div>
          </div>
        )}

        {/* BƯỚC 2: NHẬP TỪ VỰNG */}
        {step === 2 && (
          <div className="double-ink p-5 sm:p-6 flex flex-col gap-4" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink)' }}>
            <h2 className="font-display-serif text-lg font-bold border-b pb-2" style={{ borderColor: 'var(--ws-border-soft)' }}>
              Bước 2: Danh sách từ vựng
            </h2>
            <p className="text-xs leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
              Nhập danh sách từ vựng. {useAi ? 'Hệ thống AI tự động tạo nghĩa, IPA, mô tả và câu ví dụ cho từ mới.' : 'Các từ chưa có sẵn sẽ để trống để bạn tự điền.'}
            </p>

            {/* Toggle AI */}
            <div className="flex items-center justify-between p-3 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
              <div className="flex flex-col">
                <span className="text-sm font-semibold">Sử dụng AI sinh thông tin</span>
                <span className="text-xs mt-0.5" style={{ color: 'var(--ws-ink-muted)' }}>
                  {useAi ? 'AI sẽ tự động điền nghĩa, IPA, định nghĩa và câu ví dụ' : 'Bạn tự điền thông tin cho từng từ vựng'}
                </span>
              </div>
              <button
                type="button"
                onClick={() => setUseAi(prev => !prev)}
                className="relative inline-flex h-6 w-11 items-center border transition-colors"
                style={{
                  backgroundColor: useAi ? 'var(--ws-soul)' : 'var(--ws-paper-deep)',
                  borderColor: 'var(--ws-border-soft)',
                }}
              >
                <span
                  className={`inline-block h-4 w-4 transform bg-white shadow transition-transform ${
                    useAi ? 'translate-x-6' : 'translate-x-1'
                  }`}
                />
              </button>
            </div>

            <textarea
              value={wordsInput}
              onChange={(e) => setWordsInput(e.target.value)}
              placeholder="Nhập danh sách từ vựng (cách nhau bởi dấu phẩy hoặc dòng mới, ví dụ: apple, banana)"
              className="w-full p-3 border font-mono text-sm focus:outline-none"
              style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
              rows={7}
            />
            {(() => {
              const count = wordsInput.split(/[\n,]+/).map(l => l.trim()).filter(l => l.length > 0).length;
              return count > 0 ? (
                <p className="text-xs" style={{ color: count > MAX_WORDS_PER_REQUEST ? 'var(--ws-crimson)' : 'var(--ws-ink-muted)' }}>
                  {count} từ{count > MAX_WORDS_PER_REQUEST ? ` — vượt giới hạn ${MAX_WORDS_PER_REQUEST} từ` : ` / tối đa ${MAX_WORDS_PER_REQUEST}`}
                </p>
              ) : null;
            })()}

            {/* File upload */}
            <div className="flex flex-col gap-2">
              <div className="flex items-center gap-3">
                <div className="flex-1 border-t" style={{ borderColor: 'var(--ws-border-soft)' }} />
                <span className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>hoặc tải lên file</span>
                <div className="flex-1 border-t" style={{ borderColor: 'var(--ws-border-soft)' }} />
              </div>
              <label
                className="flex items-center gap-2 cursor-pointer w-fit px-3.5 py-2 border font-pixel text-xs"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15.172 7l-6.586 6.586a2 2 0 102.828 2.828l6.414-6.586a4 4 0 00-5.656-5.656l-6.415 6.585a6 6 0 108.486 8.486L20.5 13" />
                </svg>
                Chọn file .txt / .csv
                <input type="file" accept=".txt,.csv" onChange={handleFileUpload} className="hidden" />
              </label>
              <p className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>.txt: mỗi dòng 1 từ · .csv: cột đầu tiên là từ (tối đa 20 từ)</p>
              {fileError && <p className="text-xs" style={{ color: 'var(--ws-amber)' }}>{fileError}</p>}
            </div>

            <div className="flex justify-between mt-3">
              <button
                type="button"
                onClick={() => setStep(1)}
                className="px-4 py-2 border font-pixel text-xs"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
              >
                ← Quay lại
              </button>
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={handleSkipToStep3}
                  className="px-4 py-2 border font-pixel text-xs"
                  style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}
                  title="Bỏ qua bước nhập từ, thêm từ thủ công ở bước sau"
                >
                  Bỏ qua
                </button>
                <button
                  type="button"
                  onClick={handlePreview}
                  className="px-5 py-2 border font-pixel text-xs font-bold"
                  style={{
                    background: useAi ? 'var(--ws-soul)' : 'var(--ws-amber)',
                    borderColor: 'var(--ws-border)',
                    color: '#ffffff',
                  }}
                  disabled={loading}
                >
                  {useAi ? 'Phân tích bằng AI' : 'Tiếp tục →'}
                </button>
              </div>
            </div>
          </div>
        )}

        {/* BƯỚC 3: LỌC & CHỈNH SỬA TỪ VỰNG */}
        {step === 3 && (
          <div className="double-ink p-5 flex flex-col gap-4" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink)' }}>
            <div className="flex flex-wrap justify-between items-center gap-2 border-b pb-2" style={{ borderColor: 'var(--ws-border-soft)' }}>
              <h2 className="font-display-serif text-lg font-bold">Bước 3: Lọc &amp; Chỉnh sửa từ vựng</h2>
              <span
                className="font-pixel text-xs px-3 py-1 border"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-soul)' }}
              >
                Đã chọn: {selectedWordIndices.length} / {previewList.length} từ
              </span>
            </div>
            <p className="text-xs leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
              Chỉnh sửa trực tiếp nội dung trước khi lưu hoặc bỏ chọn các từ không cần thiết. Từ đánh dấu "Đã có sẵn" được tái sử dụng từ hệ thống.
            </p>

            <div className="overflow-x-auto border max-h-[56vh] overflow-y-auto book-scroll" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
              <table className="w-full text-left text-xs">
                <thead
                  className="font-pixel text-[11px] uppercase sticky top-0 z-10 border-b"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink-muted)' }}
                >
                  <tr>
                    <th scope="col" className="p-2.5 w-10 text-center">
                      <input
                        type="checkbox"
                        checked={selectedWordIndices.length === previewList.length && previewList.length > 0}
                        onChange={(e) => {
                          if (e.target.checked) setSelectedWordIndices(previewList.map((_, i) => i));
                          else setSelectedWordIndices([]);
                        }}
                        className="h-4 w-4"
                      />
                    </th>
                    <th scope="col" className="p-2.5 w-32">Từ vựng</th>
                    <th scope="col" className="p-2.5 w-36">Nghĩa VN</th>
                    <th scope="col" className="p-2.5 w-28">Phát âm</th>
                    <th scope="col" className="p-2.5 w-28">Loại từ</th>
                    <th scope="col" className="p-2.5 min-w-[180px]">Mô tả (EN)</th>
                    <th scope="col" className="p-2.5 min-w-[200px]">Câu ví dụ</th>
                    <th scope="col" className="p-2.5 w-10"></th>
                  </tr>
                </thead>
                <tbody>
                  {previewList.map((item, index) => {
                    const isSelected = selectedWordIndices.includes(index);
                    const isExisting = item.isExisting;

                    return (
                      <tr
                        key={index}
                        className={`border-b transition-colors ${!isSelected ? 'opacity-50' : ''}`}
                        style={{ borderColor: 'var(--ws-border-soft)' }}
                      >
                        <td className="p-2 text-center">
                          <input
                            type="checkbox"
                            checked={isSelected}
                            onChange={() => handleToggleSelectWord(index)}
                            className="h-4 w-4"
                          />
                        </td>
                        <td className="p-2">
                          <div className="flex flex-col gap-1">
                            {!isExisting ? (
                              <input
                                type="text"
                                value={item.word}
                                onChange={(e) => handleEditPreviewData(index, 'word', e.target.value)}
                                disabled={!isSelected}
                                placeholder="Nhập từ..."
                                className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50 font-bold"
                                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                              />
                            ) : (
                              <>
                                <span className="font-bold" style={{ color: 'var(--ws-ink)' }}>{item.word}</span>
                                <span
                                  className="text-[10px] border px-1 py-0.5 w-fit whitespace-nowrap"
                                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-emerald)', color: 'var(--ws-emerald)' }}
                                >
                                  Đã có sẵn
                                </span>
                              </>
                            )}
                          </div>
                        </td>
                        <td className="p-2">
                          <input
                            type="text"
                            value={item.meaning}
                            onChange={(e) => handleEditPreviewData(index, 'meaning', e.target.value)}
                            disabled={!isSelected}
                            className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                          />
                        </td>
                        <td className="p-2">
                          <input
                            type="text"
                            value={item.pronunciation}
                            onChange={(e) => handleEditPreviewData(index, 'pronunciation', e.target.value)}
                            disabled={!isSelected}
                            className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50 font-mono text-xs"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-soul)' }}
                          />
                        </td>
                        <td className="p-2">
                          {isExisting ? (
                            <span
                              className="inline-block px-2 py-0.5 border text-xs"
                              style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                            >
                              {item.partOfSpeech || '—'}
                            </span>
                          ) : (
                            <select
                              value={item.partOfSpeech}
                              onChange={(e) => handleEditPreviewData(index, 'partOfSpeech', e.target.value)}
                              disabled={!isSelected}
                              className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50 text-xs"
                              style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                            >
                              <option value="">-- Chọn --</option>
                              <option value="noun">Noun</option>
                              <option value="verb">Verb</option>
                              <option value="adjective">Adjective</option>
                              <option value="adverb">Adverb</option>
                              <option value="pronoun">Pronoun</option>
                              <option value="preposition">Preposition</option>
                              <option value="conjunction">Conjunction</option>
                              <option value="interjection">Interjection</option>
                              <option value="article">Article</option>
                              <option value="phrasal verb">Phrasal Verb</option>
                              <option value="idiom">Idiom</option>
                            </select>
                          )}
                        </td>
                        <td className="p-2">
                          <textarea
                            value={item.description}
                            onChange={(e) => handleEditPreviewData(index, 'description', e.target.value)}
                            disabled={!isSelected}
                            rows={2}
                            className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50 text-xs"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                          />
                        </td>
                        <td className="p-2">
                          <textarea
                            value={item.exampleSentence}
                            onChange={(e) => handleEditPreviewData(index, 'exampleSentence', e.target.value)}
                            disabled={!isSelected}
                            rows={2}
                            className="w-full border px-2 py-1 focus:outline-none disabled:opacity-50 text-xs italic"
                            style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                          />
                        </td>
                        <td className="p-2 text-center">
                          <button
                            type="button"
                            onClick={() => handleDeleteRow(index)}
                            className="transition-colors"
                            style={{ color: 'var(--ws-crimson)' }}
                            title="Xóa dòng này"
                          >
                            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                            </svg>
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            <button
              type="button"
              onClick={handleAddNewRow}
              className="flex items-center gap-1.5 font-pixel text-xs w-fit"
              style={{ color: 'var(--ws-soul)' }}
            >
              <span>+ Thêm từ mới</span>
            </button>

            <div className="flex justify-between mt-2">
              <button
                type="button"
                onClick={() => setStep(2)}
                className="px-4 py-2 border font-pixel text-xs"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                disabled={loading}
              >
                ← Quay lại
              </button>
              <button
                type="button"
                onClick={handleCreateSet}
                disabled={loading || selectedWordIndices.length === 0}
                className="px-5 py-2 border font-pixel text-xs font-bold disabled:opacity-50"
                style={{ background: 'var(--ws-emerald)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
              >
                Hoàn tất &amp; Lưu bộ từ vựng
              </button>
            </div>
          </div>
        )}

        {/* BƯỚC 4: KẾT QUẢ */}
        {step === 4 && result && (
          <div className="double-ink p-6 flex flex-col gap-5" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink)' }}>
            <div className="text-center">
              <div
                className="w-14 h-14 border-2 flex items-center justify-center mx-auto mb-3 font-pixel text-2xl"
                style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-emerald)', color: 'var(--ws-emerald)' }}
              >
                ✓
              </div>
              <h2 className="font-display-serif text-xl font-bold" style={{ color: 'var(--ws-emerald)' }}>
                Đã lưu bộ từ vựng mới.
              </h2>
              <p className="text-sm mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
                Bộ từ vựng <span className="font-bold" style={{ color: 'var(--ws-ink)' }}>{result.vocabularySet.title}</span> đã sẵn sàng.
              </p>
            </div>

            <div className="grid grid-cols-3 gap-3 text-center">
              <div className="p-3 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                <p className="font-pixel text-2xl font-bold" style={{ color: 'var(--ws-soul)' }}>{result.totalWords}</p>
                <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>Tổng số từ</p>
              </div>
              <div className="p-3 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                <p className="font-pixel text-2xl font-bold" style={{ color: 'var(--ws-emerald)' }}>{result.newlyCreated}</p>
                <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>Từ mới (AI)</p>
              </div>
              <div className="p-3 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                <p className="font-pixel text-2xl font-bold" style={{ color: 'var(--ws-amber)' }}>{result.alreadyExisted}</p>
                <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>Từ tái sử dụng</p>
              </div>
            </div>

            {result.failedWords.length > 0 && (
              <div className="p-3.5 border" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-crimson)' }}>
                <h3 className="text-xs font-bold mb-2" style={{ color: 'var(--ws-crimson)' }}>
                  Từ chưa xử lý được ({result.failedWords.length}):
                </h3>
                <div className="flex flex-wrap gap-1.5">
                  {result.failedWords.map((word, i) => (
                    <span
                      key={i}
                      className="text-xs px-2 py-0.5 border font-mono"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-ink)' }}
                    >
                      {word}
                    </span>
                  ))}
                </div>
              </div>
            )}

            <div className="flex justify-center mt-2">
              <button
                type="button"
                onClick={() => navigate(`/vocabularySet/${result.vocabularySet.id}`)}
                className="px-6 py-2.5 border font-pixel text-xs font-bold"
                style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
              >
                Mở trang chi tiết bộ từ vựng →
              </button>
            </div>
          </div>
        )}
      </div>
    </AppendixPageFrame>
  );
};

export default CreateVocabularySet;
