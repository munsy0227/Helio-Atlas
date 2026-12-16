# SPDX-License-Identifier: GPL-3.0-only

"""Rasterize the original interface symbols. Requires librsvg's rsvg-convert."""
from pathlib import Path
import subprocess

OUT = Path(__file__).resolve().parents[2] / 'Assets/HelioAtlas/Resources/Atlas/UI'
SYMBOLS = {
    'back': 'M21 12H3M10 5l-7 7 7 7',
    'next': 'M9 5l7 7-7 7',
    'previous': 'M15 5l-7 7 7 7',
    'close': 'M5 5l14 14M5 19L19 5',
    'calendar': 'M4 5H20V21H4ZM8 3V7M16 3V7M4 10H20M8 15H10M14 15H16',
    'plus': 'M5 12H19M12 5V19',
    'minus': 'M5 12H19',
    'clock': 'M22 12A10 10 0 1 1 2 12A10 10 0 0 1 22 12M12 6V12L16 15',
    'help': 'M22 12A10 10 0 1 1 2 12A10 10 0 0 1 22 12M9 9C9 4.8 15.5 5.4 15.5 9C15.5 11.8 12 11.2 12 14M12 17.2v.3',
    'catalog': 'M4 4h6v6H4ZM14 4h6v6h-6ZM4 14h6v6H4ZM14 14h6v6h-6Z',
    'options': 'M3 7H7M12 7H21M3 17H12M17 17H21M12 7A2.5 2.5 0 1 1 7 7A2.5 2.5 0 0 1 12 7M17 17A2.5 2.5 0 1 1 12 17A2.5 2.5 0 0 1 17 17',
    'expand': 'M3 9V3H9M15 3H21V9M3 15V21H9M21 15V21H15',
    'orbit': 'M20 5A10.7 5 -32 1 1 4 19A10.7 5 -32 1 1 20 5M14 12A2 2 0 1 1 10 12A2 2 0 1 1 14 12',
    'check': 'M4 12L10 18L20 6',
    'pause': 'M6 4H10V20H6ZM14 4H18V20H14Z',
    'play': 'M6 3L21 12L6 21Z',
    'reverse': 'M20 5L11 12L20 19ZM10 5L1 12L10 19Z',
    'forward': 'M4 5L13 12L4 19ZM14 5L23 12L14 19Z',
    'dot': 'M20 12A8 8 0 1 1 4 12A8 8 0 1 1 20 12',
    'select': 'M1 12A11 11 0 1 0 23 12A11 11 0 1 0 1 12',
}


def render(name, shape, size=80):
    svg = (
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" '
        f'width="{size}" height="{size}">{shape}</svg>'
    )
    subprocess.run(['rsvg-convert', '-o', str(OUT / (name + '.png'))],
                   input=svg.encode(), check=True)


if __name__ == '__main__':
    OUT.mkdir(exist_ok=True, parents=True)
    for key, path in SYMBOLS.items():
        fill = key in ('pause', 'play', 'reverse', 'forward', 'dot')
        style = 'fill="white"' if fill else 'fill="none" stroke="white"'
        width = .55 if key == 'select' else 1.7
        render(key, f'<path d="{path}" {style} stroke-width="{width}" '
                    'stroke-linecap="round" stroke-linejoin="round"/>')
    render('brand', '''
        <g transform="rotate(-35 12 12)" fill="none" stroke="white">
          <circle cx="12" cy="12" r="7.6" stroke-width="0.9"/>
          <ellipse cx="12" cy="12" rx="12.7" ry="2.8" stroke-width="0.9"/>
          <circle cx="12" cy="12" r="3.6" fill="white" stroke="none"/>
          <circle cx="17.1" cy="6.35" r="1.5" fill="white" stroke="none"/>
        </g>''', 192)
    render('plate', '<rect width="24" height="24" rx="6" fill="white"/>', 96)
    render('outline', '<rect x=".24" y=".24" width="23.52" height="23.52" '
                      'rx="6" fill="none" stroke="white" stroke-width=".48"/>', 96)
    render('HelioAtlas', '''
        <defs>
          <radialGradient id="sky" cx=".28" cy=".24" r="1">
            <stop stop-color="#203856"/>
            <stop offset="1" stop-color="#060e1e"/>
          </radialGradient>
          <linearGradient id="sun" x1="0" y1="0" x2=".95" y2=".75">
            <stop stop-color="#fff0c2"/>
            <stop offset=".5" stop-color="#ffc078"/>
            <stop offset="1" stop-color="#fe8748"/>
          </linearGradient>
        </defs>
        <rect x=".2" y=".2" width="23.6" height="23.6" rx="5.4"
              fill="url(#sky)" stroke="#375477" stroke-width=".36"/>
        <g transform="translate(1.68 1.68) scale(.86) rotate(-35 12 12)"
           fill="none" stroke="#ffbd78" stroke-width="1.08">
          <circle cx="12" cy="12" r="7.6"/>
          <ellipse cx="12" cy="12" rx="12.7" ry="2.8"/>
          <circle cx="12" cy="12" r="3.8" fill="url(#sun)" stroke="none"/>
          <circle cx="17.1" cy="6.35" r="1.65" fill="#ffe9b7" stroke="none"/>
        </g>''', 512)
