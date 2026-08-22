import React, { createContext, useContext, useState, useEffect, type ReactNode } from 'react';
import { apiClient } from '../services/api';
import type { ApiResponse, AuthResponse, UserRole } from '../types/auth';

export interface UserSession {
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
}

interface AuthContextType {
  user: UserSession | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<{ success: boolean; error?: string }>;
  register: (email: string, password: string, fullName: string, phoneNumber?: string, role?: UserRole) => Promise<{ success: boolean; error?: string }>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserSession | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  useEffect(() => {
    try {
      const storedUser = localStorage.getItem('loanflow_user');
      const token = localStorage.getItem('loanflow_access_token');
      if (storedUser && token) {
        setUser(JSON.parse(storedUser));
      }
    } catch {
      localStorage.removeItem('loanflow_user');
      localStorage.removeItem('loanflow_access_token');
      localStorage.removeItem('loanflow_refresh_token');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const login = async (email: string, password: string) => {
    try {
      const response = await apiClient.post<ApiResponse<AuthResponse>>('/api/auth/login', { email, password });
      if (response.data.success && response.data.data) {
        const { accessToken, refreshToken, userId, fullName, role } = response.data.data;
        const session: UserSession = { userId, email, fullName, role };

        localStorage.setItem('loanflow_access_token', accessToken);
        localStorage.setItem('loanflow_refresh_token', refreshToken);
        localStorage.setItem('loanflow_user', JSON.stringify(session));

        setUser(session);
        return { success: true };
      }
      return { success: false, error: response.data.errorMessage || 'Invalid credentials' };
    } catch (err: any) {
      const errorMsg = err.response?.data?.errorMessage || 'Login failed. Please check your credentials.';
      return { success: false, error: errorMsg };
    }
  };

  const register = async (email: string, password: string, fullName: string, phoneNumber?: string, role: UserRole = 'Customer') => {
    try {
      const response = await apiClient.post<ApiResponse<AuthResponse>>('/api/auth/register', {
        email,
        password,
        fullName,
        phoneNumber,
        role,
      });

      if (response.data.success && response.data.data) {
        const { accessToken, refreshToken, userId } = response.data.data;
        const session: UserSession = { userId, email, fullName, role };

        localStorage.setItem('loanflow_access_token', accessToken);
        localStorage.setItem('loanflow_refresh_token', refreshToken);
        localStorage.setItem('loanflow_user', JSON.stringify(session));

        setUser(session);
        return { success: true };
      }
      return { success: false, error: response.data.errorMessage || 'Registration failed' };
    } catch (err: any) {
      const errorMsg = err.response?.data?.errorMessage || 'Registration failed.';
      return { success: false, error: errorMsg };
    }
  };

  const logout = () => {
    localStorage.removeItem('loanflow_access_token');
    localStorage.removeItem('loanflow_refresh_token');
    localStorage.removeItem('loanflow_user');
    setUser(null);
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: !!user,
        isLoading,
        login,
        register,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = (): AuthContextType => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
