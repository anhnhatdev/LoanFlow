import React, { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanApplication, PaginatedList } from '../../types/loan';
import { Badge } from '../../components/common/Badge';
import {
  Files,
  Search,
  ArrowUpRight,
  ChevronLeft,
  ChevronRight,
  ClipboardList,
} from 'lucide-react';

export const ReviewerQueue: React.FC = () => {
  const [loans, setLoans] = useState<LoanApplication[]>([]);
  const [totalPages, setTotalPages] = useState<number>(1);
  const [totalCount, setTotalCount] = useState<number>(0);
  const [pageIndex, setPageIndex] = useState<number>(1);
  const [statusFilter, setStatusFilter] = useState<string>('UnderReview');
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const fetchQueue = async () => {
    setIsLoading(true);
    try {
      const params: any = {
        pageIndex,
        pageSize: 8,
      };
      if (statusFilter) params.status = statusFilter;

      const response = await apiClient.get<ApiResponse<PaginatedList<LoanApplication>>>('/api/loans', {
        params,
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
  }, [pageIndex, statusFilter]);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="text-2xl font-black text-slate-900 dark:text-white">Reviewer Workstation</h2>
          <p className="text-xs text-slate-500 mt-1">Review creditworthiness, inspect documents, and propose decisions</p>
        </div>
        <div className="flex items-center space-x-2">
          {['UnderReview', 'PendingDocuments', 'Submitted'].map((st) => (
            <button
              key={st}
              onClick={() => {
                setStatusFilter(st);
                setPageIndex(1);
              }}
              className={`px-3 py-2 rounded-xl text-xs font-bold transition ${
                statusFilter === st
                  ? 'bg-blue-600 text-white shadow-md shadow-blue-500/25'
                  : 'bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 text-slate-600 dark:text-slate-300'
              }`}
            >
              {st}
            </button>
          ))}
        </div>
      </div>

      <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-50 dark:bg-slate-800/60 border-b border-slate-200 dark:border-slate-800 text-slate-500 font-bold uppercase tracking-wider">
              <tr>
                <th className="px-6 py-4">Application ID</th>
                <th className="px-6 py-4">Borrower</th>
                <th className="px-6 py-4">Income</th>
                <th className="px-6 py-4">Requested</th>
                <th className="px-6 py-4">Status</th>
                <th className="px-6 py-4">Submitted</th>
                <th className="px-6 py-4 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {isLoading ? (
                <tr>
                  <td colSpan={7} className="px-6 py-8 text-center text-slate-400">
                    Loading review queue...
                  </td>
                </tr>
              ) : loans.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-6 py-8 text-center text-slate-400">
                    No applications currently waiting for review under filter "{statusFilter}".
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
                    <td className="px-6 py-4 text-slate-600 dark:text-slate-300 font-medium">
                      {loan.monthlyIncome.toLocaleString()} VND
                    </td>
                    <td className="px-6 py-4 font-bold text-slate-900 dark:text-white">
                      {loan.amount.toLocaleString()} VND
                    </td>
                    <td className="px-6 py-4">
                      <Badge status={loan.status} />
                    </td>
                    <td className="px-6 py-4 text-slate-400">
                      {new Date(loan.createdAtUtc).toLocaleDateString()}
                    </td>
                    <td className="px-6 py-4 text-right">
                      <Link
                        to={`/reviewer/workspace/${loan.id}`}
                        className="inline-flex items-center px-3 py-1.5 rounded-lg bg-blue-600 text-white hover:bg-blue-700 text-xs font-semibold shadow-xs transition"
                      >
                        Inspect <ArrowUpRight className="w-3.5 h-3.5 ml-1" />
                      </Link>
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
