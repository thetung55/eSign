import axios from "axios";
import { useAuthStore } from "@/stores/auth-store";
export type { ApiResponse, BaseResponseError } from "@/types/api";

const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? "https://localhost:7124";

export const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
});

function getAccessToken(): string | null {
  if (typeof window === "undefined") return null;

  // 1. Get token from Zustand store
  const storeToken = useAuthStore.getState().accessToken;
  if (storeToken) return storeToken;

  // 2. Fallback: Parse from auth-storage JSON in localStorage
  try {
    const raw = localStorage.getItem("auth-storage");
    if (raw) {
      const parsed = JSON.parse(raw);
      if (parsed?.state?.accessToken) return parsed.state.accessToken;
    }
  } catch {}

  // 3. Fallback: Check direct key or auth-token cookie
  const directToken = localStorage.getItem("accessToken");
  if (directToken) return directToken;

  const cookieMatch = document.cookie.match(/(?:^|; )auth-token=([^;]*)/);
  return cookieMatch ? decodeURIComponent(cookieMatch[1]) : null;
}

api.interceptors.request.use((config) => {
  const token = getAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

export type TenantNode = {
  id: string;
  code: string;
  name: string;
  parentId: string | null;
  left: number;
  right: number;
  level: number;
  isDeleted: boolean;
  children: TenantNode[];
};

export default api;
