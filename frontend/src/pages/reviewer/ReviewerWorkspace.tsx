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
  HelpCircle,
  AlertCircle,
  ArrowLeft,
} from 'lucide-react';

export const ReviewerWorkspace: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [loan, setLoan] = useState<LoanApplication | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  // Modal controls
  const [activeModal, setActiveModal] = useState<'requestDocs' | 'proposeApprove' | 'proposeReject' | null>(null);
  const [remarks, setRemarks] = useState<string>('');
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
      setError('Failed to fetch loan details.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchLoan();
  }, [id]);

  const handleRequestDocs = async () => {
    if (!remarks.trim() || !id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/reviewer/loans/${id}/request-docs`, {
        requestedDocumentsNote: remarks,
        generalRemarks: remarks,
      });
      if (response.data.success) {
        setActiveModal(null);
        setRemarks('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Failed to request documents.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing request.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleProposeApprove = async () => {
    if (!remarks.trim() || !id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/reviewer/loans/${id}/propose-approve`, {
        remarks,
      });
      if (response.data.success) {
        setActiveModal(null);
        setRemarks('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Failed to propose approval.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing proposal.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleProposeReject = async () => {
    if (!remarks.trim() || !id) return;
    setIsSubmitting(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/reviewer/loans/${id}/propose-reject`, {
        remarks,
      });
      if (response.data.success) {
        setActiveModal(null);
        setRemarks('');
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Failed to propose rejection.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error executing proposal.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleDownloadDoc = async (docId: string, fileName: string) => {
    if (!id) return;
    try {
      const response = await apiClient.get(`/api/loans/${id}/documents/${docId}/download`, {
        responseType: 'blob',
      });
      const url = window.URL.createObjectURL(new Blob([response.data]));
      const link = document.createElement('a');
      link.href = url;
      link.setAttribute('download', fileName);
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch {
      alert('Failed to download document.');
    }
  };

  if (isLoading || !loan) {
    return (
      <div className="flex items-center justify-center p-12">
        <div className="w-8 h-8 border-4 border-blue-600 border-t-transparent rounded-full animate-spin"></div>
      </div>
    );
  }

  const canReview = loan.status === 'UnderReview';

  return (
    <div className="max-w-5xl mx-auto space-y-8">
      {/* Top Bar */}
      <div className="flex items-center justify-between">
        <button
          onClick={() => navigate('/reviewer/queue')}
          className="inline-flex items-center text-xs font-semibold text-slate-500 hover:text-slate-800 transition"
        >
          <ArrowLeft className="w-4 h-4 mr-1" /> Back to Review Queue
        </button>
        <Badge status={loan.status} />
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs flex items-center space-x-2">
          <AlertCircle className="w-4 h-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Action Bar */}
      {canReview && (
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl flex flex-wrap items-center justify-between gap-4">
          <div>
            <h3 className="font-bold text-slate-900 dark:text-white">Reviewer Decision Console</h3>
            <p className="text-xs text-slate-500">Evaluate application metrics and submit your recommendation</p>
          </div>
          <div className="flex items-center space-x-3">
            <button
              onClick={() => {
                setRemarks('');
                setActiveModal('requestDocs');
              }}
              className="inline-flex items-center px-4 py-2.5 rounded-xl border border-amber-300 bg-amber-50 hover:bg-amber-100 text-amber-800 font-semibold text-xs transition"
            >
              <HelpCircle className="w-4 h-4 mr-1.5" /> Request Docs
            </button>
            <button
              onClick={() => {
                setRemarks('');
                setActiveModal('proposeReject');
              }}
              className="inline-flex items-center px-4 py-2.5 rounded-xl border border-rose-300 bg-rose-50 hover:bg-rose-100 text-rose-800 font-semibold text-xs transition"
            >
              <XCircle className="w-4 h-4 mr-1.5" /> Propose Reject
            </button>
            <button
              onClick={() => {
                setRemarks('');
                setActiveModal('proposeApprove');
              }}
              className="inline-flex items-center px-4 py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white font-semibold text-xs shadow-md shadow-emerald-500/25 transition"
            >
              <CheckCircle2 className="w-4 h-4 mr-1.5" /> Propose Approve
            </button>
          </div>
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
          <span className="text-xs font-semibold text-slate-500">Applicant Name</span>
          <div className="text-lg font-bold text-slate-900 dark:text-white truncate">{loan.customerName}</div>
          <span className="text-xs text-slate-400">{loan.customerEmail}</span>
        </div>
      </div>

      {/* Split Details */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="text-lg font-bold text-slate-900 dark:text-white flex items-center">
            <FileText className="w-5 h-5 mr-2 text-blue-600" /> Attached Evidence ({loan.documents?.length || 0})
          </h3>
          <div className="divide-y divide-slate-100 dark:divide-slate-800">
            {loan.documents?.map((doc) => (
              <div key={doc.id} className="py-3 flex items-center justify-between">
                <div>
                  <p className="text-xs font-bold text-slate-800 dark:text-slate-200">{doc.fileName}</p>
                  <p className="text-[11px] text-slate-400">{doc.documentType} • {(doc.fileSizeBytes / 1024 / 1024).toFixed(2)} MB</p>
                </div>
                <button
                  onClick={() => handleDownloadDoc(doc.id, doc.fileName)}
                  className="p-2 text-slate-500 hover:text-blue-600 rounded-lg hover:bg-blue-50 transition"
                  title="Download document"
                >
                  <Download className="w-4 h-4" />
                </button>
              </div>
            ))}
          </div>
        </div>

        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="text-lg font-bold text-slate-900 dark:text-white">Workflow History</h3>
          <Timeline histories={loan.statusHistories || []} />
        </div>
      </div>

      {/* Modals */}
      <Modal
        isOpen={activeModal === 'requestDocs'}
        onClose={() => setActiveModal(null)}
        title="Request Supplementary Documents"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            Specify exactly which additional documents or clarifications are required from the applicant.
          </p>
          <textarea
            required
            rows={3}
            value={remarks}
            onChange={(e) => setRemarks(e.target.value)}
            placeholder="e.g. Please provide last 3 consecutive salary payslips and tax return..."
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
              onClick={handleRequestDocs}
              disabled={!remarks.trim() || isSubmitting}
              className="px-4 py-2 rounded-xl bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Submitting...' : 'Send Request to Customer'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={activeModal === 'proposeApprove'}
        onClose={() => setActiveModal(null)}
        title="Propose Application for Approval"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            Submit credit assessment notes and recommend this loan application to the Credit Approver.
          </p>
          <textarea
            required
            rows={3}
            value={remarks}
            onChange={(e) => setRemarks(e.target.value)}
            placeholder="e.g. Credit score verified, income exceeds threshold, low risk profile..."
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
              onClick={handleProposeApprove}
              disabled={!remarks.trim() || isSubmitting}
              className="px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Submitting...' : 'Forward Recommendation to Approver'}
            </button>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={activeModal === 'proposeReject'}
        onClose={() => setActiveModal(null)}
        title="Propose Application for Rejection"
      >
        <div className="space-y-4">
          <p className="text-xs text-slate-500">
            Provide the underlying reason why this application is recommended for rejection.
          </p>
          <textarea
            required
            rows={3}
            value={remarks}
            onChange={(e) => setRemarks(e.target.value)}
            placeholder="e.g. High debt burden ratio exceeds risk policy limits..."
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
              onClick={handleProposeReject}
              disabled={!remarks.trim() || isSubmitting}
              className="px-4 py-2 rounded-xl bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold transition disabled:opacity-50"
            >
              {isSubmitting ? 'Submitting...' : 'Forward Rejection Proposal'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
};
