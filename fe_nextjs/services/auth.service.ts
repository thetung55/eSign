import axios from "axios";
import api from "@/lib/api";
import type { ApiResponse } from "@/types/api";
import type { LoginRequest, LoginResponse, AuthUser, TenantOption, OrganizationOptions } from "@/types/auth";

export const authService = {
  login: async (data: LoginRequest) => {
    try {
      const response = await api.post<ApiResponse<LoginResponse>>("/api/auth/login", data);
      return { kind: "login" as const, response: response.data };
    } catch (error) {
      if (axios.isAxiosError<ApiResponse<TenantOption[]>>(error) &&
          error.response?.status === 409 && Array.isArray(error.response.data.data)) {
        return { kind: "select-tenant" as const, tenants: error.response.data.data };
      }
      throw error;
    }
  },

  organizations: async () => {
    const response = await api.get<ApiResponse<OrganizationOptions>>("/api/tenant/organizations", {
      skipOrgScope: true,
    });
    return response.data.data;
  },

  me: async () => {
    const response = await api.get<ApiResponse<AuthUser>>("/api/auth/me");
    return response.data;
  },

  logout: async (refreshToken: string | null) => {
    const response = await api.post<ApiResponse>("/api/auth/logout", {
      refreshToken,
    });
    return response.data;
  },

  refresh: async (accessToken: string, refreshToken: string) => {
    const response = await api.post<
      ApiResponse<{ accessToken: string; refreshToken: string }>
    >("/api/auth/refresh", {
      accessToken,
      refreshToken,
    });
    return response.data;
  },
};
