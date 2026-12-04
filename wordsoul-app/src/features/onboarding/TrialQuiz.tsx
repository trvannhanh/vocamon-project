import { useState, useCallback, useMemo } from 'react';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { PixelCloseIcon } from '../../shared/components/pixel-icons/PixelIcons';
import { QuestionPhaseEnum, QuestionTypeEnum, type QuizQuestionDto } from '../../types/LearningSessionDto';
import GameScreen from '../learningSession/components/GameScreen';
import AnswerScreen from '../learningSession/components/AnswerScreen';
import PokemonProgressBar from '../learningSession/components/PetProgressBar';

// Static Opening Arc words from Biome DailyLife (Hearthlane) — no API required
const getTrialQuestions = (isEn: boolean): QuizQuestionDto[] => [
  {
    vocabularyId: -1,
    questionType: QuestionTypeEnum.Flashcard,
    phase: QuestionPhaseEnum.Study,
    revealsAnswer: true,
    countsAsRecall: false,
    word: 'Lantern',
    meaning: isEn ? 'A portable lamp with a warm glass case' : 'Đèn lồng xách tay',
    pronunciation: '/ˈlæn.tɜːrn/',
    partOfSpeech: 'Noun',
    options: isEn
      ? ['A portable lamp with a warm glass case', 'A heavy iron key', 'A quiet window', 'A warm teacup']
      : ['Đèn lồng xách tay', 'Chìa khóa sắt', 'Cửa sổ yên tĩnh', 'Tách trà ấm'],
  },
  {
    vocabularyId: -2,
    questionType: QuestionTypeEnum.MultipleChoice,
    phase: QuestionPhaseEnum.Recognition,
    revealsAnswer: true,
    countsAsRecall: true,
    word: 'Kettle',
    meaning: isEn ? 'A metal pot used for boiling water' : 'Ấm đun nước',
    pronunciation: '/ˈket.əl/',
    partOfSpeech: 'Noun',
    options: isEn
      ? ['A wooden bench', 'A metal pot used for boiling water', 'A pocket notebook', 'A linen curtain']
      : ['Ghế gỗ', 'Ấm đun nước', 'Sổ tay bỏ túi', 'Rèm vải lanh'],
  },
  {
    vocabularyId: -3,
    questionType: QuestionTypeEnum.FillInBlank,
    phase: QuestionPhaseEnum.GuidedRecall,
    revealsAnswer: true,
    countsAsRecall: true,
    word: 'Morning',
    meaning: isEn ? 'The early part of the day after sunrise' : 'Buổi sáng',
    pronunciation: '/ˈmɔːr.nɪŋ/',
    partOfSpeech: 'Noun',
    options: isEn
      ? ['Late midnight', 'Quiet evening', 'The early part of the day after sunrise', 'Winter storm']
      : ['Nửa đêm', 'Buổi tối', 'Buổi sáng', 'Cơn bão mùa đông'],
  },
];

interface TrialQuizProps {
  onComplete: () => void;
  onExit?: () => void;
}

