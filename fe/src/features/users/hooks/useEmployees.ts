import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { MESSAGES } from '@/constants/messages';
import { useApiMutation } from '@/hooks/useApiMutation';
import { useRolePath } from '@/hooks/useRolePath';
import { employeeApi } from '../api/employeeApi';
import type {
  AdminUpdatePayload,
  CreateEmployeePayload,
  EmployeeQuery,
  ManagerUpdatePayload,
  SetEmployeeGradePayload,
} from '../types';

export const EMPLOYEES_KEY = ['employees'] as const;
/** Đổi nhân viên / tổ thì tra cứu tổ và thành viên của luồng khác cũng phải tải lại. */
const HR_LOOKUPS_KEY = ['hr-lookups'] as const;
const TEAMS_KEY = ['teams'] as const;

export const useEmployees = (query: EmployeeQuery) => {
  const role = useRolePath();
  return useQuery({
    queryKey: [...EMPLOYEES_KEY, 'list', role, query],
    queryFn: () => employeeApi.list(role, query),
    placeholderData: keepPreviousData,
  });
};

export const useEmployee = (id: number | null) => {
  const role = useRolePath();
  return useQuery({
    queryKey: [...EMPLOYEES_KEY, 'detail', role, id],
    queryFn: () => employeeApi.get(role, id as number),
    enabled: id !== null,
  });
};

const invalidate = [EMPLOYEES_KEY, TEAMS_KEY, HR_LOOKUPS_KEY];

export const useCreateEmployee = () => {
  const role = useRolePath();
  return useApiMutation((body: CreateEmployeePayload) => employeeApi.create(role, body), {
    invalidate,
    successMessage: MESSAGES.hr.employeeCreated,
  });
};

/** DEV-ALL-222: Admin / Quản đốc đặt bậc trực tiếp cho công nhân (không qua đề xuất của tổ trưởng). */
export const useSetEmployeeGrade = () => {
  const role = useRolePath();
  return useApiMutation((body: SetEmployeeGradePayload) => employeeApi.setGrade(role, body), {
    invalidate: [...invalidate, ['grade']],
  });
};

/** Admin sửa đủ trường; Quản đốc sửa các trường như Admin nhưng không gán được vai trò Admin / Kế toán. */
export const useUpdateEmployee = (id: number) => {
  const role = useRolePath();
  return useApiMutation(
    (body: AdminUpdatePayload | ManagerUpdatePayload) =>
      role === 'admin'
        ? employeeApi.adminUpdate(id, body as AdminUpdatePayload)
        : employeeApi.managerUpdate(id, body as ManagerUpdatePayload),
    { invalidate, successMessage: MESSAGES.common.saved },
  );
};

export const useResignEmployee = (id: number) => {
  const role = useRolePath();
  return useApiMutation(
    (body: { resignDate: string; reason: string; rowVer: string }) =>
      employeeApi.resign(role, id, body),
    { invalidate },
  );
};

export const useLockAccount = (id: number) => {
  const role = useRolePath();
  return useApiMutation((reason: string) => employeeApi.lock(role, id, reason), { invalidate });
};

export const useUnlockAccount = (id: number) => {
  const role = useRolePath();
  return useApiMutation(() => employeeApi.unlock(role, id), { invalidate });
};

export const useResetPassword = (id: number) => {
  const role = useRolePath();
  return useApiMutation(() => employeeApi.resetPassword(role, id), { invalidate });
};
