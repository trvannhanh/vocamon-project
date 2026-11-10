# WordSoul (Vocamon) - Project Status Report

This document provides a comprehensive overview of the current development status, architecture, and feature implementations for both the **backend** (`WordSoulApi`) and **main frontend web application** (`wordsoul-app`) of the WordSoul ecosystem.

---

## 1. System Architecture & Tech Stack

### 1.1 Backend: `WordSoulApi`
The backend is designed using **Clean / Onion Architecture**, ensuring separation of concerns, testability, and maintainability.

*   **Runtime & Framework:** .NET 10 (LTS) / ASP.NET Core 10
*   **Database:** SQL Server / Azure SQL Database using Entity Framework Core (EF Core 10) Code-First.
*   **Real-time Communication:** SignalR Hubs for PvP battles (`BattleHub`) and notifications (`NotificationHub`).
*   **Authentication & Identity:** JWT Bearer tokens + Google OAuth 2.0 integration.
*   **Cache Layer:** In-memory cache + Redis (`StackExchange.Redis`) caching for high-speed lookup (e.g., AI vocabulary assistance caching).
*   **Background Processing:** Hosted Services (`BackgroundService`) for matchmaking, reminders, push notifications, and daily analysis.
*   **External Service Integrations:**
    *   **Cloudinary:** Media asset storage (e.g., user avatars, pet images).
    *   **Firebase Admin SDK:** Real-time push notifications.
    *   **Azure Speech Service:** Text-to-Speech (TTS) generation for the vocabulary listening stage.
    *   **Gemini AI Service:** Dynamic AI vocabulary generation and explanations.
    *   **Unsplash API:** Automated image lookups for vocabulary words.
    *   **SendGrid:** Email notifications and study reminders.
*   **Developer Tooling:** Serilog (with file rolling and console outputs), Scalar (OpenAPI v1) for API documentation.

### 1.2 Frontend: `wordsoul-app`
A modern Single Page Application (SPA) designed to be highly interactive, responsive, and engaging.

*   **Core Library & Compiler:** React 19 + TypeScript + Vite
*   **Styling:** Tailwind CSS v4.0 (utilizing the new `@tailwindcss/vite` compiler integration)
*   **Routing:** React Router v7
*   **State Management:** Redux Toolkit (global app state) & Context API (`AuthProvider` for auth state)
*   **Real-time Connection:** `@microsoft/signalr`
*   **Visuals & Animations:** Framer Motion for smooth transitions, TSParticles for interactive background effects.
*   **Data Visualization:** Recharts + Chart.js for learning analytics and progress charts.
*   **HTTP Client:** Axios with request/response interceptors (handling token authorization and automatic renewal).

---

## 2. Database Schema & Domain Entities (`WordSoul.Domain`)

The database consists of 31 tables defining the game-design logic and learning telemetry:

| Category | Domain Entities | Description |
|---|---|---|
| **User & Security** | `User`, `UserGroup`, `UserGroupMember`, `ActivityLog` | Handles authentication, profile data, preferred study patterns, social groups, and audit trails. |
| **Vocabulary & SRS** | `Vocabulary`, `VocabularySet`, `SetVocabulary`, `UserVocabularySet`, `UserVocabularyProgress`, `VocabularyReviewHistory` | Stores words (definitions, pronunciations, audio), custom/system sets, and spaced repetition metrics. |
| **Pets & Inventory** | `Pet`, `UserOwnedPet`, `SetRewardPet`, `Item`, `UserItem` | Manages collectible pets, pet level/stats/experience, set completion rewards, and virtual inventory items. |
| **Learning Engine** | `LearningSession`, `SessionVocabulary`, `AnswerRecord` | Tracks ongoing learning sessions, question sequences, and detailed answer response history. |
| **Gamification** | `GymLeader`, `GymLeaderPet`, `UserGymProgress`, `DailyQuest`, `UserDailyQuest`, `Achievement`, `UserAchievement` | Powering the progression loops (PvE Gym battles, dynamic daily tasks, and lifetime milestones). |
| **Battles & PvP** | `BattleSession`, `BattlePetState`, `BattleRound` | Manages active combat sessions (against Gym Leaders or other users), health pools, and round actions. |
| **Infrastructure** | `Notification`, `SystemConfiguration`, `SystemLog` | System-wide config thresholds, backend server logging database, and app notifications. |

---

## 3. Core Engine Implementations

### 3.1 Spaced Repetition System (SRS)
Powered by the **SuperMemo-2 (SM-2)** algorithm (`SRSAlgorithm.cs`), the engine calculates learning intervals for review cycles based on user performance quality $q \in [0, 5]$:
*   **Ease Factor ($EF$):** Dynamically adjusts based on answer rating ($q$). If $q < 3$, the review cycle resets to a lapse state.
*   **Interval ($I$):** Calculated adaptively to stretch intervals for mastered words and shorten them for difficult ones.
*   **Review History:** Logged inside `VocabularyReviewHistory` to plot learning retention curve analytics.

### 3.2 4-Stage Learning Interface
When starting a session via `LearningSession.tsx` and `LearningSessionController.cs`, learners go through a multi-sensory funnel:
1.  **Flashcard Stage:** Passive review showing the spelling, IPA, audio, definition, usage, and AI-generated image.
2.  **Fill-in-the-Blank Stage:** Active recall to type missing characters or words.
3.  **Multiple Choice Stage:** Fast-paced selection from distractor definitions.
4.  **Listening Stage:** Audio-only prompt generated via Azure Speech SDK requiring text input.

