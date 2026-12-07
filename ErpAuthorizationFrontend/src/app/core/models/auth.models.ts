export interface LoginRequest {
  userName: string;
  password: string;
}

/** Self-registration. The new account has no access until an administrator assigns a role. */
export interface RegisterRequest {
  userName: string;
  password: string;
}

export interface RegisterResult {
  id: string;
  message: string;
}
/** The refresh token is NOT part of any response: it lives in an HttpOnly cookie that JavaScript cannot read. */
export interface AccessTokenResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
}
export interface LoginResult extends AccessTokenResponse {
  userId: string;
}
export interface Me {
  userId: string;
  userName: string;
  version: number;
  permissions: string[];
  scopes: Record<string, string>;
}
