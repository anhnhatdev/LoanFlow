import React from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import {
  LayoutDashboard,
  FilePlus,
  Files,
  CheckSquare,
  ShieldCheck,
  BarChart3,
  Settings,
} from 'lucide-react';

export const Sidebar: React.FC = () => {
  const { user } = useAuth();
  if (!user) return null;

  const getNavItems = () => {
    switch (user.role) {
      case 'Customer':
        return [
          { to: '/dashboard', label: 'My Applications', icon: LayoutDashboard },
          { to: '/loans/new', label: 'Apply for Loan', icon: FilePlus },
        ];
      case 'Reviewer':
        return [
          { to: '/reviewer/queue', label: 'Review Queue', icon: Files },
          { to: '/dashboard', label: 'All Applications', icon: LayoutDashboard },
        ];
      case 'Approver':
        return [
          { to: '/approver/queue', label: 'Approval Queue', icon: CheckSquare },
          { to: '/dashboard', label: 'All Applications', icon: LayoutDashboard },
        ];
      case 'Admin':
        return [
          { to: '/dashboard', label: 'Overview', icon: LayoutDashboard },
          { to: '/reviewer/queue', label: 'Review Queue', icon: Files },
          { to: '/approver/queue', label: 'Approval Queue', icon: CheckSquare },
          { to: '/admin/management', label: 'User & Assignment', icon: ShieldCheck },
          { to: '/admin/audit', label: 'Audit Logs', icon: BarChart3 },
        ];
      default:
        return [{ to: '/dashboard', label: 'Dashboard', icon: LayoutDashboard }];
    }
  };

  const navItems = getNavItems();

  return (
    <aside className="w-64 border-r border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900 flex flex-col justify-between p-4 min-h-[calc(100vh-4rem)]">
      <div className="space-y-1">
        <div className="px-3 py-2 text-xs font-semibold uppercase tracking-wider text-slate-400">
          Navigation
        </div>
        {navItems.map((item) => {
          const Icon = item.icon;
          return (
            <NavLink
              key={item.to}
              to={item.to}
              className={({ isActive }) =>
                `flex items-center space-x-3 px-3 py-2.5 rounded-xl font-medium text-sm transition-all ${
                  isActive
                    ? 'bg-blue-50 text-blue-700 dark:bg-blue-950/60 dark:text-blue-300 shadow-xs'
                    : 'text-slate-600 hover:bg-slate-50 dark:text-slate-400 dark:hover:bg-slate-800/60'
                }`
              }
            >
              <Icon className="w-4 h-4" />
              <span>{item.label}</span>
            </NavLink>
          );
        })}
      </div>

      <div className="border-t border-slate-100 dark:border-slate-800 pt-4">
        <div className="px-3 py-2 rounded-xl bg-slate-50 dark:bg-slate-800/40 border border-slate-100 dark:border-slate-800">
          <p className="text-xs font-medium text-slate-500">Connected as</p>
          <p className="text-xs font-bold text-slate-800 dark:text-slate-200 truncate">{user.email}</p>
        </div>
      </div>
    </aside>
  );
};