### 3.3 Battle & Duel Engine
Combat occurs in both PvE (Gym) and real-time PvP (Arena). Damage calculation in `ArenaBattleService.cs` combines learning speed and accuracy:
$$\text{Damage} = \text{BasePower} \times \text{TypeEffectiveness} \times \frac{\text{AccuracyScore}}{\text{MaxScore}} \times \text{SpeedBonus}(\text{elapsedMs})$$
*   **Type Elements:** Fire, Water, Grass, and Electric type-matrix advantage matching.
*   **Real-time PvP Matchmaking:** Matchmaking queue is managed by `MatchmakingQueueService` (Singleton) and backed by a background worker `MatchmakingWorker.cs`. It pairs players and notifies them over `BattleHub`.
*   **Real-time Combat Sync:** Real-time questions are pushed to both clients over SignalR. Each user submits answers, and results are synchronized instantly.

---

## 4. Frontend Route & Feature Status

All major routes and components mapped inside `App.tsx` are structured under specific modules:

### 4.1 Authenticated / Unauthenticated Core
*   `/login` & `/register`: Clean modern glassmorphism panels featuring standard form validation.
*   `/auth/callback`: Handles Google OAuth redirects to retrieve and save JWT tokens in cookie store.
*   `/home` (`UserDashboard.tsx`): Displays current levels, pet showcase, active daily quests, and weekly learning graphs.
*   `/profile`: Configures account settings, views statistics, and showcases unlocked achievement badges.

### 4.2 Spaced Repetition & Set Customization
*   `/vocabularySet`: List of vocabulary sets (Pre-built TOEFL/IELTS or user-customized sets).
*   `/vocabularySet/:id`: Set metadata, word list review, completion rewards (pets/items), and "Learn Now" navigation.
*   `/vocabulary-sets/create`: Custom set builder where users can enter words, query Gemini AI for definitions, or search Unsplash images.
*   `/learningSession/:id`: Interactive learning UI with Framer Motion transitions, timer pressure, and success states.

### 4.3 Pets & Inventory
*   `/pets`: A Grid view of the user's pet collection. Shows elements, level, and stats.
*   `/pets/:id`: Detailed view of a pet featuring level-up functions, evolution stages, and stat configurations.

### 4.4 PvE Gym Circuit
*   `/gym`: Interactive geographical map listing Gym Leaders (e.g., Fire Gym, Grass Gym) categorized by difficulty.
*   `/gym/:gymId`: Gym Leader details, types, and reward lists.
*   `/gym/:gymId/pets`: Selector interface to select up to 3 owned pets for the upcoming battle.
*   `/gym/battle/:sessionId/result`: Shows battle outcome, experience gains, leveling notifications, and item drops.

### 4.5 Real-time PvP Arena
*   `/pvp`: PvP Lobby displaying matchmaking status, leaderboard standings, and battle history.
*   `/pvp/pets`: Select matching pet lineup.
*   `/pvp/matchmaking`: Beautiful matchmaking radar and timer waiting for the `MatchmakingWorker` to pair opponents.
*   `/pvp/arena/:sessionId`: Real-time quiz battle screen showing active health bars, pet models, elemental attack animations, and real-time choice selection.
*   `/pvp/arena/:sessionId/result`: PvP outcome summarizing combat rating changes, earned Arena Points (AP), and MVP highlights.

### 4.6 Administration Layout (`/admin`)
An integrated Admin interface to manage the platform's core content:
*   `/admin`: Default user management grid featuring search, role alteration, and status toggles.
*   `/admin/users/:userId`: Exhaustive user detail view displaying full logs, owned pets, and inventory.
*   `/admin/activities`: Global platform audit logs, tracking database updates, logins, and anomalies.
*   `/admin/vocabulary-sets`: Vocabulary sets database builder and vocabulary manager.
*   `/admin/pets`: Pet template editor to configure base attributes, sprites, and evolution thresholds.

---

## 5. Active Backend Background Workers

The application runs several continuous background workers to automate operations:
1.  `NotificationBackgroundService`: Aggregates due study events and schedules real-time notification pushes.
2.  `EmailReminderBackgroundService`: Sends daily emails reminding users of their outstanding vocabulary reviews.
3.  `SmartTimingAnalyzerWorker`: Analyzes users' learning history over the last 30 days to calculate their preferred daily study hour.
4.  `SystemLogBackgroundWorker` & `LogCleanupBackgroundWorker`: Batches system performance logs into the database and handles retention cleanup schedules.
5.  `MatchmakingWorker`: Background queue listener coordinating waiting SignalR clients into active `BattleSession` games.

---

## 6. Development Status Summary

*   **Database Structure:** Completed. DB seeding python scripts (`seed_system_data.py`, `seed_vocabularies.py`, `seed_pokemon_gen1.py`, `seed_pokemon_gen2.py`) are fully functional.
*   **Authentication & Security:** JWT and Google OAuth are integrated and operational.
*   **Core SRS Logic:** SM-2 logic is fully tested and verified via integration tests.
*   **SignalR Real-Time Layer:** Matchmaking, real-time battle state sync, and real-time push notifications are fully configured.
*   **AI & External Services:** Gemini AI assistance and Azure Speech Integration are wired up in services.
*   **Frontend UI/UX:** Responsive layouts built with Tailwind CSS v4 and Framer Motion. Main dashboard, learning flows, pet managers, and PvP battle interface are active and connected.
