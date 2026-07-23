import type { ApiResponse } from "@/types/api";
import { useAuthStore } from "@/stores/auth-store";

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

export type TenantInput = {
  code: string;
  name: string;
  parentId?: string | null;
};

export type TenantAuditLog = {
  id: string;
  action: string;
  performedBy: string | null;
  performedAt: string;
  beforeData: string | null;
  afterData: string | null;
  notes: string | null;
};

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

function getAccessToken(): string | null {
  if (typeof window === "undefined") return null;

  const storeToken = useAuthStore.getState().accessToken;
  if (storeToken) return storeToken;

  try {
    const raw = localStorage.getItem("auth-storage");
    if (raw) {
      const parsed = JSON.parse(raw);
      if (parsed?.state?.accessToken) return parsed.state.accessToken;
    }
  } catch {}

  const directToken = localStorage.getItem("accessToken");
  if (directToken) return directToken;

  const cookieMatch = document.cookie.match(/(?:^|; )auth-token=([^;]*)/);
  return cookieMatch ? decodeURIComponent(cookieMatch[1]) : null;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const token = getAccessToken();

  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(init?.headers ?? {}),
    },
    cache: "no-store",
  });

  const payload = (await response.json().catch(() => null)) as ApiResponse<T> | null;

  if (!response.ok) {
    // Ưu tiên lỗi field validation từ BE
    if (payload?.error?.fields) {
      const msgs = Object.values(payload.error.fields).flat();
      throw new Error(msgs.join("; "));
    }
    // Fallback: dùng code từ BE hoặc status HTTP
    throw new Error(payload?.code ?? `Request failed (${response.status})`);
  }

  // BE luôn bọc data trong { data: T, code, ... }
  return payload?.data as T;
}

export const tenantApi = {
  getTree: () => request<TenantNode[]>("/api/tenants"),
  create: (body: TenantInput) => request<{ id: string }>("/api/tenants", { method: "POST", body: JSON.stringify(body) }),
  update: (id: string, body: TenantInput) => request<void>(`/api/tenants/${id}`, { method: "PUT", body: JSON.stringify(body) }),
  softDelete: (id: string) => request<void>(`/api/tenants/${id}`, { method: "DELETE" }),
  restore: (id: string) => request<void>(`/api/tenants/${id}/restore`, { method: "PATCH" }),
  getAuditLogs: (id: string) => request<TenantAuditLog[]>(`/api/tenants/${id}/audit-logs`),
};

