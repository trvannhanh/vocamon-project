import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { motion, AnimatePresence } from 'framer-motion';
import { useTranslation } from 'react-i18next';
import { extractApiError } from '../../shared/errors';
import { toast } from '../../shared/toast';
import StatCard from '../../shared/components/UserProfile/StatCard';
import SrsStatsDashboard from '../../shared/components/UserDashboard/SrsStatsDashboard';
import ThemeRadarChart from '../../shared/components/UserDashboard/ThemeRadarChart';
import AchievementGrid from '../../shared/components/Achievement/AchievementGrid';
import { AppendixPageFrame } from '../../shared/components/book-shell';
import { useAuth } from '../../hooks/Auth/useAuth';
import { getUserProgress, purchaseStreakFreeze, updateUserProfile, uploadUserAvatar } from '../../services/user';
import type { UserProgressDto, UserDto } from '../../types/UserDto';

type ProfileTab = 'info' | 'stats' | 'achievements';
type AvatarType = 'default' | 'upload' | 'pet';

const DEFAULT_AVATARS = [
  { id: 'evee', name: 'Eevee', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778116/701889416_1310365154555281_7941044098437819807_n_naesig.jpg' },
  { id: 'gengar', name: 'Gengar', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778116/701581874_1310365194555277_7627812307086915054_n_wzzgzd.jpg' },
  { id: 'porygon', name: 'Porygon', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778115/701538282_1310365321221931_2191742099393852665_n_fprtin.jpg' },
  { id: 'margikarp', name: 'Magikarp', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778115/700235700_1310365191221944_5607345117887374664_n_el7afj.jpg' },
  { id: 'magnemite', name: 'Magnemite', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778115/700971038_1310365187888611_6763571970404301036_n_frlhhr.jpg' },
  { id: 'mew', name: 'Mew', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778115/700762888_1310365111221952_5462810914521868195_n_a6mb2l.jpg' },
  { id: 'sandshrew', name: 'Sandshrew', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778114/700224246_1310365231221940_4512420955309024739_n_o6hvim.jpg' },
  { id: 'mewtwo', name: 'Mewtwo', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778114/702525314_1310365281221935_8878335436240873076_n_esjy0g.jpg' },
  { id: 'jigglypuff', name: 'Jigglypuff', url: 'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778114/702134182_1310365394555257_8894057767693200629_n_tytccw.jpg' }
];

const ProfilePage: React.FC = () => {
  const { t, i18n } = useTranslation('dashboard');
  const { user, setUser } = useAuth();
  const [activeTab, setActiveTab] = useState<ProfileTab>('info');
  const [progress, setProgress] = useState<UserProgressDto | null>(null);
  const [loadingProgress, setLoadingProgress] = useState<boolean>(false);
  const [buyingFreeze, setBuyingFreeze] = useState<boolean>(false);

  // Edit profile states
  const [isEditModalOpen, setIsEditModalOpen] = useState<boolean>(false);
  const [newUsername, setNewUsername] = useState<string>('');
  const [selectedAvatarType, setSelectedAvatarType] = useState<AvatarType>('default');
  const [selectedDefaultAvatarUrl, setSelectedDefaultAvatarUrl] = useState<string>(DEFAULT_AVATARS[0].url);
  const [uploadFile, setUploadFile] = useState<File | null>(null);
  const [uploadPreview, setUploadPreview] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [successMsg, setSuccessMsg] = useState<string | null>(null);

  useEffect(() => {
    if (!user) return;

    // Prefill form values
    setNewUsername(user.username);

    // Determine avatar type
    const isDefault = DEFAULT_AVATARS.some(av => av.url === user.avatarUrl);
    if (isDefault && user.avatarUrl) {
      setSelectedAvatarType('default');
      setSelectedDefaultAvatarUrl(user.avatarUrl);
    } else if (user.avatarUrl) {
      // It's a custom avatar URL
      setSelectedAvatarType('upload');
      setUploadPreview(user.avatarUrl);
    } else {
      // No custom avatar, falls back to pet
      setSelectedAvatarType('pet');
    }

    const fetchProgress = async () => {
      setLoadingProgress(true);
      try {
        const data = await getUserProgress();
        const filledStats = Array.from({ length: 5 }, (_, i) => {
          const level = i;
          const found = data.vocabularyStats.find((s) => s.level === level);
          return { level, count: found ? found.count : 0 };
        });
        setProgress({ ...data, vocabularyStats: filledStats });
      } catch (err) {
        console.error('Failed to load user progress for profile page:', err);
      } finally {
        setLoadingProgress(false);
      }
    };

    fetchProgress();
  }, [user]);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files && e.target.files[0]) {
      const file = e.target.files[0];
      if (file.size > 5 * 1024 * 1024) {
        setErrorMsg(t('profile_page.err_image_size'));
        return;
      }
      setUploadFile(file);
      setUploadPreview(URL.createObjectURL(file));
      setErrorMsg(null);
    }
  };

  const handleSaveProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!user) return;

    if (!newUsername.trim()) {
      setErrorMsg(t('profile_page.err_empty_name'));
      return;
    }

    setIsSaving(true);
    setErrorMsg(null);
    setSuccessMsg(null);

    try {
      let finalAvatarUrl = user.avatarUrl;

      // Handle avatar updates
      if (selectedAvatarType === 'upload') {
        if (uploadFile) {
          const uploadRes = await uploadUserAvatar(uploadFile);
          finalAvatarUrl = uploadRes.avatarUrl;
        } else {
          finalAvatarUrl = uploadPreview || undefined;
        }
      } else if (selectedAvatarType === 'default') {
        finalAvatarUrl = selectedDefaultAvatarUrl;
      } else if (selectedAvatarType === 'pet') {
        finalAvatarUrl = 'clear'; // triggers fallback on backend
      }

      // Update full profile
      const updatedUser = await updateUserProfile(user.id, {
        username: newUsername.trim(),
        avatarUrl: finalAvatarUrl
      });

      // Update auth context state
      setUser(updatedUser as UserDto);
      setSuccessMsg(t('profile_page.save_success'));
      setTimeout(() => {
        setIsEditModalOpen(false);
        setSuccessMsg(null);
      }, 1500);
    } catch (err: unknown) {
      setErrorMsg(extractApiError(err).message);
    } finally {
      setIsSaving(false);
    }
  };

  if (!user) {
    return (
      <AppendixPageFrame title={t('profile_page.title_only')} backPath="/home">
        <div
          className="ledger-box p-6 max-w-md mx-auto text-center text-sm font-noto"
          style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-crimson)' }}
        >
          {t('profile_page.login_required')}
        </div>
      </AppendixPageFrame>
    );
  }

  return (
    <AppendixPageFrame
      title={user.username}
      subtitle={t('profile_page.subtitle', { level: user.level })}
      backPath="/home"
      headerActions={
        <button
          type="button"
          onClick={() => {
            setErrorMsg(null);
            setSuccessMsg(null);
            setNewUsername(user.username);
            setIsEditModalOpen(true);
          }}
          className="px-3.5 py-1.5 font-pixel text-xs font-bold border transition-opacity hover:opacity-90"
          style={{
            background: 'var(--ws-amber)',
            borderColor: 'var(--ws-border)',
            color: '#ffffff',
          }}
        >
          {t('profile_page.edit_btn')}
        </button>
      }
    >
      <div className="max-w-4xl mx-auto space-y-5 font-noto">
        {/* Identity Header Ledger */}
        <div className="double-ink p-4 flex flex-col sm:flex-row items-center gap-4" style={{ background: 'var(--ws-paper-alt)' }}>
          <div className="w-20 h-20 shrink-0 border-2 overflow-hidden" style={{ borderColor: 'var(--ws-brass)', background: 'var(--ws-paper)' }}>
            <img
              src={
                user.avatarUrl ??
                'https://res.cloudinary.com/dqpkxxzaf/image/upload/v1779778616/subtitute_jg49qb.jpg'
              }
              alt="avatar"
              className="w-full h-full object-cover pixelated"
            />
          </div>
          <div className="text-center sm:text-left min-w-0 flex-1">
            <h2 className="font-display-serif text-xl font-bold truncate" style={{ color: 'var(--ws-ink)' }}>
              {user.username}
            </h2>
            <p className="font-pixel text-xs mt-0.5" style={{ color: 'var(--ws-amber)' }}>
              {t('profile_page.researcher_level', { level: user.level })}
            </p>
            <p className="text-xs mt-0.5 truncate" style={{ color: 'var(--ws-ink-muted)' }}>
              {user.email}
            </p>
          </div>
        </div>

        {/* Parchment Tab Selector */}
        <div className="flex gap-2 border-b pb-3 flex-wrap" style={{ borderColor: 'var(--ws-border-soft)' }}>
          {[
            { id: 'info' as ProfileTab, label: t('profile_page.tabs.info') },
            { id: 'stats' as ProfileTab, label: t('profile_page.tabs.stats') },
            { id: 'achievements' as ProfileTab, label: t('profile_page.tabs.achievements') },
          ].map((tab) => {
            const active = activeTab === tab.id;
            return (
              <button
                key={tab.id}
                type="button"
                onClick={() => setActiveTab(tab.id)}
                className="px-4 py-1.5 font-pixel text-xs font-bold border transition-colors"
                style={
                  active
                    ? { background: 'var(--ws-soul)', borderColor: 'var(--ws-border)', color: '#ffffff' }
                    : { background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }
                }
              >
                {tab.label}
              </button>
            );
          })}
        </div>

        {/* Tab Content Areas */}
        <div>
          {activeTab === 'info' && (
            <motion.div
              initial={{ opacity: 0, x: -8 }}
              animate={{ opacity: 1, x: 0 }}
              className="space-y-5"
            >
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="ledger-box p-4" style={{ background: 'var(--ws-paper-alt)' }}>
                  <h3
                    className="font-display-serif text-base font-bold mb-3 border-b pb-1.5"
                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {t('profile_page.account_info_title')}
                  </h3>
                  <div className="text-xs space-y-2 leading-relaxed" style={{ color: 'var(--ws-ink)' }}>
                    <p>
                      <span className="font-semibold" style={{ color: 'var(--ws-ink-muted)' }}>{t('profile_page.role')}:</span>{' '}
                      {user.role.charAt(0).toUpperCase() + user.role.slice(1)}
                    </p>
                    <p>
                      <span className="font-semibold" style={{ color: 'var(--ws-ink-muted)' }}>{t('profile_page.joined_at')}:</span>{' '}
                      {new Date(user.createdAt).toLocaleDateString(i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN')}
                    </p>
                    <p>
                      <span className="font-semibold" style={{ color: 'var(--ws-ink-muted)' }}>{t('profile_page.status')}:</span>{' '}
                      <span className="font-semibold" style={{ color: user.isActive ? 'var(--ws-emerald)' : 'var(--ws-crimson)' }}>
                        {user.isActive ? t('profile_page.active') : t('profile_page.inactive')}
                      </span>
                    </p>
                  </div>
                </div>

                <div className="ledger-box p-4" style={{ background: 'var(--ws-paper-alt)' }}>
                  <h3
                    className="font-display-serif text-base font-bold mb-3 border-b pb-1.5"
                    style={{ borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {t('profile_page.summary_stats_title')}
                  </h3>
                  <div className="grid grid-cols-2 gap-2">
                    <StatCard iconKey="xp" label={t('profile_page.stat_xp')} value={user.totalXP} />
                    <StatCard iconKey="ap" label={t('profile_page.stat_ap')} value={user.totalAP} />
                    <StatCard iconKey="pets" label={t('profile_page.stat_pets')} value={user.petCount ?? 0} />
                    <StatCard iconKey="streak" label={t('profile_page.stat_streak')} value={user.streakDays} />
                  </div>
                  {user.isStreakAtRiskToday && user.streakDays > 0 && (
                    <p
                      className="mt-2.5 text-xs font-noto px-2.5 py-1.5 rounded border"
                      style={{
                        borderColor: 'var(--ws-brass)',
                        backgroundColor: 'var(--ws-paper)',
                        color: 'var(--ws-brass)',
                      }}
                    >
                      {t('profile_page.streak_at_risk_notice', { count: user.streakDays })}
                    </p>
                  )}
                  {user.wasStreakProtectedYesterday && (
                    <p
                      className="mt-2 text-xs font-noto px-2.5 py-1.5 rounded border"
                      style={{
                        borderColor: 'var(--ws-soul)',
                        backgroundColor: 'var(--ws-paper)',
                        color: 'var(--ws-soul)',
                      }}
                    >
                      {t('profile_page.streak_freeze_protected_notice')}
                    </p>
                  )}
                  <div
                    className="mt-3 pt-2.5 border-t flex flex-col gap-2 text-xs"
                    style={{ borderColor: 'var(--ws-border-soft)' }}
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-semibold" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('profile_page.streak_freeze_title')}
                      </span>
                      <span className="font-mono font-bold" style={{ color: 'var(--ws-soul)' }}>
                        {t('profile_page.streak_freeze_count', {
                          count: user.streakFreezeCount ?? 0,
                          max: user.maxStreakFreezes ?? 2,
                        })}
                      </span>
                    </div>
                    <div className="flex items-center justify-between gap-2 flex-wrap">
                      <span className="font-mono" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('profile_page.growth_material_balance', {
                          amount: user.growthMaterialBalance ?? 0,
                        })}
                      </span>
                      <button
                        type="button"
                        disabled={
                          buyingFreeze ||
                          (user.streakFreezeCount ?? 0) >= (user.maxStreakFreezes ?? 2) ||
                          (user.growthMaterialBalance ?? 0) < (user.streakFreezeCostGrowthMaterial ?? 30)
                        }
                        onClick={async () => {
                          if (!user || buyingFreeze) return;
                          setBuyingFreeze(true);
                          try {
                            const res = await purchaseStreakFreeze();
                            setUser({
                              ...user,
                              streakFreezeCount: res.streakFreezeCount,
                              maxStreakFreezes: res.maxStreakFreezes,
                              growthMaterialBalance: res.growthMaterialBalance,
                            });
                            toast.success(
                              t('profile_page.streak_freeze_purchased', {
                                count: res.streakFreezeCount,
                                max: res.maxStreakFreezes,
                              })
                            );
                          } catch (err: unknown) {
                            toast.error(extractApiError(err).message);
                          } finally {
                            setBuyingFreeze(false);
                          }
                        }}
                        className="px-2.5 py-1 border font-pixel text-[11px] font-bold cursor-pointer disabled:opacity-50"
                        style={{
                          borderColor: 'var(--ws-border)',
                          backgroundColor: 'var(--ws-paper)',
                          color: 'var(--ws-ink)',
                        }}
                      >
                        {buyingFreeze
                          ? t('profile_page.streak_freeze_buying')
                          : (user.streakFreezeCount ?? 0) >= (user.maxStreakFreezes ?? 2)
                            ? t('profile_page.streak_freeze_maxed')
                            : t('profile_page.streak_freeze_buy_btn', {
                                cost: user.streakFreezeCostGrowthMaterial ?? 30,
                              })}
                      </button>
                    </div>
                  </div>
                </div>
              </div>

              {/* Navigation shortcuts */}
              <div className="flex justify-center gap-3 pt-1">
                <Link
                  to="/community"
                  className="px-4 py-2 border font-pixel text-xs font-bold transition-colors"
                  style={{
                    background: 'var(--ws-soul)',
                    borderColor: 'var(--ws-border)',
                    color: '#ffffff',
                  }}
                >
                  {t('profile_page.leaderboard_link')}
                </Link>
                <Link
                  to="/pets"
                  className="px-4 py-2 border font-pixel text-xs font-bold transition-colors"
                  style={{
                    background: 'var(--ws-emerald)',
                    borderColor: 'var(--ws-border)',
                    color: '#ffffff',
                  }}
                >
                  {t('profile_page.vocadex_link')}
                </Link>
              </div>
            </motion.div>
          )}

          {activeTab === 'stats' && (
            <motion.div
              initial={{ opacity: 0, x: -8 }}
              animate={{ opacity: 1, x: 0 }}
              className="space-y-5"
            >
              {loadingProgress ? (
                <div className="text-center py-10 font-pixel text-xs animate-pulse" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('profile_page.loading_progress')}
                </div>
              ) : (
                <div className="space-y-5">
                  <SrsStatsDashboard progress={progress} />
                  {progress?.themePreferences && progress.themePreferences.length > 0 ? (
                    <ThemeRadarChart preferences={progress.themePreferences} />
                  ) : (
                    <div className="ledger-box p-5" style={{ background: 'var(--ws-paper-alt)' }}>
                      <h3 className="font-display-serif text-base font-bold mb-2" style={{ color: 'var(--ws-ink)' }}>
                        {t('profile_page.radar_empty_title')}
                      </h3>
                      <p className="font-noto text-xs text-center py-4" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('profile_page.radar_empty_desc')}
                      </p>
                    </div>
                  )}
                </div>
              )}
            </motion.div>
          )}

          {activeTab === 'achievements' && (
            <motion.div
              initial={{ opacity: 0, x: -8 }}
              animate={{ opacity: 1, x: 0 }}
            >
              <AchievementGrid />
            </motion.div>
          )}
        </div>
      </div>

      {/* Edit Profile Modal */}
      <AnimatePresence>
        {isEditModalOpen && (
          <div className="fixed inset-0 bg-black/75 flex items-center justify-center z-50 p-4 font-noto">
            <motion.div
              initial={{ scale: 0.94, opacity: 0 }}
              animate={{ scale: 1, opacity: 1 }}
              exit={{ scale: 0.94, opacity: 0 }}
              className="double-ink p-6 w-full max-w-lg relative max-h-[90vh] overflow-y-auto"
              style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}
            >
              <div className="text-center mb-5 border-b pb-3" style={{ borderColor: 'var(--ws-border-soft)' }}>
                <h2 className="font-display-serif text-lg font-bold" style={{ color: 'var(--ws-ink)' }}>
                  {t('profile_page.modal_title')}
                </h2>
              </div>

              <form onSubmit={handleSaveProfile} className="space-y-4">
                {errorMsg && (
                  <div
                    className="p-2.5 border text-xs"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-crimson)', color: 'var(--ws-crimson)' }}
                  >
                    {errorMsg}
                  </div>
                )}
                {successMsg && (
                  <div
                    className="p-2.5 border text-xs"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-emerald)', color: 'var(--ws-emerald)' }}
                  >
                    {successMsg}
                  </div>
                )}

                <div className="space-y-1">
                  <label className="font-pixel text-xs font-bold block" style={{ color: 'var(--ws-ink)' }}>
                    {t('profile_page.display_name')}
                  </label>
                  <input
                    type="text"
                    value={newUsername}
                    onChange={(e) => setNewUsername(e.target.value)}
                    maxLength={50}
                    className="w-full px-3 py-2 border text-sm focus:outline-none"
                    style={{
                      background: 'var(--ws-paper-alt)',
                      borderColor: 'var(--ws-border-soft)',
                      color: 'var(--ws-ink)',
                    }}
                    placeholder={t('profile_page.display_name_placeholder')}
                    disabled={isSaving}
                  />
                  <p className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                    {t('profile_page.display_name_hint')}
                  </p>
                </div>

                <div className="space-y-2">
                  <label className="font-pixel text-xs font-bold block" style={{ color: 'var(--ws-ink)' }}>
                    {t('profile_page.avatar_label')}
                  </label>

                  <div className="flex gap-1 p-1 border" style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}>
                    {[
                      { id: 'default' as AvatarType, label: t('profile_page.avatar_default') },
                      { id: 'upload' as AvatarType, label: t('profile_page.avatar_upload') },
                      { id: 'pet' as AvatarType, label: t('profile_page.avatar_pet') },
                    ].map((opt) => (
                      <button
                        key={opt.id}
                        type="button"
                        onClick={() => setSelectedAvatarType(opt.id)}
                        className="flex-1 py-1.5 text-center font-pixel text-xs transition-colors"
                        style={
                          selectedAvatarType === opt.id
                            ? { background: 'var(--ws-amber)', color: '#ffffff', fontWeight: 'bold' }
                            : { background: 'transparent', color: 'var(--ws-ink-muted)' }
                        }
                        disabled={isSaving}
                      >
                        {opt.label}
                      </button>
                    ))}
                  </div>

                  {selectedAvatarType === 'default' && (
                    <div
                      className="grid grid-cols-3 gap-2.5 p-3 border"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
                    >
                      {DEFAULT_AVATARS.map((av) => {
                        const selected = selectedDefaultAvatarUrl === av.url;
                        return (
                          <div
                            key={av.id}
                            onClick={() => {
                              if (!isSaving) setSelectedDefaultAvatarUrl(av.url);
                            }}
                            className="cursor-pointer p-2 border-2 flex flex-col items-center justify-center transition-all"
                            style={{
                              background: 'var(--ws-paper)',
                              borderColor: selected ? 'var(--ws-amber)' : 'var(--ws-border-soft)',
                            }}
                          >
                            <img src={av.url} alt={av.name} className="w-12 h-12 object-cover pixelated mb-1" />
                            <span className="text-xs text-center leading-tight truncate w-full" style={{ color: 'var(--ws-ink)' }}>
                              {av.name}
                            </span>
                          </div>
                        );
                      })}
                    </div>
                  )}

                  {selectedAvatarType === 'upload' && (
                    <div
                      className="flex flex-col items-center justify-center border-2 border-dashed p-4"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
                    >
                      <input
                        type="file"
                        accept="image/*"
                        onChange={handleFileChange}
                        className="hidden"
                        id="avatar-upload-file"
                        disabled={isSaving}
                      />
                      <label
                        htmlFor="avatar-upload-file"
                        className="cursor-pointer px-3 py-1.5 font-pixel text-xs border mb-2 text-center"
                        style={{
                          background: 'var(--ws-soul)',
                          borderColor: 'var(--ws-border)',
                          color: '#ffffff',
                        }}
                      >
                        {t('profile_page.choose_image')}
                      </label>
                      {uploadPreview ? (
                        <div className="text-center">
                          <img src={uploadPreview} alt="Preview" className="w-16 h-16 object-cover border-2 pixelated mx-auto" style={{ borderColor: 'var(--ws-amber)' }} />
                          <p className="text-xs mt-1" style={{ color: 'var(--ws-ink-muted)' }}>{t('profile_page.image_preview')}</p>
                        </div>
                      ) : (
                        <p className="text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('profile_page.image_hint')}</p>
                      )}
                    </div>
                  )}

                  {selectedAvatarType === 'pet' && (
                    <div
                      className="flex flex-col items-center justify-center border p-4 text-center space-y-1.5"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
                    >
                      <span className="text-xl">🐾</span>
                      <p className="text-xs leading-normal max-w-xs mx-auto" style={{ color: 'var(--ws-ink-muted)' }}>
                        {t('profile_page.pet_avatar_desc')}
                      </p>
                    </div>
                  )}
                </div>

                <div className="flex justify-end gap-2.5 pt-3 border-t" style={{ borderColor: 'var(--ws-border-soft)' }}>
                  <button
                    type="button"
                    onClick={() => {
                      if (!isSaving) setIsEditModalOpen(false);
                    }}
                    className="px-4 py-1.5 border font-pixel text-xs"
                    style={{
                      background: 'var(--ws-paper-alt)',
                      borderColor: 'var(--ws-border-soft)',
                      color: 'var(--ws-ink)',
                    }}
                    disabled={isSaving}
                  >
                    {t('profile_page.cancel')}
                  </button>
                  <button
                    type="submit"
                    className="px-4 py-1.5 border font-pixel text-xs font-bold flex items-center justify-center"
                    style={{
                      background: 'var(--ws-amber)',
                      borderColor: 'var(--ws-border)',
                      color: '#ffffff',
                    }}
                    disabled={isSaving}
                  >
                    {isSaving ? t('profile_page.saving') : t('profile_page.save_changes')}
                  </button>
                </div>
              </form>
            </motion.div>
          </div>
        )}
      </AnimatePresence>
    </AppendixPageFrame>
  );
};

export default ProfilePage;
