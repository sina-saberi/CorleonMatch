import { assets } from '@/constants/assets'
import { CardBannerEffect } from '@/components/atoms/card-banner-effect'

type Props = { image?: string; variant?: 'card' | 'detail' }

export function MatchArtwork({ image, variant = 'detail' }: Props) {
  if (variant === 'card') return <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden bg-muted">
    <img src={image || assets.dashboardBannerBackground} alt="" className="absolute inset-0 size-full object-cover object-center"
      onError={event => {
        if (event.currentTarget.getAttribute('src') !== assets.dashboardBannerBackground)
          event.currentTarget.src = assets.dashboardBannerBackground
      }} />
    <div className="absolute inset-0 bg-linear-to-t from-background/50 via-background/10 to-transparent" />
    <div className="absolute inset-y-0 left-0 w-2/5 overflow-hidden">
      {/* The asset's right half is transparent; fit the visible figures to this layer. */}
      <img src={assets.dashboardBannerSoldiers} alt="" className="absolute bottom-0 left-0 h-auto w-[190%] max-w-none" />
    </div>
    <CardBannerEffect className="absolute inset-y-0 right-0 h-full w-1/5" />
    <div className="absolute inset-x-0 bottom-0 h-16 bg-linear-to-t from-background/90 via-background/50 to-transparent" />
  </div>

  return <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden bg-muted">
    {image && <img src={image} alt="" className="absolute inset-0 size-full scale-125 object-cover" />}
    <img src={assets.dashboardBannerEffect} alt="" className="absolute inset-0 size-full object-cover opacity-40" />
    <div className="absolute inset-0 bg-linear-to-t from-background/50 via-background/10 to-transparent" />
    <img src={assets.dashboardBannerSoldiers} alt="" className="absolute bottom-0 left-0 h-full w-auto max-w-none" />
    <div className="absolute inset-x-0 bottom-0 h-20 bg-linear-to-t from-background/95 via-background/50 to-transparent" />
  </div>
}
