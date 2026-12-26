import type { MapHeatmapCell } from '@/api/generated/models'

/** Captured cells use floor(world / cellSize), including negative coordinates. */
export function mapHeatmapPoint(cell: MapHeatmapCell, cellSize: number | string) {
  return { x: (Number(cell.x) + 0.5) * Number(cellSize), y: (Number(cell.y) + 0.5) * Number(cellSize), z: 0 }
}
