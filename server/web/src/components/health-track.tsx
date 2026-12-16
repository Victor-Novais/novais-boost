import { useId } from 'react'
import { cn } from 'cn'

type HealthTrackProps = {
  value: number
  className?: string
}

export function HealthTrack({ value, className }: HealthTrackProps) {
  const gradientId = `health-track-${useId().replace(/:/g, '')}`
  const width = Number.isFinite(value) ? Math.max(0, Math.min(100, value)) : 0

  return (
    <span className={cn('health-track', className)} aria-hidden="true">
      <svg viewBox="0 0 100 5" preserveAspectRatio="none">
        <defs>
          <linearGradient id={gradientId}>
            <stop stopColor="#7c3aed" />
            <stop offset="1" stopColor="#c084fc" />
          </linearGradient>
        </defs>
        <rect width="100" height="5" className="health-track-background" />
        <rect width={width} height="5" fill={`url(#${gradientId})`} />
      </svg>
    </span>
  )
}
