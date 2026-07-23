import type { ApiResponse } from "@/types/api";
import axios from "axios";

/**
 * Extract user-friendly error message from any error.
 * Works with:
 * - Axios errors with BaseResponse body (BE validation, domain errors)
 * - Axios errors with non-BaseResponse body (network, etc.)
 * - Plain Error objects
 * - Unknown errors
 */
export function extractErrorMessage(error: unknown): string {
  // Axios error with response from BE
  if (axios.isAxiosError(error) && error.response?.data) {
    const data = error.response.data as ApiResponse;

    // BE BaseResponse format — validation errors theo field
    if (data.error?.fields) {
      const fieldErrors = Object.values(data.error.fields).flat();
      if (fieldErrors.length) return fieldErrors.join("; ");
    }

    // Fallback: dùng code nếu có (VD: "ProjectCore.Presentation.API:AUTH:00002")
    if (data.code) return data.code;

    // Fallback: ASP.NET ProblemDetails hoặc format khác
    if (typeof data === "object" && "title" in data) {
      return (data as { title: string }).title;
    }
  }

  // Axios error without response (network error)
  if (axios.isAxiosError(error) && !error.response) {
    return "Unable to connect to the server";
  }

  // Standard Error
  if (error instanceof Error) {
    return error.message;
  }

  return "An unexpected error occurred";
}

/**
 * Check if an ApiResponse indicates success.
 * BE không trả về field "success", nên kiểm tra dựa vào data !== undefined/null.
 */
export function isSuccess<T>(response: ApiResponse<T>): response is ApiResponse<T> & { data: T } {
  return response.data !== undefined && response.data !== null;
}

/**
 * Lấy danh sách lỗi theo field từ BE validation response.
 * Trả về object { fieldName: ["error msg", ...] } hoặc {} nếu không có lỗi.
 */
export function getFieldErrors(error: unknown): Record<string, string[]> {
  if (axios.isAxiosError(error) && error.response?.data) {
    const data = error.response.data as ApiResponse;
    if (data.error?.fields) return data.error.fields;
  }
  return {};
}

