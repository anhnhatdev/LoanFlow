import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanApplication, PaginatedList } from '../../types/loan';
import { Badge } from '../../components/common/Badge';
import {
  CheckSquare,
  AlertOctagon,
  ArrowUpRight,
  ChevronLeft,
  ChevronRight,
  ShieldCheck,
} from 'lucide-react';

export const ApproverQueue: React.FC = () => {
  const [loans, setLoans] = useState<LoanApplication[]>([]);
  const [totalPages, setTotalPages] = useState<number>(1);
  const [totalCount, setTotalCount] = useState<number>(0);
  const [pageIndex, setPageIndex] = useState<number>(1);
  const [hideConflicts, setHideConflicts] = useState<boolean>(false);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const fetchQueue = async () => {
    setIsLoading(true);
    try {
      const response = await apiClient.get<ApiResponse<PaginatedList<LoanApplication>>>('/api/approval/queue', {
        params: {
          hideConflicts,
          pageIndex,
          pageSize: 8,
        },
      });

      if (response.data.success && response.data.data) {
        setLoans(response.data.data.items);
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
    fetchQueue();
  }, [pageIndex, hideConflicts]);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="text-2xl font-black text-slate-900 dark:text-white">Credit Approval Console</h2>
          <p className="text-xs text-slate-500 mt-1">Final decision queue enforcing strict 4-Eyes Principle & Anti-Conflict rules</p>
        </div>
        <div className="flex items-center space-x-2">
          <label className="flex items-center space-x-2 text-xs font-semibold text-slate-600 dark:text-slate-300 cursor-pointer">
            <input
              type="checkbox"
              checked={hideConflicts}
              onChange={(e) => {
                setHideConflicts(e.target.checked);
                setPageIndex(1);
              }}
              className="rounded-md border-slate-300 text-blue-600 focus:ring-blue-500 w-4 h-4"
            />
            <span>Hide Applications with Conflict of Interest</span>
          </label>
        </div>
      </div>

      <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-50 dark:bg-slate-800/60 border-b border-slate-200 dark:border-slate-800 text-slate-500 font-bold uppercase tracking-wider">
              <tr>
                <th className="px-6 py-4">Loan ID</th>
                <th className="px-6 py-4">Borrower</th>
                <th className="px-6 py-4">Amount</th>
                <th className="px-6 py-4">Reviewer Note</th>
                <th className="px-6 py-4">4-Eyes Status</th>
                <th className="px-6 py-4 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {isLoading ? (
                <tr>
                  <td colSpan={6} className="px-6 py-8 text-center text-slate-400">
                    Loading approval queue...
                  </td>
                </tr>
              ) : loans.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-6 py-8 text-center text-slate-400">
                    No applications waiting for credit approval.
                  </td>
                </tr>
              ) : (
                loans.map((loan) => (
                  <tr key={loan.id} className="hover:bg-slate-50/60 dark:hover:bg-slate-800/30 transition">
                    <td className="px-6 py-4 font-mono font-bold text-blue-600">
                      #{loan.id?.slice(0, 8)}
                    </td>
                    <td className="px-6 py-4 font-semibold text-slate-900 dark:text-white">
                      {loan.customerName}
                    </td>
                    <td className="px-6 py-4 font-bold text-slate-900 dark:text-white">
                      {loan.amount.toLocaleString()} VND
                    </td>
                    <td className="px-6 py-4 max-w-xs truncate text-slate-600 dark:text-slate-300">
                      {loan.reviewerNotes || 'None'}
                    </td>
                    <td className="px-6 py-4">
                      {loan.hasConflictOfInterest ? (
                        <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold bg-rose-100 text-rose-800 border border-rose-200">
                          <AlertOctagon className="w-3 h-3 mr-1" /> Self-Reviewed Conflict
                        </span>
                      ) : (
                        <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold bg-emerald-100 text-emerald-800 border border-emerald-200">
                          <ShieldCheck className="w-3 h-3 mr-1" /> Eligible for Decision
                        </span>
                      )}
                    </td>
                    <td className="px-6 py-4 text-right">
                      {loan.hasConflictOfInterest ? (
                        <span className="text-[11px] text-rose-500 font-semibold italic">Action Blocked</span>
                      ) : (
                        <Link
                          to={`/approver/workspace/${loan.id}`}
                          className="inline-flex items-center px-3 py-1.5 rounded-lg bg-blue-600 text-white hover:bg-blue-700 text-xs font-semibold shadow-xs transition"
                        >
                          Decide <ArrowUpRight className="w-3.5 h-3.5 ml-1" />
                        </Link>
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        <div className="p-4 border-t border-slate-100 dark:border-slate-800 flex items-center justify-between text-xs text-slate-500">
          <span>Total {totalCount} applications in queue</span>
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
