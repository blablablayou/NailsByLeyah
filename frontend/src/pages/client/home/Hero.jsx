import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { prefersReducedMotion } from './motion'

/**
 * Hero, laid out like the second reference: on a soft gray band, the headline, a short peach rule, a line about the
 * salon and a peach pill Book an Appointment on the left; two hands over a peach brush stroke on the right.
 *
 * The artwork (public/img/hero-hands.png) is cropped from that reference. It is temporary: the hands are not Leah's
 * work, and her own photo replaces it later (D4). Phones and tablets show the text first, then the hands.
 *
 * The opening animation stays (D11): the copy appears, whole, once it ends (`revealAfter` ms), instead of typing.
 * On later visits in the same session (no opening animation) the text and hands still fade up as the page opens.
 */
export function Hero({ bookTo, revealAfter = 0 }) {
  // Starts hidden every time the home page opens, so the text and hands fade up on each visit, not only after the
  // opening animation. With no opening animation the fade starts on the next frames, once the hidden state is painted.
  const [shown, setShown] = useState(prefersReducedMotion)
  useEffect(() => {
    if (shown) return undefined
    if (revealAfter > 0) {
      const timer = setTimeout(() => setShown(true), revealAfter)
      return () => clearTimeout(timer)
    }
    let frame = requestAnimationFrame(() => { frame = requestAnimationFrame(() => setShown(true)) })
    return () => cancelAnimationFrame(frame)
  }, [shown, revealAfter])

  return (
    <section className="hm-hero hm-section" id="hero" tabIndex={-1} aria-labelledby="hero-title">
      <div className={shown ? 'hm-hero-card is-shown' : 'hm-hero-card'}>
        <span className="hm-hero-art" aria-hidden="true" />
        <div className="hm-hero-copy">
          {/* Two lines, one thought each; read as a single headline. */}
          <h1 id="hero-title"><span>Beautiful Nails,</span> <span>Beautiful You.</span></h1>
          <span className="hm-hero-rule" aria-hidden="true" />
          <p className="hm-hero-lead">
            Classic manicures to creative nail art, each set made with care at NailsByLeyah.
          </p>
          <Link to={bookTo} className="hm-hero-cta">Book an Appointment</Link>
        </div>
      </div>
    </section>
  )
}
