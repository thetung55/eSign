import api from "@/lib/api";
import type { ApiResponse } from "@/types/api";
import type { LoginRequest, LoginResponse, AuthUser } from "@/types/auth";

export const authService = {
  login: async (data: LoginRequest) => {
    const response = await api.post<ApiResponse<LoginResponse>>(
      "/api/auth/login",
      data
    );
    // response.data = ApiResponse<LoginResponse>; unwrap .data để lấy LoginResponse
    return response.data.data!;
  },

  me: async () => {
    const response = await api.get<ApiResponse<AuthUser>>("/api/auth/me");
    return response.data.data!;
  },

  logout: async (refreshToken: string | null) => {
    await api.post<ApiResponse>("/api/auth/logout", { refreshToken });
  },

  refresh: async (accessToken: string, refreshToken: string) => {
    const response = await api.post<
      ApiResponse<{ accessToken: string; refreshToken: string }>
    >("/api/auth/refresh", { accessToken, refreshToken });
    return response.data.data!;
  },
};
