import React, { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanApplication } from '../../types/loan';
import { Badge } from '../../components/common/Badge';
import { Timeline } from '../../components/loans/Timeline';
import { DocumentUploader } from '../../components/loans/DocumentUploader';
import {
  DollarSign,
  Calendar,
  Wallet,
  FileText,
  Download,
  AlertTriangle,
  Send,
  XCircle,
  Clock,
} from 'lucide-react';

export const LoanDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [loan, setLoan] = useState<LoanApplication | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [resubmitRemarks, setResubmitRemarks] = useState<string>('');
  const [isSubmittingAction, setIsSubmittingAction] = useState<boolean>(false);

  const fetchLoan = async () => {
    if (!id) return;
    setIsLoading(true);
    setError(null);
    try {
      const response = await apiClient.get<ApiResponse<LoanApplication>>(`/api/loans/${id}`);
      if (response.data.success && response.data.data) {
        setLoan(response.data.data);
      } else {
        setError(response.data.errorMessage || 'Failed to load loan application details.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error fetching loan details.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchLoan();
  }, [id]);

  const handleResubmit = async () => {
    if (!id) return;
    setIsSubmittingAction(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/reviewer/loans/${id}/resubmit-docs`, {
        remarks: resubmitRemarks,
      });
      if (response.data.success) {
        await fetchLoan();
        setResubmitRemarks('');
      } else {
        setError(response.data.errorMessage || 'Resubmission failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error resubmitting documents.');
    } finally {
      setIsSubmittingAction(false);
    }
  };

  const handleCancelLoan = async () => {
    if (!id || !window.confirm('Are you sure you want to cancel this loan application?')) return;
    setIsSubmittingAction(true);
    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/loans/${id}/cancel`, {
        reason: 'Cancelled by customer request.',
      });
      if (response.data.success) {
        await fetchLoan();
      } else {
        setError(response.data.errorMessage || 'Cancellation failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Error cancelling loan.');
    } finally {
      setIsSubmittingAction(false);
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

  if (isLoading) {
    return (
      <div className="flex items-center justify-center p-12">
        <div className="w-8 h-8 border-4 border-blue-600 border-t-transparent rounded-full animate-spin"></div>
      </div>
    );
  }

  if (error || !loan) {
    return (
      <div className="p-6 rounded-2xl bg-rose-50 border border-rose-200 text-rose-700">
        <p className="font-bold">Error loading application</p>
        <p className="text-sm mt-1">{error || 'Loan not found.'}</p>
      </div>
    );
  }

  return (
    <div className="max-w-5xl mx-auto space-y-8">
      {/* Top Banner */}
      <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl flex flex-wrap items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-3">
            <h2 className="text-2xl font-black text-slate-900 dark:text-white">
              Application #{loan.id?.slice(0, 8)}
            </h2>
            <Badge status={loan.status} />
          </div>
          <p className="text-xs text-slate-500 mt-1">
            Submitted on {new Date(loan.createdAtUtc).toLocaleDateString()} by {loan.customerName}
          </p>
        </div>

        {/* Action button if eligible */}
        {(loan.status === 'Draft' || loan.status === 'Submitted') && (
          <button
            onClick={handleCancelLoan}
            disabled={isSubmittingAction}
            className="inline-flex items-center px-4 py-2 rounded-xl border border-rose-200 bg-rose-50 hover:bg-rose-100 text-rose-700 font-semibold text-xs transition"
          >
            <XCircle className="w-4 h-4 mr-1.5" /> Cancel Application
          </button>
        )}
      </div>

      {/* Supplementary Documents Request Alert */}
      {loan.status === 'PendingDocuments' && (
        <div className="p-6 rounded-3xl bg-amber-50 dark:bg-amber-950/30 border border-amber-200 dark:border-amber-800/60 space-y-4">
          <div className="flex items-start space-x-3">
            <AlertTriangle className="w-6 h-6 text-amber-600 shrink-0 mt-0.5" />
            <div>
              <h3 className="text-base font-bold text-amber-900 dark:text-amber-200">
                Action Required: Supplementary Documents Requested
              </h3>
              <p className="text-sm text-amber-800 dark:text-amber-300 mt-1">
                {loan.additionalDocsRequestedNote || loan.reviewerNotes || 'Please upload the required files below to proceed.'}
              </p>
            </div>
          </div>

          <DocumentUploader loanId={loan.id} onUploaded={fetchLoan} />

          <div className="pt-2">
            <label className="block text-xs font-bold text-amber-900 dark:text-amber-200 uppercase mb-1.5">
              Remarks to Reviewer (Optional)
            </label>
            <textarea
              value={resubmitRemarks}
              onChange={(e) => setResubmitRemarks(e.target.value)}
              placeholder="e.g. Uploaded latest bank statements as requested..."
              rows={2}
              className="w-full p-3 bg-white dark:bg-slate-800 border border-amber-200 dark:border-amber-800 rounded-xl text-sm"
            />
            <button
              onClick={handleResubmit}
              disabled={isSubmittingAction}
              className="mt-3 inline-flex items-center px-6 py-2.5 rounded-xl bg-amber-600 hover:bg-amber-700 text-white font-semibold text-xs shadow-md shadow-amber-500/20 transition"
            >
              <Send className="w-4 h-4 mr-2" /> Resubmit Application for Review
            </button>
          </div>
        </div>
      )}

      {/* Grid Overview */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-semibold text-slate-500">Loan Amount</span>
          <div className="text-2xl font-extrabold text-blue-600">{loan.amount.toLocaleString()} VND</div>
          <span className="text-xs text-slate-400">Term: {loan.termMonths} Months</span>
        </div>

        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-semibold text-slate-500">Monthly Income</span>
          <div className="text-2xl font-extrabold text-slate-900 dark:text-white">
            {loan.monthlyIncome.toLocaleString()} VND
          </div>
          <span className="text-xs text-slate-400">
            Max Borrowing Capacity: {(loan.maxAllowedBorrowingCapacity || loan.monthlyIncome * 12).toLocaleString()} VND
          </span>
        </div>

        <div className="p-6 rounded-2xl bg-white dark:bg-slate-900 border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-semibold text-slate-500">Loan Purpose</span>
          <div className="text-lg font-bold text-slate-900 dark:text-white truncate">{loan.purpose}</div>
          <span className="text-xs text-slate-400 capitalize">Reviewer: {loan.reviewerName || 'Pending assignment'}</span>
        </div>
      </div>

      {/* Two Column Section: Documents & Timeline */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
        {/* Left: Attached Documents */}
        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="text-lg font-bold text-slate-900 dark:text-white flex items-center">
            <FileText className="w-5 h-5 mr-2 text-blue-600" /> Attached Documents ({loan.documents?.length || 0})
          </h3>

          <div className="divide-y divide-slate-100 dark:divide-slate-800">
            {loan.documents && loan.documents.length > 0 ? (
              loan.documents.map((doc) => (
                <div key={doc.id} className="py-3 flex items-center justify-between">
                  <div>
                    <p className="text-xs font-bold text-slate-800 dark:text-slate-200">{doc.fileName}</p>
                    <p className="text-[11px] text-slate-400">
                      {doc.documentType} • {(doc.fileSizeBytes / 1024 / 1024).toFixed(2)} MB
                    </p>
                  </div>
                  <button
                    onClick={() => handleDownloadDoc(doc.id, doc.fileName)}
                    className="p-2 text-slate-500 hover:text-blue-600 rounded-lg hover:bg-blue-50 transition"
                    title="Download document"
                  >
                    <Download className="w-4 h-4" />
                  </button>
                </div>
              ))
            ) : (
              <p className="text-xs text-slate-400 py-4">No documents uploaded.</p>
            )}
          </div>
        </div>

        {/* Right: Audit Timeline */}
        <div className="bg-white dark:bg-slate-900 p-6 md:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-4">
          <h3 className="text-lg font-bold text-slate-900 dark:text-white flex items-center">
            <Clock className="w-5 h-5 mr-2 text-indigo-600" /> Audit Timeline
          </h3>
          <Timeline histories={loan.statusHistories || []} />
        </div>
      </div>
    </div>
  );
};
