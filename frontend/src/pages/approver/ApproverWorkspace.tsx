import React, { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanApplication } from '../../types/loan';
import { Badge } from '../../components/common/Badge';
import { Modal } from '../../components/common/Modal';
import { Timeline } from '../../components/loans/Timeline';
import {
  FileText,
  Download,
  CheckCircle2,
  XCircle,
  Banknote,
  AlertCircle,
  ArrowLeft,
  ShieldCheck,
} from 'lucide-react';

export const ApproverWorkspace: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [loan, setLoan] = useState<LoanApplication | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  // Modals
  const [activeModal, setActiveModal] = useState<'approve' | 'reject' | 'disburse' | null>(null);
  const [notes, setNotes] = useState<string>('');
  const [rejectionReason, setRejectionReason] = useState<string>('');
  const [disbursementRef, setDisbursementRef] = useState<string>('');
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);

  const fetchLoan = async () => {
    if (!id) return;
    setIsLoading(true);
    try {
      const response = await apiClient.get<ApiResponse<LoanApplication>>(`/api/loans/${id}`);
      if (response.data.success && response.data.data) {
        setLoan(response.data.data);
      }
    } catch {
      setError('Failed to fetch loan application details.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchLoan();
  }, [id]);

  const handleApprove = async () => {
    if (!id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/approval/loans/${id}/approve`, {
        approvalNotes: notes,
      });
      if (response.data.success) {
        setActiveModal(null);
        setNotes('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Approval failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing approval.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleReject = async () => {
    if (!rejectionReason.trim() || !id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/approval/loans/${id}/reject`, {
        rejectionReason,
        notes,
      });
      if (response.data.success) {
        setActiveModal(null);
        setRejectionReason('');
        setNotes('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Rejection failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing rejection.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleDisburse = async () => {
    if (!id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/approval/loans/${id}/disburse`, {
        disbursementReference: disbursementRef,
      });
      if (response.data.success) {
        setActiveModal(null);
        setDisbursementRef('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Disbursement failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing disbursement.');
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading || !loan) {
    return (
      <div className="flex items-center justify-center p-12">
        <div className="w-8 h-8 border-4 border-blue-600 border-t-transparent rounded-full animate-spin"></div>
      </div>
    );
  }

  const isWaitingApproval = loan.status === 'WaitingApproval';
  const isApproved = loan.status === 'Approved';

  return (
    <div className="max-w-5xl mx-auto space-y-8">
      {/* Header Bar */}
      <div className="flex items-center justify-between">
        <button
          onClick={() => navigate('/approver/queue')}
          className="inline-flex items-center text-xs font-semibold text-slate-500 hover:text-slate-800 transition"
        >
          <ArrowLeft className="w-4 h-4 mr-1" /> Back to Approval Queue
        </button>
        <Badge status={loan.status} />
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs flex items-center space-x-2">
          <AlertCircle className="w-4 h-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Decision Bar */}
      {isWaitingApproval && (
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl flex flex-wrap items-center justify-between gap-4">
          <div>
            <h3 className="font-bold text-slate-900 dark:text-white">Credit Approval Decision</h3>
            <p className="text-xs text-slate-500">Review recommendation and execute final approval/rejection decision</p>
          </div>
          <div className="flex items-center space-x-3">
            <button
              onClick={() => {
                setRejectionReason('');
                setNotes('');
                setActiveModal('reject');
              }}
              className="inline-flex items-center px-5 py-2.5 rounded-xl border border-rose-300 bg-rose-50 hover:bg-rose-100 text-rose-800 font-semibold text-xs transition"
            >
              <XCircle className="w-4 h-4 mr-1.5" /> Formal Rejection
            </button>
            <button
              onClick={() => {
                setNotes('');
                setActiveModal('approve');
              }}
              className="inline-flex items-center px-5 py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white font-semibold text-xs shadow-md shadow-emerald-500/25 transition"
            >
              <CheckCircle2 className="w-4 h-4 mr-1.5" /> Formal Approval
            </button>
          </div>
        </div>
      )}

      {/* Disbursement Bar */}
      {isApproved && (
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-emerald-200 dark:border-emerald-900/40 shadow-xl flex flex-wrap items-center justify-between gap-4">
          <div>
            <h3 className="font-bold text-emerald-900 dark:text-emerald-300">Loan Ready for Disbursement</h3>
            <p className="text-xs text-slate-500">Authorized funds can now be released to applicant</p>
          </div>
          <button
            onClick={() => {
              setDisbursementRef('');
              setActiveModal('disburse');
            }}
            className="inline-flex items-center px-6 py-2.5 rounded-xl bg-teal-600 hover:bg-teal-700 text-white font-semibold text-xs shadow-md shadow-teal-500/25 transition"
          >
            <Banknote className="w-4 h-4 mr-1.5" /> Execute Fund Disbursement
          </button>
        </div>
      )}

      {/* Reviewer Note Banner */}
      {loan.reviewerNotes && (
        <div className="p-5 rounded-2xl bg-indigo-50/70 dark:bg-indigo-950/30 border border-indigo-200 dark:border-indigo-800">
          <p className="text-xs font-bold uppercase tracking-wider text-indigo-700 dark:text-indigo-300 mb-1">
            Reviewer Remarks ({loan.reviewerName || 'Underwriting'})
          </p>
          <p className="text-xs text-slate-700 dark:text-slate-300">{loan.reviewerNotes}</p>
        </div>
      )}

      {/* Overview Cards */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs">
          <span className="text-xs font-semibold text-slate-500">Requested Amount</span>
          <div className="text-2xl font-extrabold text-blue-600">{loan.amount.toLocaleString()} VND</div>
          <span className="text-xs text-slate-400">Term: {loan.termMonths} Months</span>
        </div>

        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs">
          <span className="text-xs font-semibold text-slate-500">Applicant Income</span>
          <div className="text-2xl font-extrabold text-slate-900 dark:text-white">
            {loan.monthlyIncome.toLocaleString()} VND
          </div>
          <span className="text-xs text-slate-400">
            Capacity: {(loan.maxAllowedBorrowingCapacity || loan.monthlyIncome * 12).toLocaleString()} VND
          </span>
        </div>

        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs">
          <span className="text-xs font-semibold text-slate-500">Applicant Details</span>
          <div className="text-lg font-bold text-slate-900 dark:text-white truncate">{loan.customerName}</div>
          <span className="text-xs text-slate-400">{loan.customerEmail}</span>
        </div>
      </div>

      {/* History and Timeline */}
      <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
        <h3 className="text-lg font-bold text-slate-900 dark:text-white">Audit History & Timeline</h3>
        <Timeline histories={loan.statusHistories || []} />
      </div>

      {/* Modals */}
      <Modal
        isOpen={activeModal === 'approve'}
        onClose={() => setActiveModal(null)}
        title="Execute Loan Approval"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            You are authorizing this loan application for <strong>{loan.amount.toLocaleString()} VND</strong>.
          </p>
          <textarea
            rows={3}
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            placeholder="Optional approval remarks or conditions..."
            className="w-full p-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-xs"
          />
          <div className="flex justify-end space-x-2">
            <button
              onClick={() => setActiveModal(null)}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold"
            >
              Cancel
            </button>
            <button
              onClick={handleApprove}
              disabled={isSubmitting}
              className="px-5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Approving...' : 'Confirm Loan Approval'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={activeModal === 'reject'}
        onClose={() => setActiveModal(null)}
        title="Execute Loan Rejection"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            Please specify the formal rejection justification for the borrower.
          </p>
          <textarea
            required
            rows={3}
            value={rejectionReason}
            onChange={(e) => setRejectionReason(e.target.value)}
            placeholder="Mandatory rejection reason..."
            className="w-full p-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-xs"
          />
          <div className="flex justify-end space-x-2">
            <button
              onClick={() => setActiveModal(null)}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold"
            >
              Cancel
            </button>
            <button
              onClick={handleReject}
              disabled={!rejectionReason.trim() || isSubmitting}
              className="px-5 py-2 rounded-xl bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Rejecting...' : 'Confirm Loan Rejection'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={activeModal === 'disburse'}
        onClose={() => setActiveModal(null)}
        title="Disburse Approved Funds"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            Confirm release of <strong>{loan.amount.toLocaleString()} VND</strong> to the borrower's account.
          </p>
          <input
            type="text"
            value={disbursementRef}
            onChange={(e) => setDisbursementRef(e.target.value)}
            placeholder="e.g. Bank Transfer Ref: TXN-202506-98124"
            className="w-full p-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-xs"
          />
          <div className="flex justify-end space-x-2">
            <button
              onClick={() => setActiveModal(null)}
              className="px-4 py-2 rounded-xl border border-slate-200 text-xs font-semibold"
            >
              Cancel
            </button>
            <button
              onClick={handleDisburse}
              disabled={isSubmitting}
              className="px-5 py-2 rounded-xl bg-teal-600 hover:bg-teal-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Disbursing...' : 'Confirm Fund Release'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
};
