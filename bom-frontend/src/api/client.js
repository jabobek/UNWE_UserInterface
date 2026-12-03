import { API_URL } from "../config";

let accessTokenRef = null;
let refreshHandler = null;
let unauthorizedHandler = null;
let inFlightRefresh = null;

export function setApiAccessToken(token) {
  accessTokenRef = token || null;
}

export function registerAuthHandlers({ onRefresh, onUnauthorized }) {
  refreshHandler = onRefresh;
  unauthorizedHandler = onUnauthorized;
}

export class ApiError extends Error {
  constructor(message, status, data = null) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.data = data;
  }
}

async function parseErrorResponse(response) {
  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("application/json")) {
    try {
      const data = await response.json();
      const message =
        data?.message ||
        data?.title ||
        (data?.errors ? Object.values(data.errors).flat().join(" ") : null) ||
        `Request failed (${response.status})`;
      return { message, data };
    } catch {
      return { message: `Request failed (${response.status})`, data: null };
    }
  }
  const text = await response.text().catch(() => "");
  return { message: text || `Request failed (${response.status})`, data: null };
}

async function ensureRefreshedToken() {
  if (!refreshHandler) return null;
  if (!inFlightRefresh) {
    inFlightRefresh = Promise.resolve()
      .then(() => refreshHandler())
      .finally(() => {
        inFlightRefresh = null;
      });
  }
  return inFlightRefresh;
}

/**
 * Central fetch wrapper with in-memory Bearer token injection and 401 refresh retry.
 */
export async function apiRequest(path, options = {}) {
  const {
    method = "GET",
    body,
    headers = {},
    skipAuth = false,
    responseType = "json",
    signal,
  } = options;

  const url = path.startsWith("http") ? path : `${API_URL}${path}`;
  const isFormData = typeof FormData !== "undefined" && body instanceof FormData;

  const buildHeaders = (tokenOverride) => {
    const merged = { ...headers };
    if (!isFormData && body !== undefined && !merged["Content-Type"]) {
      merged["Content-Type"] = "application/json";
    }
    const token = tokenOverride !== undefined ? tokenOverride : accessTokenRef;
    if (!skipAuth && token) {
      merged.Authorization = `Bearer ${token}`;
    }
    return merged;
  };

  const execute = (tokenOverride) =>
    fetch(url, {
      method,
      headers: buildHeaders(tokenOverride),
      body:
        body === undefined
          ? undefined
          : isFormData || typeof body === "string"
            ? body
            : JSON.stringify(body),
      credentials: "include",
      signal,
    });

  let response = await execute();

  if (response.status === 401 && !skipAuth) {
    const newToken = await ensureRefreshedToken();
    if (newToken) {
      response = await execute(newToken);
    } else if (unauthorizedHandler) {
      unauthorizedHandler();
    }
  }

  if (!response.ok) {
    const { message, data } = await parseErrorResponse(response);
    throw new ApiError(message, response.status, data);
  }

  if (response.status === 204) {
    return null;
  }

  if (responseType === "blob") {
    return response.blob();
  }
  if (responseType === "arrayBuffer") {
    return response.arrayBuffer();
  }
  if (responseType === "text") {
    return response.text();
  }

  const contentType = response.headers.get("content-type") || "";
  if (contentType.includes("application/json")) {
    return response.json();
  }
  return null;
}

export const api = {
  get: (path, options = {}) => apiRequest(path, { ...options, method: "GET" }),
  post: (path, body, options = {}) => apiRequest(path, { ...options, method: "POST", body }),
  put: (path, body, options = {}) => apiRequest(path, { ...options, method: "PUT", body }),
  delete: (path, options = {}) => apiRequest(path, { ...options, method: "DELETE" }),
};
