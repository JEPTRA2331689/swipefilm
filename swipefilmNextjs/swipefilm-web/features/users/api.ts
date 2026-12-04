import { api } from "@/lib/api";
import type { UserProfile, UserPreferences } from "@/features/profile/api";

export interface UserListItem {
  id: string;
  email: string;
  displayName: string;
  permissions: number;
  createdAt?: string;
  blockAdultContent?: boolean;
}

export async function getUsers(): Promise<UserListItem[]> {
  return api.get<UserListItem[]>("/api/users");
}

export async function getUser(userId: string): Promise<UserListItem> {
  return api.get<UserListItem>(`/api/users/${userId}`);
}

export async function updateUser(
  userId: string,
  data: Partial<
    Pick<UserProfile, "email" | "displayName" | "blockAdultContent">
  >,
): Promise<UserListItem> {
  return api.put<UserListItem>(`/api/users/${userId}`, data);
}

export async function getUserPreferences(
  userId: string,
): Promise<UserPreferences> {
  return api.get<UserPreferences>(`/api/users/${userId}/preferences`);
}

export async function updateUserPreferencesById(
  userId: string,
  prefs: UserPreferences,
): Promise<UserPreferences> {
  return api.put<UserPreferences>(`/api/users/${userId}/preferences`, prefs);
}

export async function deleteUser(userId: string): Promise<void> {
  await api.delete(`/api/users/${userId}`);
}

export async function updateUserPermissions(
  userId: string,
  permissions: number,
): Promise<void> {
  await api.put(`/api/permissions/${userId}`, { permissions });
}

export async function applyPermissionPreset(
  userId: string,
  preset: "none" | "user" | "admin",
): Promise<void> {
  await api.put(`/api/permissions/${userId}/preset`, { preset });
}

export async function getDefaultPermissions(): Promise<{
  defaultPermissions: number;
}> {
  return api.get("/api/permissions/defaults");
}

export async function updateDefaultPermissions(
  permissions: number,
): Promise<void> {
  await api.put("/api/permissions/defaults", { permissions });
}
