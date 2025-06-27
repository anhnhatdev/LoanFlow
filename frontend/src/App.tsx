import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './context/AuthContext';
import { Login } from './pages/Login';
import { Register } from './pages/Register';
import { Unauthorized } from './pages/Unauthorized';
import { ProtectedRoute } from './components/common/ProtectedRoute';

import { Dashboard } from './pages/customer/Dashboard';
import { NewLoan } from './pages/customer/NewLoan';
import { LoanDetail } from './pages/customer/LoanDetail';

import { ReviewerQueue } from './pages/reviewer/ReviewerQueue';
import { ReviewerWorkspace } from './pages/reviewer/ReviewerWorkspace';
import { ApproverQueue } from './pages/approver/ApproverQueue';
import { ApproverWorkspace } from './pages/approver/ApproverWorkspace';
import { AdminDashboard } from './pages/admin/AdminDashboard';
import { AdminManagement } from './pages/admin/AdminManagement';
import { AdminAudit } from './pages/admin/AdminAudit';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      refetchOnWindowFocus: false,
      retry: 1,
    },
  },
});

export const App: React.FC = () => {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            {/* Public Auth Routes */}
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />
            <Route path="/unauthorized" element={<Unauthorized />} />

            {/* Protected Universal Dashboard */}
            <Route element={<ProtectedRoute />}>
              <Route path="/dashboard" element={<Dashboard />} />
              <Route path="/loans/:id" element={<LoanDetail />} />
            </Route>

            {/* Customer Routes */}
            <Route element={<ProtectedRoute allowedRoles={['Customer']} />}>
              <Route path="/loans/new" element={<NewLoan />} />
            </Route>

            {/* Reviewer Routes */}
            <Route element={<ProtectedRoute allowedRoles={['Reviewer', 'Admin']} />}>
              <Route path="/reviewer/queue" element={<ReviewerQueue />} />
              <Route path="/reviewer/workspace/:id" element={<ReviewerWorkspace />} />
            </Route>

            {/* Approver Routes */}
            <Route element={<ProtectedRoute allowedRoles={['Approver', 'Admin']} />}>
              <Route path="/approver/queue" element={<ApproverQueue />} />
              <Route path="/approver/workspace/:id" element={<ApproverWorkspace />} />
            </Route>

            {/* Admin Routes */}
            <Route element={<ProtectedRoute allowedRoles={['Admin']} />}>
              <Route path="/admin/dashboard" element={<AdminDashboard />} />
              <Route path="/admin/management" element={<AdminManagement />} />
              <Route path="/admin/audit" element={<AdminAudit />} />
            </Route>

            {/* Default Catch-all */}
            <Route path="*" element={<Navigate to="/dashboard" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  );
};

export default App;
