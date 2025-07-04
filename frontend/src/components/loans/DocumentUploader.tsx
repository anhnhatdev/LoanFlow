import React, { useState } from 'react';
import { Upload, FileText, CheckCircle2, AlertCircle, Trash2 } from 'lucide-react';
import type { DocumentType } from '../../types/loan';
import { apiClient } from '../../services/api';
import type { ApiResponse } from '../../types/auth';

interface DocumentUploaderProps {
  loanId: string;
  onUploaded?: () => void;
}

export const DocumentUploader: React.FC<DocumentUploaderProps> = ({ loanId, onUploaded }) => {
  const [selectedType, setSelectedType] = useState<DocumentType>('IncomeProof');
  const [file, setFile] = useState<File | null>(null);
  const [uploadProgress, setUploadProgress] = useState<number>(0);
  const [isUploading, setIsUploading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [successMsg, setSuccessMsg] = useState<string | null>(null);

  const handleFileSelect = (e: React.ChangeEvent<HTMLInputElement>) => {
    setError(null);
    setSuccessMsg(null);
    if (!e.target.files || e.target.files.length === 0) return;

    const selected = e.target.files[0];
    const allowedExtensions = ['pdf', 'jpg', 'jpeg', 'png'];
    const ext = selected.name.split('.').pop()?.toLowerCase();

    if (!ext || !allowedExtensions.includes(ext)) {
      setError('Invalid file type. Allowed formats: PDF, JPG, PNG.');
      return;
    }

    if (selected.size > 5 * 1024 * 1024) {
      setError('File size exceeds maximum allowed threshold of 5MB.');
      return;
    }

    setFile(selected);
  };

  const handleUpload = async () => {
    if (!file) return;
    setIsUploading(true);
    setError(null);
    setUploadProgress(20);

    const formData = new FormData();
    formData.append('file', file);
    formData.append('documentType', selectedType);

    try {
      setUploadProgress(60);
      const response = await apiClient.post<ApiResponse<any>>(
        `/api/loans/${loanId}/documents`,
        formData,
        { headers: { 'Content-Type': 'multipart/form-data' } }
      );

      setUploadProgress(100);
      if (response.data.success) {
        setSuccessMsg(`File "${file.name}" uploaded successfully.`);
        setFile(null);
        if (onUploaded) onUploaded();
      } else {
        setError(response.data.errorMessage || 'Upload failed.');
      }
    } catch (err: any) {
      setError(err.response?.data?.errorMessage || 'An error occurred during file upload.');
    } finally {
      setIsUploading(false);
      setTimeout(() => setUploadProgress(0), 1000);
    }
  };

  return (
    <div className="bg-slate-50 dark:bg-slate-800/40 p-6 rounded-2xl border border-slate-200 dark:border-slate-700 space-y-4">
      <h4 className="font-bold text-sm text-slate-900 dark:text-white flex items-center">
        <Upload className="w-4 h-4 mr-2 text-blue-600" /> Upload Supplementary Document
      </h4>

      {error && (
        <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs flex items-center space-x-2">
          <AlertCircle className="w-4 h-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {successMsg && (
        <div className="p-3 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-700 text-xs flex items-center space-x-2">
          <CheckCircle2 className="w-4 h-4 shrink-0" />
          <span>{successMsg}</span>
        </div>
      )}

      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div>
          <label className="block text-xs font-semibold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1.5">
            Document Category
          </label>
          <select
            value={selectedType}
            onChange={(e) => setSelectedType(e.target.value as DocumentType)}
            className="w-full px-3 py-2.5 bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-sm font-medium"
          >
            <option value="IncomeProof">Income Proof / Payslip</option>
            <option value="BankStatement">Bank Account Statement</option>
            <option value="IdCard">ID Card / Passport</option>
            <option value="EmploymentContract">Employment Contract</option>
            <option value="CollateralDocument">Collateral Document</option>
            <option value="Other">Other Supplementary</option>
          </select>
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1.5">
            Select File (Max 5MB)
          </label>
          <input
            type="file"
            accept=".pdf,.jpg,.jpeg,.png"
            onChange={handleFileSelect}
            className="w-full text-xs file:mr-3 file:py-2 file:px-4 file:rounded-xl file:border-0 file:text-xs file:font-semibold file:bg-blue-50 file:text-blue-700 hover:file:bg-blue-100 cursor-pointer"
          />
        </div>
      </div>

      {file && (
        <div className="flex items-center justify-between p-3 rounded-xl bg-white dark:bg-slate-800 border border-slate-200 dark:border-slate-700">
          <div className="flex items-center space-x-2 truncate">
            <FileText className="w-4 h-4 text-blue-600 shrink-0" />
            <span className="text-xs font-medium truncate">{file.name} ({(file.size / 1024 / 1024).toFixed(2)} MB)</span>
          </div>
          <button
            onClick={() => setFile(null)}
            className="p-1 text-slate-400 hover:text-rose-600"
          >
            <Trash2 className="w-4 h-4" />
          </button>
        </div>
      )}

      {uploadProgress > 0 && (
        <div className="w-full bg-slate-200 rounded-full h-2 overflow-hidden">
          <div
            className="bg-blue-600 h-2 transition-all duration-300 rounded-full"
            style={{ width: `${uploadProgress}%` }}
          />
        </div>
      )}

      <button
        onClick={handleUpload}
        disabled={!file || isUploading}
        className="w-full py-2.5 px-4 rounded-xl bg-blue-600 hover:bg-blue-700 text-white font-semibold text-xs shadow-md shadow-blue-500/20 transition disabled:opacity-50"
      >
        {isUploading ? 'Uploading Document...' : 'Upload & Attach to Loan'}
      </button>
    </div>
  );
};
