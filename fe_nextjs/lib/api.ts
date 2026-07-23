import axios from "axios";
export type { ApiResponse, BaseResponseError } from "@/types/api";

const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? "https://localhost:7124";

export const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
});

api.interceptors.request.use((config) => {
  if (typeof window !== "undefined") {
    const token = localStorage.getItem("accessToken");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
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
