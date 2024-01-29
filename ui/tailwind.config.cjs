const defaultTheme = require('tailwindcss/defaultTheme')

const round = (num) =>
  num
    .toFixed(7)
    .replace(/(\.[0-9]+?)0+$/, '$1')
    .replace(/\.0$/, '')
const em = (px, base) => `${round(px / base)}em`

/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class',
  content: [
    "./src/**/*.{js,ts,jsx,tsx}",
  ],
  theme: {
    fontSize: {
    '6xl': '1.37rem',
     '5xl': '1.29rem',
     '4xl': '1.21rem',
     '3xl': '1.14rem',
     '2xl': '1.07rem',
     'xl': '1.0rem',
     lg: '0.94rem',
     base: '0.88rem',
     sm:'0.82rem',
     xs: '0.77rem',
     


      // xs: '0.878rem',
      // sm: '0.937rem',
      // base: '1rem',
      // lg: '1.067rem',
      // xl: '1.138rem',
      // '2xl': '1.215rem',
      // '3xl': '1.296rem',
      // '4xl': '1.383rem',
      // '5xl': '1.476rem',
      // '6xl': '1.573rem',
      
      // xs: ['12.3px', '1.6'],
      // sm: ['13.12px', '1.6'],
      // base: ['14px', '1.6'],
      // lg: ['14.94px', '1.6'],
      // xl: ['15.94px', '1.6'],
      // '2xl': ['17.01px', '1.6'],
      // '3xl': ['18.15px', '1.6'],
      // '4xl': ['19.36px', '1.6'],
      // '5xl': ['20.66px', '1.6'],
      // '6xl': ['22.12px', '1.6'],

    },
    extend: {
      animation: {
        fade: 'fadeOut .5s ease-in-out',
      },
      keyframes: theme => ({
        fadeOut: {
          '0%': { opacity: 0 },
          '100%': { opacity: 1 },
        },
      }),
      boxShadow: {
        'center': '0 0 12px rgba(0, 0, 0, 0.09)',
      },
      fontFamily: {
        sans: ['Inter var', ...defaultTheme.fontFamily.sans],
      },
      typography: ({theme}) => ({
        /** Documentation optimized typography */
        doc: {
          css: [{
            '--tw-prose-bullets': theme('colors.slate[900]'),
            '--tw-prose-counters': theme('colors.slate[900]'),
            '--tw-prose-code-bg': theme('colors.slate[200]'),
            lineHeight: 1.25,
            h1: {
              marginTop: '1em',
              marginBottom: '0.4em',
              fontSize: em(32, 16),
              fontWeight: 700
            },
            h2: {
              marginTop: '1em',
              marginBottom: '0.7em'
            },
            p: {
              marginTop: 0,
              marginBottom: 0,
            },
            // "p + p": {
            //   marginTop: "1.5em"
            // },
            'ul, li': {
              marginTop: '0',
              marginBottom: '0'
            },

          },
          {
            '.prose :not(pre) code': {
              padding: '0.2em 0.4em',
              borderRadius: '6px',
              color: 'inherit',
              fontWeight: 'inherit',
              background: 'var(--tw-prose-code-bg)',
              fontSize: '85%'
            },
            'code::before': {
              content: '""',
            },
            'code::after': {
              content: '""',
            },
          },
          {
            '> :first-child': {
              marginTop: '0',
            },
            '> :last-child': {
              marginBottom: '0',
            },
          }],
        },
        /** Blog optimized typography */
        blog: {}
      }),
    },
  },
  plugins: [
    require('@tailwindcss/container-queries'),
    require('@tailwindcss/typography'),
    require('tailwindcss/plugin')(function ({addBase}) {
      addBase({
        '[type="search"]::-webkit-search-decoration': {display: 'none'},
        '[type="search"]::-webkit-search-cancel-button': {display: 'none'},
        '[type="search"]::-webkit-search-results-button': {display: 'none'},
        '[type="search"]::-webkit-search-results-decoration': {display: 'none'},
      })
    }),
  ],
}
