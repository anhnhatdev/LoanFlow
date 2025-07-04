import React, { useState, useEffect } from 'react';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanStatusHistory, PaginatedList } from '../../types/loan';
import { Badge } from '../../components/common/Badge';
import { History, ChevronLeft, ChevronRight, User, Clock } from 'lucide-react';
import { format } from 'date-fns';

export const AdminAudit: React.FC = () => {
  const [logs, setLogs] = useState<LoanStatusHistory[]>([]);
  const [totalPages, setTotalPages] = useState<number>(1);
  const [totalCount, setTotalCount] = useState<number>(0);
  const [pageIndex, setPageIndex] = useState<number>(1);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const fetchLogs = async () => {
    setIsLoading(true);
    try {
      const response = await apiClient.get<ApiResponse<PaginatedList<LoanStatusHistory>>>('/api/admin/audit-logs', {
        params: {
          pageIndex,
          pageSize: 15,
        },
      });

      if (response.data.success && response.data.data) {
        setLogs(response.data.data.items);
        setTotalPages(response.data.data.totalPages || 1);
        setTotalCount(response.data.data.totalCount || 0);
      }
    } catch {
      // Fallback
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchLogs();
  }, [pageIndex]);

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-black text-slate-900 dark:text-white">Immutable Audit Trail</h2>
        <p className="text-xs text-slate-500 mt-1">Complete chronological record of all state transitions and user actions</p>
      </div>

      <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-50 dark:bg-slate-800/60 border-b border-slate-200 dark:border-slate-800 text-slate-500 font-bold uppercase tracking-wider">
              <tr>
                <th className="px-6 py-4">Timestamp</th>
                <th className="px-6 py-4">Transition</th>
                <th className="px-6 py-4">Action</th>
                <th className="px-6 py-4">Actor</th>
                <th className="px-6 py-4">Audit Note</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {isLoading ? (
                <tr>
                  <td colSpan={5} className="px-6 py-8 text-center text-slate-400">
                    Loading audit trail...
                  </td>
                </tr>
              ) : logs.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-6 py-8 text-center text-slate-400">
                    No audit records logged yet.
                  </td>
                </tr>
              ) : (
                logs.map((log) => (
                  <tr key={log.id} className="hover:bg-slate-50/60 dark:hover:bg-slate-800/30 transition">
                    <td className="px-6 py-4 text-slate-500 whitespace-nowrap">
                      {(() => {
                        try {
                          return format(new Date(log.changedAtUtc), 'MMM dd, yyyy HH:mm:ss');
                        } catch {
                          return log.changedAtUtc;
                        }
                      })()}
                    </td>
                    <td className="px-6 py-4">
                      <div className="flex items-center space-x-1.5">
                        <Badge status={log.fromStatus} />
                        <span className="text-slate-400">→</span>
                        <Badge status={log.toStatus} />
                      </div>
                    </td>
                    <td className="px-6 py-4 font-semibold text-slate-800 dark:text-slate-200">
                      {log.action}
                    </td>
                    <td className="px-6 py-4 text-slate-700 dark:text-slate-300 font-medium">
                      {log.changedByActor}
                    </td>
                    <td className="px-6 py-4 text-slate-600 dark:text-slate-300 max-w-md truncate">
                      {log.note || '—'}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        <div className="p-4 border-t border-slate-100 dark:border-slate-800 flex items-center justify-between text-xs text-slate-500">
          <span>Total {totalCount} logged events</span>
          <div className="flex items-center space-x-2">
            <button
              onClick={() => setPageIndex((p) => Math.max(p - 1, 1))}
              disabled={pageIndex <= 1}
              className="p-1.5 rounded-lg border border-slate-200 dark:border-slate-700 disabled:opacity-40"
            >
              <ChevronLeft className="w-4 h-4" />
            </button>
            <span>Page {pageIndex} of {totalPages}</span>
            <button
              onClick={() => setPageIndex((p) => Math.min(p + 1, totalPages))}
              disabled={pageIndex >= totalPages}
              className="p-1.5 rounded-lg border border-slate-200 dark:border-slate-700 disabled:opacity-40"
            >
              <ChevronRight className="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
