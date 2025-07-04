import React, { useState, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';
import type { LoanApplication, DocumentType } from '../../types/loan';
import {
  DollarSign,
  Calendar,
  Wallet,
  FileText,
  Upload,
  ArrowRight,
  CheckCircle2,
  AlertTriangle,
  FileCheck,
} from 'lucide-react';

export const NewLoan: React.FC = () => {
  const navigate = useNavigate();

  // Wizard state
  const [step, setStep] = useState<1 | 2 | 3>(1);
  const [amount, setAmount] = useState<number>(50_000_000);
  const [purpose, setPurpose] = useState<string>('Home Improvement');
  const [termMonths, setTermMonths] = useState<number>(24);
  const [monthlyIncome, setMonthlyIncome] = useState<number>(15_000_000);

  // Created loan draft
  const [createdLoan, setCreatedLoan] = useState<LoanApplication | null>(null);
  const [uploadedFiles, setUploadedFiles] = useState<Array<{ name: string; type: string }>>([]);
  const [isUploading, setIsUploading] = useState<boolean>(false);
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  // Dynamic borrowing capacity limit: 12x monthly income, capped at 2B VND
  const maxCapacity = useMemo(() => {
    return Math.min(monthlyIncome * 12, 2_000_000_000);
  }, [monthlyIncome]);

  const isAmountValid = amount > 0 && amount <= maxCapacity;

  // Step 1: Create draft
  const handleCreateDraft = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!isAmountValid) {
      setError(`Requested amount exceeds your maximum borrowing capacity of ${maxCapacity.toLocaleString()} VND.`);
      return;
    }

    setError(null);
    setIsSubmitting(true);

    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>('/api/loans', {
        amount,
        purpose,
        termMonths,
        monthlyIncome,
      });

      if (response.data.success && response.data.data) {
        setCreatedLoan(response.data.data);
        setStep(2);
      } else {
        setError(response.data.errorMessage || 'Failed to create loan draft.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'An error occurred while creating your application.');
    } finally {
      setIsSubmitting(false);
    }
  };

  // Step 2: Upload document
  const handleFileUpload = async (e: React.ChangeEvent<HTMLInputElement>, docType: DocumentType) => {
    if (!createdLoan || !e.target.files || e.target.files.length === 0) return;

    const file = e.target.files[0];
    setError(null);
    setIsUploading(true);

    const formData = new FormData();
    formData.append('file', file);
    formData.append('documentType', docType);

    try {
      const response = await apiClient.post<ApiResponse<any>>(
        `/api/loans/${createdLoan.Id || createdLoan.id}/documents`,
        formData,
        {
          headers: { 'Content-Type': 'multipart/form-data' },
        }
      );

      if (response.data.success) {
        setUploadedFiles((prev) => [...prev, { name: file.name, type: docType }]);
      } else {
        setError(response.data.errorMessage || 'Failed to upload document.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Failed to upload document.');
    } finally {
      setIsUploading(false);
    }
  };

  // Step 3: Final submit
  const handleFinalSubmit = async () => {
    if (!createdLoan) return;
    setError(null);
    setIsSubmitting(true);

    const loanId = createdLoan.Id || createdLoan.id;

    try {
      const response = await apiClient.post<ApiResponse<LoanApplication>>(`/api/loans/${loanId}/submit`);
      if (response.data.success) {
        navigate(`/loans/${loanId}`);
      } else {
        setError(response.data.errorMessage || 'Failed to submit loan application.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'Submission error.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="max-w-4xl mx-auto space-y-8">
      {/* Wizard Progress Header */}
      <div className="bg-white dark:bg-slate-900 p-6 rounded-2xl border border-slate-200 dark:border-slate-800 shadow-xs">
        <div className="flex items-center justify-between">
          <div className={`flex items-center space-x-3 ${step >= 1 ? 'text-blue-600 font-bold' : 'text-slate-400'}`}>
            <span className={`w-8 h-8 rounded-full flex items-center justify-center text-sm ${step >= 1 ? 'bg-blue-100 text-blue-700' : 'bg-slate-100 text-slate-500'}`}>1</span>
            <span>Loan Parameters</span>
          </div>
          <div className="flex-1 h-0.5 mx-4 bg-slate-200 dark:bg-slate-800"></div>
          <div className={`flex items-center space-x-3 ${step >= 2 ? 'text-blue-600 font-bold' : 'text-slate-400'}`}>
            <span className={`w-8 h-8 rounded-full flex items-center justify-center text-sm ${step >= 2 ? 'bg-blue-100 text-blue-700' : 'bg-slate-100 text-slate-500'}`}>2</span>
            <span>Document Upload</span>
          </div>
          <div className="flex-1 h-0.5 mx-4 bg-slate-200 dark:bg-slate-800"></div>
          <div className={`flex items-center space-x-3 ${step === 3 ? 'text-blue-600 font-bold' : 'text-slate-400'}`}>
            <span className={`w-8 h-8 rounded-full flex items-center justify-center text-sm ${step === 3 ? 'bg-blue-100 text-blue-700' : 'bg-slate-100 text-slate-500'}`}>3</span>
            <span>Review & Submit</span>
          </div>
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-sm flex items-center space-x-3">
          <AlertTriangle className="w-5 h-5 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Step 1: Form */}
      {step === 1 && (
        <form onSubmit={handleCreateDraft} className="bg-white dark:bg-slate-900 p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-6">
          <h2 className="text-2xl font-bold text-slate-900 dark:text-white">Loan Request Details</h2>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-2">
                Monthly Income (VND)
              </label>
              <div className="relative">
                <Wallet className="w-5 h-5 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400" />
                <input
                  type="number"
                  required
                  min="5000000"
                  step="1000000"
                  value={monthlyIncome}
                  onChange={(e) => setMonthlyIncome(Number(e.target.value))}
                  className="w-full pl-11 pr-4 py-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl font-semibold text-slate-900 dark:text-white"
                />
              </div>
              <p className="text-xs text-slate-500 mt-1.5">
                Maximum capacity (12x income): <span className="font-bold text-blue-600">{maxCapacity.toLocaleString()} VND</span>
              </p>
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-2">
                Requested Loan Amount (VND)
              </label>
              <div className="relative">
                <DollarSign className="w-5 h-5 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400" />
                <input
                  type="number"
                  required
                  min="10000000"
                  max="2000000000"
                  step="5000000"
                  value={amount}
                  onChange={(e) => setAmount(Number(e.target.value))}
                  className={`w-full pl-11 pr-4 py-3 bg-slate-50 dark:bg-slate-800 border rounded-xl font-semibold text-slate-900 dark:text-white ${
                    isAmountValid ? 'border-slate-200 dark:border-slate-700' : 'border-rose-500'
                  }`}
                />
              </div>
              {!isAmountValid && (
                <p className="text-xs text-rose-600 mt-1.5">Amount exceeds allowed limit of {maxCapacity.toLocaleString()} VND.</p>
              )}
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-2">
                Loan Purpose
              </label>
              <div className="relative">
                <FileText className="w-5 h-5 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400" />
                <input
                  type="text"
                  required
                  value={purpose}
                  onChange={(e) => setPurpose(e.target.value)}
                  placeholder="e.g. Home Renovation, Business expansion"
                  className="w-full pl-11 pr-4 py-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-slate-900 dark:text-white"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-2">
                Term (Months)
              </label>
              <div className="relative">
                <Calendar className="w-5 h-5 absolute left-3.5 top-1/2 -translate-y-1/2 text-slate-400" />
                <select
                  value={termMonths}
                  onChange={(e) => setTermMonths(Number(e.target.value))}
                  className="w-full pl-11 pr-4 py-3 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl font-semibold text-slate-900 dark:text-white"
                >
                  <option value={6}>6 Months</option>
                  <option value={12}>12 Months (1 Year)</option>
                  <option value={24}>24 Months (2 Years)</option>
                  <option value={36}>36 Months (3 Years)</option>
                  <option value={60}>60 Months (5 Years)</option>
                </select>
              </div>
            </div>
          </div>

          <div className="flex justify-end pt-4">
            <button
              type="submit"
              disabled={isSubmitting || !isAmountValid}
              className="inline-flex items-center px-6 py-3.5 rounded-xl text-white bg-blue-600 hover:bg-blue-700 font-semibold shadow-lg shadow-blue-500/25 transition disabled:opacity-50"
            >
              {isSubmitting ? 'Saving Draft...' : 'Next: Upload Documents'} <ArrowRight className="w-4 h-4 ml-2" />
            </button>
          </div>
        </form>
      )}

      {/* Step 2: Upload Documents */}
      {step === 2 && (
        <div className="bg-white dark:bg-slate-900 p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-6">
          <div>
            <h2 className="text-2xl font-bold text-slate-900 dark:text-white">Required Documentation</h2>
            <p className="text-sm text-slate-500 mt-1">
              Please upload supporting documentation (.pdf, .jpg, .png, max 5MB each).
            </p>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {[
              { type: 'IdCard' as DocumentType, label: 'National ID / Passport (ID Card)' },
              { type: 'IncomeProof' as DocumentType, label: 'Income Proof / Payslips' },
              { type: 'EmploymentContract' as DocumentType, label: 'Employment Contract' },
              { type: 'BankStatement' as DocumentType, label: 'Bank Account Statements' },
            ].map((doc) => {
              const isUploaded = uploadedFiles.some((f) => f.type === doc.type);
              return (
                <div
                  key={doc.type}
                  className={`p-5 rounded-2xl border ${
                    isUploaded
                      ? 'border-emerald-300 bg-emerald-50/50 dark:bg-emerald-950/20'
                      : 'border-slate-200 dark:border-slate-800 bg-slate-50 dark:bg-slate-800/40'
                  }`}
                >
                  <div className="flex items-center justify-between mb-3">
                    <span className="font-semibold text-sm text-slate-800 dark:text-slate-200">{doc.label}</span>
                    {isUploaded && <CheckCircle2 className="w-5 h-5 text-emerald-600" />}
                  </div>

                  <label className="cursor-pointer inline-flex items-center justify-center w-full py-2.5 px-4 rounded-xl border border-dashed border-slate-300 dark:border-slate-700 text-xs font-semibold text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 transition">
                    <Upload className="w-4 h-4 mr-2 text-slate-500" />
                    {isUploaded ? 'Replace Document' : 'Choose File to Upload'}
                    <input
                      type="file"
                      accept=".pdf,.jpg,.jpeg,.png"
                      className="hidden"
                      disabled={isUploading}
                      onChange={(e) => handleFileUpload(e, doc.type)}
                    />
                  </label>
                </div>
              );
            })}
          </div>

          <div className="flex justify-between pt-4">
            <button
              onClick={() => setStep(1)}
              className="px-6 py-3 rounded-xl border border-slate-200 dark:border-slate-700 text-slate-700 dark:text-slate-300 font-semibold"
            >
              Back
            </button>
            <button
              onClick={() => setStep(3)}
              disabled={uploadedFiles.length === 0}
              className="inline-flex items-center px-6 py-3.5 rounded-xl text-white bg-blue-600 hover:bg-blue-700 font-semibold shadow-lg shadow-blue-500/25 transition disabled:opacity-50"
            >
              Proceed to Review <ArrowRight className="w-4 h-4 ml-2" />
            </button>
          </div>
        </div>
      )}

      {/* Step 3: Review & Submit */}
      {step === 3 && (
        <div className="bg-white dark:bg-slate-900 p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xl space-y-6">
          <h2 className="text-2xl font-bold text-slate-900 dark:text-white">Review & Submit Loan Application</h2>

          <div className="bg-slate-50 dark:bg-slate-800/50 p-6 rounded-2xl space-y-4">
            <div className="flex justify-between border-b border-slate-200 dark:border-slate-700 pb-3">
              <span className="text-slate-500">Requested Amount:</span>
              <span className="font-bold text-slate-900 dark:text-white text-lg">{amount.toLocaleString()} VND</span>
            </div>
            <div className="flex justify-between border-b border-slate-200 dark:border-slate-700 pb-3">
              <span className="text-slate-500">Monthly Income:</span>
              <span className="font-medium text-slate-900 dark:text-white">{monthlyIncome.toLocaleString()} VND</span>
            </div>
            <div className="flex justify-between border-b border-slate-200 dark:border-slate-700 pb-3">
              <span className="text-slate-500">Repayment Term:</span>
              <span className="font-medium text-slate-900 dark:text-white">{termMonths} Months</span>
            </div>
            <div className="flex justify-between border-b border-slate-200 dark:border-slate-700 pb-3">
              <span className="text-slate-500">Purpose:</span>
              <span className="font-medium text-slate-900 dark:text-white">{purpose}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-500">Uploaded Documents:</span>
              <span className="font-semibold text-blue-600">{uploadedFiles.length} files attached</span>
            </div>
          </div>

          <div className="flex justify-between pt-4">
            <button
              onClick={() => setStep(2)}
              className="px-6 py-3 rounded-xl border border-slate-200 dark:border-slate-700 text-slate-700 dark:text-slate-300 font-semibold"
            >
              Back
            </button>
            <button
              onClick={handleFinalSubmit}
              disabled={isSubmitting}
              className="inline-flex items-center px-8 py-3.5 rounded-xl text-white bg-emerald-600 hover:bg-emerald-700 font-semibold shadow-lg shadow-emerald-500/25 transition disabled:opacity-50"
            >
              <FileCheck className="w-5 h-5 mr-2" />
              {isSubmitting ? 'Submitting Application...' : 'Confirm & Submit Application'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
};
