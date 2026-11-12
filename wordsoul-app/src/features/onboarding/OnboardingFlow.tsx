import { AnimatePresence, motion } from 'framer-motion';
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import PrologueIntro from './PrologueIntro';
import TrialQuiz from './TrialQuiz';
import StarterPicker from './StarterPicker';

type Step = 'intro' | 'quiz' | 'pick' | 'atlas_gift';

interface OnboardingFlowProps {
  onClose?: () => void;
}

const OnboardingFlow: React.FC<OnboardingFlowProps> = ({ onClose }) => {
  const { t } = useTranslation('common');
  const navigate = useNavigate();
  const [step, setStep] = useState<Step>('intro');
  const [pickedPetId, setPickedPetId] = useState<number | null>(null);

  const introDialog = t('onboarding.intro_lines', { returnObjects: true }) as string[];
  const atlasGiftDialog = t('onboarding.atlas_gift_lines', { returnObjects: true }) as string[];

  const handlePickComplete = (petId: number) => {
    localStorage.setItem('onboarding_starter_pet_id', String(petId));
    setPickedPetId(petId);
    setStep('atlas_gift');
  };

  return (
    <AnimatePresence mode="wait">
      <motion.div
        key={step}
        className="fixed inset-0 z-[9999]"
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        transition={{ duration: 0.25 }}
      >
        {step === 'intro' && (
          <PrologueIntro
            dialog={Array.isArray(introDialog) ? introDialog : []}
            speakerName={t('onboarding.speaker')}
            onStart={() => setStep('quiz')}
            onStartLabel={t('onboarding.start_encounter')}
            onExit={onClose}
          />
        )}

        {step === 'quiz' && (
          <TrialQuiz
            onComplete={() => setStep('pick')}
            onExit={onClose}
          />
        )}

        {step === 'pick' && <StarterPicker onPicked={handlePickComplete} />}

        {step === 'atlas_gift' && (
          <PrologueIntro
            dialog={Array.isArray(atlasGiftDialog) ? atlasGiftDialog : []}
            speakerName={t('onboarding.speaker')}
            showAtlasToken
            pickedPetId={pickedPetId}
            onStart={() => navigate('/register')}
            onStartLabel={t('onboarding.cta_sign_cover')}
            onExit={onClose}
          />
        )}
      </motion.div>
    </AnimatePresence>
  );
};

export default OnboardingFlow;
