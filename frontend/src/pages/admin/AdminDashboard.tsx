import React, { useState, useEffect } from 'react';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import {
  TrendingUp,
  Banknote,
  Clock,
  CheckCircle2,
  XCircle,
  AlertTriangle,
  Users,
  ShieldCheck,
} from 'lucide-react';
import {
  PieChart,
  Pie,
  Cell,
  Tooltip,
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
} from 'recharts';

interface AdminMetrics {
  totalApplications: number;
  totalRequestedVolume: number;
  totalDisbursedVolume: number;
  pendingReviewsCount: number;
  waitingApprovalsCount: number;
  approvedCount: number;
  rejectedCount: number;
  disbursedCount: number;
  autoCancelledCount: number;
  statusDistribution: Record<string, number>;
  reviewerWorkloads: Array<{
    reviewerId: string;
    fullName: string;
    email: string;
    activeLoansCount: number;
  }>;
}

const COLORS = ['#3b82f6', '#f59e0b', '#8b5cf6', '#10b981', '#ef4444', '#14b8a6', '#64748b'];

export const AdminDashboard: React.FC = () => {
  const [metrics, setMetrics] = useState<AdminMetrics | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  useEffect(() => {
    const fetchMetrics = async () => {
      try {
        const response = await apiClient.get<ApiResponse<AdminMetrics>>('/api/admin/metrics');
        if (response.data.success && response.data.data) {
          setMetrics(response.data.data);
        }
      } catch {
        // Fallback
      } finally {
        setIsLoading(false);
      }
    };
    fetchMetrics();
  }, []);

  if (isLoading || !metrics) {
    return (
      <div className="flex items-center justify-center p-12">
        <div className="w-8 h-8 border-4 border-blue-600 border-t-transparent rounded-full animate-spin"></div>
      </div>
    );
  }

  const pieData = Object.entries(metrics.statusDistribution || {})
    .filter(([_, count]) => count > 0)
    .map(([status, count]) => ({ name: status, value: count }));

  const barData = (metrics.reviewerWorkloads || []).map((rw) => ({
    name: rw.fullName.split(' ')[0] || rw.email,
    active: rw.activeLoansCount,
  }));

  return (
    <div className="space-y-8">
      <div>
        <h2 className="text-2xl font-black text-slate-900 dark:text-white">Enterprise Analytics & Metrics</h2>
        <p className="text-xs text-slate-500 mt-1">Real-time loan portfolio volume, status velocity, and reviewer capacity</p>
      </div>

      {/* Metric Cards Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        <div className="p-6 rounded-3xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xl space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-400">Total Requested</span>
            <TrendingUp className="w-5 h-5 text-blue-600" />
          </div>
          <div className="text-2xl font-black text-slate-900 dark:text-white">
            {(metrics.totalRequestedVolume / 1_000_000_000).toFixed(2)}B VND
          </div>
          <span className="text-xs text-slate-400">{metrics.totalApplications} applications filed</span>
        </div>

        <div className="p-6 rounded-3xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xl space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-400">Disbursed Volume</span>
            <Banknote className="w-5 h-5 text-teal-600" />
          </div>
          <div className="text-2xl font-black text-teal-600">
            {(metrics.totalDisbursedVolume / 1_000_000_000).toFixed(2)}B VND
          </div>
          <span className="text-xs text-slate-400">{metrics.disbursedCount} loans fully funded</span>
        </div>

        <div className="p-6 rounded-3xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xl space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-400">In Review</span>
            <Clock className="w-5 h-5 text-amber-600" />
          </div>
          <div className="text-2xl font-black text-amber-600">{metrics.pendingReviewsCount}</div>
          <span className="text-xs text-slate-400">Active credit evaluation</span>
        </div>

        <div className="p-6 rounded-3xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xl space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-slate-400">Waiting Approval</span>
            <ShieldCheck className="w-5 h-5 text-purple-600" />
          </div>
          <div className="text-2xl font-black text-purple-600">{metrics.waitingApprovalsCount}</div>
          <span className="text-xs text-slate-400">Awaiting 4-eyes confirmation</span>
        </div>
      </div>

      {/* Visual Charts Grid */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
        {/* Status Distribution Pie Chart */}
        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="font-bold text-slate-900 dark:text-white text-base">Portfolio Status Distribution</h3>
          <div className="h-64 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie
                  data={pieData}
                  cx="50%"
                  cy="50%"
                  innerRadius={60}
                  outerRadius={85}
                  paddingAngle={5}
                  dataKey="value"
                >
                  {pieData.map((_, index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </div>
          <div className="flex flex-wrap items-center justify-center gap-3 pt-2 text-[11px] font-semibold text-slate-600 dark:text-slate-400">
            {pieData.map((entry, index) => (
              <span key={entry.name} className="flex items-center space-x-1.5">
                <span
                  className="w-2.5 h-2.5 rounded-full"
                  style={{ backgroundColor: COLORS[index % COLORS.length] }}
                ></span>
                <span>{entry.name} ({entry.value})</span>
              </span>
            ))}
          </div>
        </div>

        {/* Reviewer Workloads Bar Chart */}
        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="font-bold text-slate-900 dark:text-white text-base">Reviewer Active Workload (Least-Workload)</h3>
          <div className="h-64 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={barData}>
                <CartesianGrid strokeDasharray="3 3" opacity={0.15} />
                <XAxis dataKey="name" fontSize={11} />
                <YAxis fontSize={11} allowDecimals={false} />
                <Tooltip />
                <Bar dataKey="active" fill="#3b82f6" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
          <p className="text-xs text-slate-400 text-center">
            Least-workload algorithm routes incoming applications to reviewers with lowest active load.
          </p>
        </div>
      </div>
    </div>
  );
};
