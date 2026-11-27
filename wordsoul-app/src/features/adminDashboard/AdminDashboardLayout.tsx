import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Outlet, Link, useLocation } from 'react-router-dom';
import { Menu, X } from 'lucide-react';

const DashboardLayout = () => {
  const { t } = useTranslation('common');
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);
  const location = useLocation();

  const navItems = [
    { path: '/admin', label: t('admin.nav_users') },
    { path: '/admin/vocabulary-sets', label: t('admin.nav_vocabulary_sets') },
    { path: '/admin/vocabularies', label: t('admin.nav_vocabularies') },
    { path: '/admin/pets', label: t('admin.nav_pets') },
    { path: '/admin/activities', label: t('admin.nav_activities') },
  ];

  return (
    <div className="flex h-screen bg-gray-100 relative">
      {/* Sidebar */}
      <div
        className={`fixed inset-y-0 left-0 transform ${isSidebarOpen ? 'translate-x-0' : '-translate-x-full'
          } md:relative md:translate-x-0 w-64 bg-blue-800 text-white transition duration-200 ease-in-out z-50 md:z-auto`}
      >
        <div className="p-4">
          <h2 className="text-2xl font-bold">{t('admin.panel_title')}</h2>
          <button
            onClick={() => setIsSidebarOpen(false)}
            className="md:hidden absolute top-4 right-4 text-white"
            aria-label={t('buttons.close')}
          >
            <X size={24} />
          </button>
        </div>
        <nav className="mt-6">
          {navItems.map((item) => (
            <Link
              key={item.path}
              to={item.path}
              className={`block px-4 py-2 hover:bg-blue-700 ${location.pathname === item.path ? 'bg-blue-700' : ''
                }`}
            >
              {item.label}
            </Link>
          ))}
        </nav>
      </div>

      {/* Main Content */}
      <div className="flex-1 flex flex-col overflow-hidden">
        {/* Header */}
        <header className="bg-white shadow p-4 flex justify-between items-center md:hidden">
          <button onClick={() => setIsSidebarOpen(true)} className="text-blue-600" aria-label={t('admin.panel_title')}>
            <Menu size={24} />
          </button>
          <h1 className="text-xl font-semibold">{t('admin.dashboard_title')}</h1>
        </header>

        {/* Content Area */}
        <main className="flex-1 overflow-y-auto p-4">
          <div className="mb-4 rounded-md border border-amber-300 bg-amber-50 px-4 py-2 text-xs text-amber-900">
            <strong>Legacy Admin Notice:</strong> This embedded <code>/admin</code> panel is deprecated and limited. Please use the standalone <strong>wordsoul-admin</strong> application for full Single &amp; Bulk management.
          </div>
          <Outlet />
        </main>
      </div>
    </div>
  );
};

export default DashboardLayout;