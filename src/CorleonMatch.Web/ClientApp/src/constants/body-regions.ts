/** Anatomical region identifiers used by front-facing body visualizations. */
export const silhouetteRegions = ['Head', 'Chest', 'Stomach', 'LeftArm', 'RightArm', 'LeftLeg', 'RightLeg'] as const
export type SilhouetteRegion = typeof silhouetteRegions[number]
