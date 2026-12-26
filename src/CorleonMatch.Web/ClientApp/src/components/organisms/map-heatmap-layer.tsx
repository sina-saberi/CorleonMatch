import { useId } from 'react'
import { SVGOverlay } from 'react-leaflet'
import type { MapHeatmapReport } from '@/api/generated/models'
import type { TacticalMapContext } from '@/components/organisms/tactical-map'
import { mapHeatmapPoint } from '@/lib/map-heatmap'

/** Captured cells are floored world coordinates; plot their centres, including negative cells. */
export function MapHeatmapLayer({ context, report }: { context: TacticalMapContext; report: MapHeatmapReport }) {
  const gradient = useId().replaceAll(':', '')
  const { width, height, worldUnitsPerPixel } = context.metadata
  const plotted = report.cells.flatMap(cell => {
    const position = context.project(mapHeatmapPoint(cell, report.cellSize))
    return position ? [{ cell, position }] : []
  })
  const max = plotted.reduce((value, { cell }) => Math.max(value, Number(cell.count)), 1)
  const radius = Number(report.cellSize) * 1.5 / worldUnitsPerPixel
  return <SVGOverlay bounds={[[0, 0], [height, width]]} attributes={{ viewBox: `0 0 ${width} ${height}`, 'aria-hidden': 'true', 'pointer-events': 'none' }}>
    <defs><radialGradient id={gradient}>
      <stop offset="0%" stopColor="var(--primary)" stopOpacity="0.95"/>
      <stop offset="40%" stopColor="var(--primary)" stopOpacity="0.65"/>
      <stop offset="100%" stopColor="var(--primary)" stopOpacity="0"/>
    </radialGradient></defs>
    {plotted.map(({ cell, position }) => <circle key={`${cell.x}:${cell.y}`} cx={position[1]} cy={height - position[0]} r={radius}
      fill={`url(#${gradient})`} opacity={0.25 + 0.75 * Math.sqrt(Number(cell.count) / max)}/>)}
  </SVGOverlay>
}
