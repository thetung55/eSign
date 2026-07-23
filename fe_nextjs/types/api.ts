// ========== API Response wrapper (khớp chính xác với BE BaseResponse<T>) ==========
// BE: ProjectCore.Domain.Shared.RequestResponse.BaseResponse<T>
export interface BaseResponseError {
  /** Lỗi theo từng field: { "fieldName": ["msg1", "msg2"] } */
  fields: Record<string, string[]>;
}

export interface ApiResponse<T = unknown> {
  traceId?: string | null;
  spanId?: string | null;
  /** Dùng để truyền vào header traceparent của request tiếp theo */
  traceParent?: string | null;
  /** Thời điểm request (UTC) */
  timestamp?: string;
  /** Mã kết quả. Cấu trúc: {AssemblyName}:{Domain}:{Code}. VD: "ProjectCore.Presentation.API:AUTH:00000" */
  code?: string;
  /** Lỗi validation theo field (chỉ có khi HTTP 400) */
  error?: BaseResponseError | null;
  /** Dữ liệu trả về (chỉ có khi thành công) */
  data?: T;
}

// ========== Pagination (khớp với BE PagedResult<T>) ==========
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  pageIndex: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

// ========== Base audit fields (khớp với BE DomainDto) ==========
export interface DomainDto {
  status: string;
  createdBy?: string;
  createdDate?: string;
  updatedBy?: string;
  updatedDate?: string;
}
