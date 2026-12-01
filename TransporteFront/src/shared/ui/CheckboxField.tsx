import type { UseFormRegisterReturn } from 'react-hook-form';

interface CheckboxFieldProps {
  label: string;
  description: string;
  disabled: boolean;
  registration: UseFormRegisterReturn;
}

/** Casilla con título y descripción, para usar con `register` de react-hook-form. */
export const CheckboxField = ({ label, description, disabled, registration }: CheckboxFieldProps) => (
  <label className="flex items-start gap-3 rounded-2xl border border-gray-200 p-4 dark:border-[#3f3f46]">
    <input
      type="checkbox"
      className="mt-1 h-4 w-4 rounded border-gray-300 text-[#1d8ca5] focus:ring-[#1d8ca5]"
      disabled={disabled}
      {...registration}
    />
    <div>
      <p className="text-sm font-semibold text-gray-900 dark:text-white">{label}</p>
      <p className="text-xs text-gray-500 dark:text-gray-400">{description}</p>
    </div>
  </label>
);
