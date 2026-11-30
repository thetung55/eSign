import axios from "axios";
import { useAuthStore } from "@/stores/auth-store";

declare module "axios" {
  interface AxiosRequestConfig {
    skipOrgScope?: boolean;
    requestScope?: { userId?: string; tenantId?: string | null; orgId: string | null };
    _retry?: boolean;
  }
}

const api = axios.create({
  baseURL: process.env.NEXT_PUBLIC_API_URL,
  headers: {
    "Content-Type": "application/json",
  },
});

// Request interceptor: attach access token
api.interceptors.request.use((config) => {
  const { accessToken, user, activeOrgId } = useAuthStore.getState();
  if (config.url === "/api/auth/login" || config.url === "/api/auth/refresh") return config;

  const orgId = user?.tenantId && !config.skipOrgScope && !config.url?.startsWith("/api/auth/")
    ? activeOrgId : null;
  if (config.requestScope &&
      (config.requestScope.userId !== user?.id ||
       config.requestScope.tenantId !== user?.tenantId ||
       config.requestScope.orgId !== orgId)) {
    throw new axios.CanceledError("The request scope changed");
  }
  config.requestScope = { userId: user?.id, tenantId: user?.tenantId, orgId };
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  if (orgId) config.headers.set("X-Org-Id", orgId);
  return config;
});

// Response interceptor: auto refresh on 401
let isRefreshing = false;
let failedQueue: Array<{
  resolve: (value: unknown) => void;
  reject: (reason: unknown) => void;
}> = [];

const processQueue = (error: unknown) => {
  failedQueue.forEach((prom) => {
    if (error) {
      prom.reject(error);
    } else {
      prom.resolve(undefined);
    }
  });
  failedQueue = [];
};

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;

    if (error.response?.status === 401 && originalRequest &&
        originalRequest.url !== "/api/auth/login" &&
        originalRequest.url !== "/api/auth/refresh" &&
        !originalRequest._retry) {
      originalRequest._retry = true;
      if (isRefreshing) {
        return new Promise((resolve, reject) => {
          failedQueue.push({ resolve, reject });
        }).then(() => api(originalRequest));
      }

      const { accessToken, refreshToken, setTokens, logout } =
        useAuthStore.getState();

      if (!refreshToken) {
        logout();
        return Promise.reject(error);
      }

      isRefreshing = true;
      try {
        const response = await axios.post(
          `${process.env.NEXT_PUBLIC_API_URL}/api/auth/refresh`,
          {
            accessToken,
            refreshToken,
          }
        );

        const { accessToken: newAccess, refreshToken: newRefresh } =
          response.data.data;
        if (useAuthStore.getState().refreshToken !== refreshToken)
          throw new axios.CanceledError("The session changed");
        setTokens(newAccess, newRefresh);

        processQueue(null);
        return api(originalRequest);
      } catch (refreshError) {
        processQueue(refreshError);
        if (useAuthStore.getState().refreshToken === refreshToken) logout();
        return Promise.reject(refreshError);
      } finally {
        isRefreshing = false;
      }
    }

    return Promise.reject(error);
  }
);

export default api;
