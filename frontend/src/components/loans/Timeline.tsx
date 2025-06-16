import React from 'react';
import { LoanStatusHistory } from '../../types/loan';
import { Badge } from '../common/Badge';
import { Clock, User, CheckCircle2, AlertCircle, FileText } from 'lucide-react';
import { format } from 'date-fns';

interface TimelineProps {
  histories: LoanStatusHistory[];
}

export const Timeline: React.FC<TimelineProps> = ({ histories }) => {
  if (!histories || histories.length === 0) {
    return <p className="text-sm text-slate-400">No timeline history recorded yet.</p>;
  }

  const sorted = [...histories].sort(
    (a, b) => new Date(b.changedAtUtc).getTime() - new Date(a.changedAtUtc).getTime()
  );

  return (
    <div className="relative pl-6 space-y-6 before:absolute before:left-2.5 before:top-2 before:bottom-2 before:w-0.5 before:bg-slate-200 dark:before:bg-slate-800">
      {sorted.map((item, index) => {
        const isLatest = index === 0;
        return (
          <div key={item.id || index} className="relative group">
            <div
              className={`absolute -left-6 top-1.5 w-5 h-5 rounded-full border-2 bg-white dark:bg-slate-900 flex items-center justify-center ${
                isLatest
                  ? 'border-blue-600 text-blue-600 ring-4 ring-blue-100 dark:ring-blue-950'
                  : 'border-slate-300 dark:border-slate-700 text-slate-400'
              }`}
            >
              <span className="w-1.5 h-1.5 rounded-full bg-current"></span>
            </div>

            <div className="p-4 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs space-y-2">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center space-x-2">
                  <Badge status={item.toStatus} />
                  <span className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                    Action: {item.action}
                  </span>
                </div>
                <div className="flex items-center text-xs text-slate-400 space-x-1">
                  <Clock className="w-3.5 h-3.5" />
                  <span>
                    {(() => {
                      try {
                        return format(new Date(item.changedAtUtc), 'MMM dd, yyyy HH:mm');
                      } catch {
                        return item.changedAtUtc;
                      }
                    })()}
                  </span>
                </div>
              </div>

              {item.note && (
                <p className="text-xs text-slate-700 dark:text-slate-300 bg-slate-50 dark:bg-slate-800/60 p-2.5 rounded-xl border border-slate-100 dark:border-slate-800">
                  {item.note}
                </p>
              )}

              <div className="flex items-center text-xs text-slate-500 space-x-1.5 pt-1">
                <User className="w-3.5 h-3.5 text-slate-400" />
                <span>Changed by: <strong className="text-slate-700 dark:text-slate-300">{item.changedByActor}</strong></span>
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
};
