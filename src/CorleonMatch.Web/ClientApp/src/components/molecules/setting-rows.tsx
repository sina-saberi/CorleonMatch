export function SettingRows({ rows }: { rows: { label: string; value: string }[] }) {
  return <dl className="divide-y">{rows.map(({ label, value }) => <div key={label} className="flex items-start justify-between gap-3 py-2.5 text-sm"><dt className="text-muted-foreground">{label}</dt><dd className="min-w-0 break-words text-end font-medium tabular-nums" dir="auto">{value}</dd></div>)}</dl>
}
