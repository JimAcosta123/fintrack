interface Props {
  value: string;
  onChange: (month: string) => void;
}

export function MonthPicker({ value, onChange }: Props) {
  return (
    <label className="month-picker">
      Mes
      <input type="month" value={value} onChange={(e) => e.target.value && onChange(e.target.value)} />
    </label>
  );
}
