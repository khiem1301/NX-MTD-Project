export type TeamLookup = {
  teamId: number;
  teamCode: string;
  teamType: 'Cutting' | 'Sewing' | 'Office';
};

export type GradeCodeLookup = { gradeCode: string; status: string };

export type EmployeeLookup = {
  employeeId: number;
  employeeCode: string;
  fullName: string;
  role: string;
  teamId: number | null;
  payType: string;
  currentGradeCode?: string | null;
};
