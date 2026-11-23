import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useParams } from 'react-router-dom';
import {
  getUserById,
  updateUser,
  assignRoleToUser,
  removeRoleFromUser,
  getUserActivities,
} from '../../../services/user';
import type { ActivityLogDto, UserDto } from '../../../types/UserDto';
import { extractApiError } from '../../../shared/errors';
import { toast } from '../../../shared/toast';



const UserDetail = () => {
  const { t, i18n } = useTranslation('common');
  const { userId } = useParams<{ userId: string }>();
  const [user, setUser] = useState<UserDto | null>(null);
  const [activities, setActivities] = useState<ActivityLogDto[]>([]);
  const [role, setRole] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const fetchData = async () => {
      try {
        const userData = await getUserById(Number(userId));
        const activitiesData = await getUserActivities(Number(userId));
        setUser(userData);
        setActivities(activitiesData);
      } catch (error) {
        toast.error(extractApiError(error).message);
      } finally {
        setLoading(false);
      }
    };
    fetchData();
  }, [userId]);

  const handleUpdate = async () => {
    if (user) {
      try {
        await updateUser(Number(userId), user);
        toast.success(t('admin.user_updated'));
      } catch (error: unknown) {
        toast.error(extractApiError(error).message);
      }
    }
  };

  const handleAssignRole = async () => {
    if (role && user) {
      try {
        await assignRoleToUser(Number(userId), role);
        setUser({ ...user, role });
        toast.success(t('admin.role_assigned'));
      } catch (error: unknown) {
        toast.error(extractApiError(error).message);
      }
    }
  };

  const handleRemoveRole = async () => {
    if (user?.role && user.role !== 'User') {
      try {
        await removeRoleFromUser(Number(userId), user.role);
        setUser({ ...user, role: 'User' });
        toast.success(t('admin.role_removed'));
      } catch (error: unknown) {
        toast.error(extractApiError(error).message);
      }
    }
  };

  if (loading) return <div className="text-center">{t('buttons.loading')}</div>;

  return (
    <div className="bg-white p-6 rounded-lg shadow">
      <h2 className="text-2xl font-semibold mb-6">{t('admin.user_details_title', { id: userId })}</h2>
      {user && (
        <div>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div className="mb-4">
              <label className="block text-sm font-medium text-gray-700">{t('admin.username')}</label>
              <input
                type="text"
                value={user.username}
                onChange={(e) => setUser({ ...user, username: e.target.value })}
                className="mt-1 block w-full border-gray-300 rounded-md shadow-sm"
              />
            </div>
            <div className="mb-4">
              <label className="block text-sm font-medium text-gray-700">{t('admin.role')}</label>
              <p className="mt-1">{user.role}</p>
              <input
                type="text"
                value={role}
                onChange={(e) => setRole(e.target.value)}
                placeholder={t('admin.role_placeholder')}
                className="mt-2 block w-full border-gray-300 rounded-md shadow-sm"
              />
              <div className="mt-2">
                <button
                  onClick={handleAssignRole}
                  className="bg-amber-600 text-white px-4 py-2 rounded-md hover:bg-amber-700 font-pixel text-xs"
                >
                  {t('admin.assign_role')}
                </button>
                {user.role !== 'User' && (
                  <button
                    onClick={handleRemoveRole}
                    className="ml-2 bg-red-600 text-white px-4 py-2 rounded-md hover:bg-red-700"
                  >
                    {t('admin.remove_role')}
                  </button>
                )}
              </div>
            </div>
          </div>
          <button
            onClick={handleUpdate}
            className="mt-4 bg-green-600 text-white px-4 py-2 rounded-md hover:bg-green-700"
          >
            {t('admin.save_changes')}
          </button>
        </div>
      )}
      <h3 className="text-xl font-semibold mt-6 mb-4">{t('admin.activities')}</h3>
      <div className="overflow-x-auto">
        <table className="min-w-full divide-y divide-gray-200">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.action')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.details')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.timestamp')}</th>
            </tr>
          </thead>
          <tbody className="bg-white divide-y divide-gray-200">
            {activities.map((activity) => (
              <tr key={activity.id}>
                <td className="px-6 py-4 whitespace-nowrap">{activity.action}</td>
                <td className="px-6 py-4 whitespace-nowrap">{activity.details}</td>
                <td className="px-6 py-4 whitespace-nowrap">{new Date(activity.timestamp).toLocaleString(i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN')}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};

export default UserDetail;
