export function isDelayed(run: { startedAt: string; receivedAt: string }): boolean {
  return Date.parse(run.receivedAt) - Date.parse(run.startedAt) > 60_000
}
