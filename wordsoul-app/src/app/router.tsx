import { lazy, Suspense } from 'react';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { AuthProvider } from '../store/AuthProvider';
import { SettingsProvider } from '../store/SettingsProvider';
import { BookShellLayout } from '../shared/components/book-shell';

const ActivityLog = lazy(() => import('../features/adminDashboard/components/ActivityLog'));
const PetList = lazy(() => import('../features/adminDashboard/components/PetList'));
const UserDetail = lazy(() => import('../features/adminDashboard/components/UserDetail'));
const UserList = lazy(() => import('../features/adminDashboard/components/UserList'));
const VocabularySetList = lazy(() => import('../features/adminDashboard/components/VocabularySetList'));
const DashboardLayout = lazy(() => import('../features/adminDashboard/AdminDashboardLayout'));
const Home = lazy(() => import('../pages/Home'));
const UserDashboard = lazy(() => import('../pages/UserDashboard'));
const JournalPage = lazy(() => import('../pages/JournalPage'));
const ArenaSpreadPage = lazy(() => import('../pages/ArenaSpreadPage'));
const GoogleCallback = lazy(() => import('../features/auth/GoogleCallback'));
const Login = lazy(() => import('../features/auth/Login'));
const Register = lazy(() => import('../features/auth/Register'));
const BattleArena = lazy(() => import('../features/battle/BattleArena'));
const BattleArenaResult = lazy(() => import('../features/battle/BattleArenaResult'));
const PetSelector = lazy(() => import('../features/battle/PetSelector'));
const PvpBattleArena = lazy(() => import('../features/battle/PvpBattleArena'));
const PvpBattleResult = lazy(() => import('../features/battle/PvpBattleResult'));
const PvpMatchmaking = lazy(() => import('../features/battle/PvpMatchmaking'));
const PvpPetSelector = lazy(() => import('../features/battle/PvpPetSelector'));
const GymDetail = lazy(() => import('../features/gymLeader/GymDetail'));
const GymResult = lazy(() => import('../features/gymLeader/GymResult'));
const LearningSession = lazy(() => import('../features/learningSession/LearningSession'));
const Pets = lazy(() => import('../features/pets/Pets'));
const PronunciationPetSelect = lazy(() => import('../features/pronunciation/PronunciationPetSelect'));
const PronunciationSession = lazy(() => import('../features/pronunciation/PronunciationSession'));
const ProfilePage = lazy(() => import('../features/userProfile/ProfilePage'));
const CreateVocabularySet = lazy(() => import('../features/vocabularySet/CreateVocabularySet'));
const VocabularySet = lazy(() => import('../features/vocabularySet/VocabularySet'));
const VocabularySetDetail = lazy(() => import('../features/vocabularySet/VocabularySetDetail'));
const DesignSystemShowcase = import.meta.env.DEV
  ? lazy(() => import('../pages/DesignSystemShowcase'))
  : null;

const routeFallback = (
  <div
    className="min-h-screen flex items-center justify-center font-pixel text-xs"
    style={{ backgroundColor: 'var(--ws-bg-canvas)', color: 'var(--ws-ink)' }}
  >
    Loading...
  </div>
);

export function AppRouter() {
  return (
    <BrowserRouter>
      <SettingsProvider>
        <AuthProvider>
          <Suspense fallback={routeFallback}>
            <Routes>
              {/* Layer 0: Desk landing, Onboarding, & Sealed Book Cover Auth */}
              <Route path="/" element={<Home />} />
              <Route path="/login" element={<Login />} />
              <Route path="/register" element={<Register />} />
              <Route path="/auth/callback" element={<GoogleCallback />} />

              {/* Layer 1: Grimoire Book OS (Chapters I-V + In-Book Appendices) */}
              <Route element={<BookShellLayout />}>
                <Route path="/home" element={<UserDashboard />} />
                <Route path="/journal" element={<JournalPage />} />
                <Route path="/vocabularySet" element={<VocabularySet />} />
                <Route path="/vocabularySet/:id" element={<VocabularySetDetail />} />
                <Route path="/vocabulary-sets/create" element={<CreateVocabularySet />} />
                <Route path="/profile" element={<ProfilePage />} />

                <Route path="/pets/:id?" element={<Pets />} />

                <Route path="/gym" element={<ArenaSpreadPage initialRightPane="pvp" />} />
                <Route path="/gym/:gymId" element={<GymDetail />} />
                <Route path="/gym/:gymId/pets" element={<PetSelector />} />
                <Route path="/gym/battle/:sessionId/result" element={<GymResult />} />

                <Route path="/pvp" element={<ArenaSpreadPage initialRightPane="pvp" />} />
                <Route path="/pvp/pets" element={<PvpPetSelector />} />
                <Route path="/pvp/matchmaking" element={<PvpMatchmaking />} />
                <Route path="/community" element={<ArenaSpreadPage initialRightPane="community" />} />

                <Route path="/pronunciation" element={<PronunciationPetSelect />} />

                {import.meta.env.DEV && DesignSystemShowcase && (
                  <Route path="/design-system" element={<DesignSystemShowcase />} />
                )}
              </Route>

              {/* Layer 2: Full-screen Focus Modes Outside the Book */}
              <Route path="/learningSession/:id" element={<LearningSession />} />
              <Route path="/arena/:sessionId" element={<BattleArena />} />
              <Route path="/arena/:sessionId/result" element={<BattleArenaResult />} />
              <Route path="/pvp/arena/:sessionId" element={<PvpBattleArena />} />
              <Route path="/pvp/arena/:sessionId/result" element={<PvpBattleResult />} />
              <Route path="/pronunciation/session" element={<PronunciationSession />} />

              {/* Admin */}
              <Route path="/admin" element={<DashboardLayout />}>
                <Route index element={<UserList />} />
                <Route path="users/:userId" element={<UserDetail />} />
                <Route path="activities" element={<ActivityLog />} />
                <Route path="vocabulary-sets" element={<VocabularySetList />} />
                <Route path="pets" element={<PetList />} />
              </Route>
            </Routes>
          </Suspense>
        </AuthProvider>
      </SettingsProvider>
    </BrowserRouter>
  );
}