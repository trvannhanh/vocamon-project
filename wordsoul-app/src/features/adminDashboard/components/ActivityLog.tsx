import { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { getAllActivities } from '../../../services/user';
import type { ActivityLogDto } from '../../../types/UserDto';



const ActivityLog = () => {
  const { t, i18n } = useTranslation('common');
  const [activities, setActivities] = useState<ActivityLogDto[]>([]);
  const [loading, setLoading] = useState(true);
  const dateLocale = i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN';

  useEffect(() => {
    const fetchActivities = async () => {
      try {
        const data = await getAllActivities();
        setActivities(data);
      } catch (error) {
        console.error('Error fetching activities:', error);
      } finally {
        setLoading(false);
      }
    };
    fetchActivities();
  }, []);

  if (loading) return <div className="text-center">{t('buttons.loading')}</div>;

  return (
    <div className="bg-white p-6 rounded-lg shadow">
      <h2 className="text-2xl font-semibold mb-6">{t('admin.activity_log_title')}</h2>
      <div className="overflow-x-auto">
        <table className="min-w-full divide-y divide-gray-200">
          <thead className="bg-gray-50">
            <tr>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.user_col')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.action')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.details')}</th>
              <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">{t('admin.timestamp')}</th>
            </tr>
          </thead>
          <tbody className="bg-white divide-y divide-gray-200">
            {activities.map((activity) => (
              <tr key={activity.id}>
                <td className="px-6 py-4 whitespace-nowrap">{activity.username}</td>
                <td className="px-6 py-4 whitespace-nowrap">{activity.action}</td>
                <td className="px-6 py-4 whitespace-nowrap">{activity.details}</td>
                <td className="px-6 py-4 whitespace-nowrap">{new Date(activity.timestamp).toLocaleString(dateLocale)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};

export default ActivityLog;