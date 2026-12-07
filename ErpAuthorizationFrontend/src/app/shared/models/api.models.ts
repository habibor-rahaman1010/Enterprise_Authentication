/** Response of a POST that created something. */
export interface CreatedResponse {
  id: string;
  message: string;
}

/** Response that only carries a human-readable message. */
export interface MessageResponse {
  message: string;
}