const TrialQuiz: React.FC<TrialQuizProps> = ({ onComplete, onExit }) => {
  const { t, i18n } = useTranslation('common');
  const isEn = i18n.language?.startsWith('en');
  const trialQuestions = useMemo(() => getTrialQuestions(isEn), [isEn]);
  const [questionIndex, setQuestionIndex] = useState(0);
  const [correctAnswered, setCorrectAnswered] = useState(0);
  const [showPopup, setShowPopup] = useState(false);
  const [answeredQuestion, setAnsweredQuestion] = useState<QuizQuestionDto | null>(null);

  const currentQuestion = trialQuestions[questionIndex] ?? null;
  const isFinished = questionIndex >= trialQuestions.length;
  const stepNum = Math.min(questionIndex + 1, trialQuestions.length);

  const handleAnswer = useCallback(
    async (
      question: QuizQuestionDto,
      answer: string,
      onResult?: (isCorrect: boolean) => void,
    ): Promise<boolean> => {
      const correct =
        question.questionType === QuestionTypeEnum.Flashcard
          ? answer.trim().toLowerCase() === 'viewed'
          : answer.trim().toLowerCase() === question.meaning?.toLowerCase();

      if (correct) setCorrectAnswered((c) => c + 1);
      onResult?.(correct);
      return correct;
    },
    [],
  );

  const loadNextQuestion = useCallback(() => {
    setQuestionIndex((i) => {
      const next = i + 1;
      if (next >= trialQuestions.length) {
        setTimeout(onComplete, 400);
      }
      return next;
    });
  }, [onComplete, trialQuestions.length]);

  const handleShowPopup = useCallback(
    (q: QuizQuestionDto) => {
      setAnsweredQuestion(q);
      setShowPopup(true);
      setTimeout(() => {
        setShowPopup(false);
        setAnsweredQuestion(null);
        loadNextQuestion();
      }, 2200);
    },
    [loadNextQuestion],
  );

  return (
    <div className="h-[100dvh] w-screen desk-bg flex flex-col items-center justify-center p-2.5 sm:p-4 relative overflow-hidden">
      {/* Top Field Route Strip */}
      <div className="w-full max-w-[1600px] flex items-center justify-between mb-2.5">
        <div
          className="px-3.5 py-1 font-pixel text-sm font-bold border"
          style={{
            backgroundColor: 'var(--ws-paper)',
            borderColor: 'var(--ws-border)',
            color: 'var(--ws-brass)',
          }}
        >
          {t('onboarding.step_field', { current: stepNum, total: trialQuestions.length })}
        </div>

        <button
          type="button"
          onClick={() => onExit?.()}
          className="desk-tool inline-flex items-center gap-1.5 px-3 py-1.5 font-pixel text-sm cursor-pointer"
        >
          <PixelCloseIcon size={14} />
          <span>{t('onboarding.exit')}</span>
        </button>
      </div>

      {/* Framed Field Encounter Slate */}
      <div className="w-full max-w-[1600px] flex-1 min-h-0 book-cover p-1.5 sm:p-2.5 flex flex-col overflow-hidden">
        <div
          className="flex-1 min-h-0 border-2 flex flex-col overflow-hidden"
          style={{
            backgroundColor: 'var(--ws-paper-back)',
            borderColor: 'var(--ws-border)',
          }}
        >
          <PokemonProgressBar
            currentCorrectAnswered={correctAnswered}
            maxQuestions={trialQuestions.length}
            catchRate={50 + correctAnswered * 15}
            encounteredPet={null}
          />

          <div
            className="flex-1 border-y-2 p-3 sm:p-4 min-h-0"
            style={{
              backgroundColor: 'var(--ws-paper-alt)',
              borderColor: 'var(--ws-border)',
            }}
          >
            <div
              className="h-full border-2 flex items-center justify-center"
              style={{
                backgroundColor: 'var(--ws-paper)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              {isFinished ? (
                <div className="font-pixel text-center text-lg font-bold" style={{ color: 'var(--ws-brass)' }}>
                  {t('onboarding.finish_field')}
                </div>
              ) : (
                <GameScreen question={currentQuestion} loading={false} error={null} />
              )}
            </div>
          </div>

          <div
            className="flex-1 p-3 sm:p-4 min-h-0"
            style={{ backgroundColor: 'var(--ws-paper-alt)' }}
          >
            <div
              className="h-full border-2 flex items-center justify-center"
              style={{
                backgroundColor: 'var(--ws-paper)',
                borderColor: 'var(--ws-border-soft)',
              }}
            >
              {!isFinished && (
                <AnswerScreen
                  question={currentQuestion}
                  loading={false}
                  error={null}
                  handleAnswer={handleAnswer}
                  showPopup={handleShowPopup}
                />
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Word summary sheet */}
      <AnimatePresence>
        {showPopup && answeredQuestion && (
          <motion.div
            className="fixed inset-0 bg-black/60 flex items-center justify-center z-50 p-4"
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
          >
            <motion.div
              className="double-ink p-6 sm:p-8 font-pixel text-center w-full max-w-md space-y-2"
              initial={{ scale: 0.9, y: 16 }}
              animate={{ scale: 1, y: 0 }}
              exit={{ scale: 0.9, y: 16 }}
            >
              <h2 className="text-3xl font-bold">{answeredQuestion.word}</h2>
              <p className="text-xl" style={{ color: 'var(--ws-brass)' }}>
                {answeredQuestion.meaning}
              </p>
              <p className="text-sm font-mono" style={{ color: 'var(--ws-ink-muted)' }}>
                {answeredQuestion.pronunciation || 'N/A'} · {answeredQuestion.partOfSpeech || 'N/A'}
              </p>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
};

export default TrialQuiz;
